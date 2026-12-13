using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Touchline.Core
{
    // Mise a jour des effectifs depuis les sections « Current squad » de Wikipedia (CC BY-SA 4.0), recuperees par
    // tools/OpenData/fetch_wikipedia_squads.py. Logique pure et testee ; l'outil tools/SquadSync lit/ecrit les fichiers.
    [Serializable] public class WikiPlayer { public string name,wikiTitle,number,pos,nat,section,other,otherRaw,qid,birthDate; public bool captain; }
    [Serializable] public class WikiClub { public string league,title,timestamp; public long revid; public WikiPlayer[] players=Array.Empty<WikiPlayer>(); }
    [Serializable] public class WikiSquadFile { public string source,license,fetchedAt; public WikiClub[] clubs=Array.Empty<WikiClub>(); public string[] problems=Array.Empty<string>(); }

    public class ClubSyncReport
    {
        public string clubId,clubName,wikiTitle;public bool skipped;public string skipReason;
        public int before,after;
        public List<string> added=new List<string>(),removed=new List<string>(),movedIn=new List<string>(),movedOut=new List<string>(),unmatched=new List<string>(),kept=new List<string>();
    }
    public class SquadSyncReport
    {
        public List<ClubSyncReport> clubs=new List<ClubSyncReport>();
        public List<string> unmatchedWikiClubs=new List<string>(),unmatchedGameClubs=new List<string>(),removedIds=new List<string>(),addedIds=new List<string>(),problems=new List<string>();
        public string asOf;
    }

    public static class SquadSync
    {
        public const int MinPlayerAge=14,MaxPlayerAge=45,MaxCreatedNumber=49,MinActiveToTrust=18,MaxSquad=36,YouthMaxAge=20,YouthKeepBelowRating=70;
        public const float ClubMatchMinimum=.62f;
        public const string RosterSourceLabel="Wikipédia (CC BY-SA 4.0), effectif actuel du club";

        enum Kind { Active, LoanOut, Youth }
        sealed class Entry { public WikiClub club;public ClubData game;public WikiPlayer w;public Kind kind;public bool loanIn;public PlayerData match;public float score; }

        static readonly System.Text.RegularExpressions.Regex YouthSection=new System.Text.RegularExpressions.Regex("reserve|youth|academy|under|u-?\\d\\d|b team|second team|retired|\\bEDS\\b",System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        static readonly System.Text.RegularExpressions.Regex LoanSection=new System.Text.RegularExpressions.Regex("loan|away|elsewhere|other players",System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        static readonly System.Text.RegularExpressions.Regex LoanFrom=new System.Text.RegularExpressions.Regex("loan(ed)?\\s*(in\\b|from)|\\bfrom\\b.*loan|loan\\s*\\|\\s*from",System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        static readonly System.Text.RegularExpressions.Regex LoanTo=new System.Text.RegularExpressions.Regex("loan(ed)?\\s*(out\\b|to\\b|at\\b)|\\bon loan\\b.*\\b(at|to)\\b|\\(at |\\(to |\\bat\\s+\\[\\[|\\bto\\s+\\[\\[|\\buntil\\b",System.Text.RegularExpressions.RegexOptions.IgnoreCase);

        static Kind Classify(WikiPlayer w,out bool loanIn)
        {
            loanIn=false;string section=w.section??"",raw=(w.otherRaw??w.other??"");
            bool from=LoanFrom.IsMatch(raw)||(raw.IndexOf("loan",StringComparison.OrdinalIgnoreCase)>=0&&raw.IndexOf("from",StringComparison.OrdinalIgnoreCase)>=0);
            if(LoanSection.IsMatch(section)&&!from)return Kind.LoanOut;
            if(YouthSection.IsMatch(section))return Kind.Youth;
            if(from){loanIn=true;return Kind.Active;}
            if(LoanTo.IsMatch(raw)||raw.IndexOf("loan",StringComparison.OrdinalIgnoreCase)>=0)return Kind.LoanOut;
            return Kind.Active;
        }
        public static string TitleName(WikiPlayer w)
        {
            var t=string.IsNullOrWhiteSpace(w.wikiTitle)?w.name:w.wikiTitle;int i=t.IndexOf(" (",StringComparison.Ordinal);return (i>0?t.Substring(0,i):t).Trim();
        }
        public const int MaxPlausibleBirthYearError=40;
        static bool FullDate(string d)=>!string.IsNullOrEmpty(d)&&d.Length==10&&d[5]!='0'&&!d.EndsWith("-00")&&DateTime.TryParse(d,CultureInfo.InvariantCulture,DateTimeStyles.None,out _);
        static int BirthYear(string d)=>d!=null&&d.Length>=4&&int.TryParse(d.Substring(0,4),out var y)?y:0;
        static int PlayerYear(PlayerData p)=>BirthYear(!string.IsNullOrEmpty(p.evidence?.birthDate)?p.evidence.birthDate:p.birthDate);

        // Noms de clubs trop differents pour la similarite (article Wikipedia -> nom du jeu).
        static readonly Dictionary<string,string> ClubAliases=new Dictionary<string,string>
        {
            {"Rodez AF","Rodez Aveyron"},{"Hertha BSC","Hertha Berlin"},{"KRC Genk","Racing Genk"},{"Oud-Heverlee Leuven","OH Leuven"},{"Vitória S.C.","Vitória de Guimaraes"},
            {"Kasımpaşa S.K.","Kasimpasa"},{"Amed S.F.K.","Amed SFK"},{"Erzurumspor F.K.","Erzurum BB"},{"1. FC Köln","FC Cologne"},{"FC Schalke 04","Schalke 04"},{"Deportivo Alavés","Alavés"},{"Deportivo de A Coruña","Deportivo"},
        };
        // Appariement club Wikipedia -> club du jeu (un pour un, meilleur score d'abord, meme championnat de preference).
        public static Dictionary<WikiClub,ClubData> MatchClubs(Database db,IEnumerable<WikiClub> wiki,SquadSyncReport rep=null)
        {
            var pairs=new List<(float s,WikiClub w,ClubData c)>();
            foreach(var w in wiki)
                foreach(var c in db.clubs.Where(c=>!c.reserve))
                {
                    float s=ClubNameMatch.Similarity(ClubAliases.TryGetValue(w.title??"",out var al)?al:w.title,c.name);
                    if(s<ClubMatchMinimum)continue;
                    if(c.league==w.league)s+=.15f;else if(!string.IsNullOrEmpty(w.league)&&LeagueCountry(c.league)!=LeagueCountry(w.league))s-=.35f;
                    pairs.Add((s,w,c));
                }
            var res=new Dictionary<WikiClub,ClubData>();var used=new HashSet<string>();
            foreach(var p in pairs.OrderByDescending(x=>x.s).ThenBy(x=>x.c.id,StringComparer.Ordinal))
            {
                if(p.s<ClubMatchMinimum||res.ContainsKey(p.w)||!used.Add(p.c.id))continue;res[p.w]=p.c;
            }
            if(rep!=null)
            {
                rep.unmatchedWikiClubs.AddRange(wiki.Where(w=>!res.ContainsKey(w)).Select(w=>w.league+" : "+w.title));
                var leagues=new HashSet<string>(wiki.Select(w=>w.league));
                rep.unmatchedGameClubs.AddRange(db.clubs.Where(c=>leagues.Contains(c.league)&&!c.reserve&&!used.Contains(c.id)).Select(c=>c.league+" : "+c.name));
            }
            return res;
        }
        static string LeagueCountry(string l)=>string.IsNullOrEmpty(l)?"":l.Split('.')[0];

        static IEnumerable<string> NameKeys(string name)=>NameMatch.Tokens(name).Where(t=>t.Length>=3);

        // Applique la mise a jour. Modifie db.players (nouvelle instance de tableau) ; ne touche ni aux clubs ni aux championnats.
        public static SquadSyncReport Apply(Database db,WikiSquadFile file,string asOf,Func<string,PlayerData,bool> removeAllowed=null)
        {
            // Date de naissance invraisemblable pour un joueur en activite (lien Wikipedia vers un homonyme) : ignoree, avec l'identifiant Wikidata.
            int refYear=BirthYear(asOf);
            foreach(var w in file.clubs.SelectMany(c=>c.players))
            {
                int y=BirthYear(w.birthDate);
                if(y>0&&refYear>0&&(refYear-y<MinPlayerAge||refYear-y>MaxPlayerAge)){w.birthDate=null;w.qid=null;}
            }
            var rep=new SquadSyncReport{asOf=asOf};var players=db.players.ToList();var byId=players.ToDictionary(p=>p.id);
            var clubMap=MatchClubs(db,file.clubs,rep);
            var index=new Dictionary<string,List<PlayerData>>();
            foreach(var p in players)foreach(var k in NameKeys(p.name).Distinct()){if(!index.TryGetValue(k,out var l))index[k]=l=new List<PlayerData>();l.Add(p);}
            var entries=new List<Entry>();
            foreach(var kv in clubMap)
                foreach(var w in kv.Key.players)
                {
                    var k=Classify(w,out var li);entries.Add(new Entry{club=kv.Key,game=kv.Value,w=w,kind=k,loanIn=li});
                }
            // Un meme joueur peut figurer deux fois dans un article (effectif et jeunes, ou prets) : on garde l'entree active, sinon la premiere.
            entries=entries.GroupBy(e=>e.club.title+"|"+OpenDataImporter.Norm(TitleName(e.w))).Select(g=>g.OrderBy(e=>e.kind==Kind.Active?0:e.kind==Kind.LoanOut?1:2).First()).ToList();
            // 1. Appariement joueur par joueur (meilleur score global d'abord, un joueur du jeu = une entree).
            var cand=new List<(float s,Entry e,PlayerData p)>();
            foreach(var e in entries)
            {
                var names=new[]{TitleName(e.w),e.w.name}.Where(n=>!string.IsNullOrWhiteSpace(n)).Distinct().ToList();
                var seen=new HashSet<PlayerData>();int yearW=BirthYear(e.w.birthDate);
                foreach(var n in names)foreach(var k in NameKeys(n))if(index.TryGetValue(k,out var l))foreach(var p in l)seen.Add(p);
                foreach(var p in seen)
                {
                    int compat=names.Max(n=>NameMatch.Compat(n,p.name));
                    int py=PlayerYear(p);bool bothYears=yearW>0&&py>0&&Math.Abs(yearW-py)<MaxPlausibleBirthYearError;   // ecart enorme = erreur de saisie Wikidata : date ignoree
                    // meme date de naissance complete et un nom de famille en commun (orthographe differente : Tomasso/Tommaso, Frank/Franck) : meme joueur
                    bool sameDay=compat==0&&FullDate(e.w.birthDate)&&FullDate(!string.IsNullOrEmpty(p.evidence?.birthDate)?p.evidence.birthDate:p.birthDate)&&e.w.birthDate==(!string.IsNullOrEmpty(p.evidence?.birthDate)?p.evidence.birthDate:p.birthDate)&&names.Any(n=>NameKeys(n).Any(k=>k.Length>=4&&NameKeys(p.name).Contains(k)));
                    if(sameDay)compat=2;
                    if(compat==0)continue;
                    if(bothYears&&yearW!=py)continue;
                    bool sameClub=p.team==e.game.id;bool yearOk=bothYears&&yearW==py;
                    if(compat==1&&!sameClub&&!yearOk)continue;           // meme nom de famille et initiale : seulement avec l'annee de naissance ou dans le meme club
                    if(compat==2&&!sameClub&&!yearOk&&NameMatch.Tokens(p.name).Length<2)continue;
                    float s=compat*10+(sameClub?5:0)+(yearOk?6:0)+(int.TryParse(e.w.number,out var no)&&no==p.number?1:0)+(e.kind==Kind.Active?.5f:0);
                    cand.Add((s,e,p));
                }
            }
            // Un joueur du jeu ne peut etre pris qu'une fois par club Wikipedia ; il peut apparaitre dans deux clubs (pret : prete d'un cote, actif de l'autre).
            var taken=new HashSet<string>();
            foreach(var c in cand.OrderByDescending(x=>x.s).ThenBy(x=>x.p.id,StringComparer.Ordinal))
            {
                if(c.e.match!=null||!taken.Add(c.e.club.title+"|"+c.p.id))continue;
                c.e.match=c.p;c.e.score=c.s;
            }
            // 2. Par club.
            var squads=players.GroupBy(p=>p.team).ToDictionary(g=>g.Key,g=>g.ToList());
            var toRemove=new HashSet<string>();var created=new List<(PlayerData p,ClubData club,WikiClub wc)>();var createdNumber=new Dictionary<string,string>();
            var clubReports=new Dictionary<string,ClubSyncReport>();
            var wikiOwner=new Dictionary<string,Entry>();                   // joueur du jeu -> entree active qui le revendique
            foreach(var e in entries.Where(e=>e.kind==Kind.Active&&e.match!=null))
                if(!wikiOwner.TryGetValue(e.match.id,out var o)||e.score>o.score)wikiOwner[e.match.id]=e;
            foreach(var kv in clubMap.OrderBy(k=>k.Value.id,StringComparer.Ordinal))
            {
                var wc=kv.Key;var c=kv.Value;var cr=new ClubSyncReport{clubId=c.id,clubName=c.name,wikiTitle=wc.title};clubReports[c.id]=cr;rep.clubs.Add(cr);
                var own=squads.TryGetValue(c.id,out var l0)?l0:new List<PlayerData>();cr.before=own.Count;
                var mine=entries.Where(e=>e.club==wc).ToList();
                if(mine.Count(e=>e.kind==Kind.Active)<MinActiveToTrust){cr.skipped=true;cr.skipReason="effectif Wikipédia trop court ("+mine.Count(e=>e.kind==Kind.Active)+" joueurs actifs)";cr.after=own.Count;continue;}
            }
            // Deplacements et ajouts.
            foreach(var e in entries)
            {
                var cr=clubReports[e.game.id];if(cr.skipped)continue;
                if(e.kind!=Kind.Active){if(e.match==null&&e.kind==Kind.LoanOut)cr.unmatched.Add(e.w.name+" (prêté, non ajouté)");continue;}
                if(e.match==null){continue;}
                var p=e.match;
                if(wikiOwner[p.id]!=e)continue;
                if(p.team!=e.game.id)
                {
                    var from=clubReports.TryGetValue(p.team,out var fr)?fr:null;
                    cr.movedIn.Add(p.name+" ("+ClubLabel(db,p.team)+")");if(from!=null)from.movedOut.Add(p.name+" -> "+e.game.name);
                    p.team=e.game.id;
                }
                else cr.kept.Add(p.name);
            }
            // Departs : joueurs du jeu dans un club suivi, ni apparies ni dans la liste (hors jeunes).
            var listed=new HashSet<string>(entries.Where(e=>e.match!=null).Select(e=>e.match.id));
            foreach(var cr in rep.clubs.Where(c=>!c.skipped))
            {
                foreach(var p in squads.TryGetValue(cr.clubId,out var l1)?l1:new List<PlayerData>())
                {
                    if(p.team!=cr.clubId||listed.Contains(p.id))continue;
                    if(p.age<=YouthMaxAge&&p.rating<YouthKeepBelowRating){cr.kept.Add(p.name+" (jeune, hors liste)");continue;}
                    if(removeAllowed!=null&&!removeAllowed(cr.clubId,p)){cr.kept.Add(p.name+" (conservé)");continue;}
                    toRemove.Add(p.id);cr.removed.Add(p.name);rep.removedIds.Add(p.id);
                }
            }
            // Ajouts : entrees actives sans joueur du jeu.
            int squadSize(string club)=>players.Count(p=>p.team==club&&!toRemove.Contains(p.id))+created.Count(x=>x.club.id==club);
            foreach(var g in entries.Where(e=>e.kind==Kind.Active&&e.match==null).GroupBy(e=>e.game.id))
            {
                var cr=clubReports[g.Key];if(cr.skipped)continue;
                foreach(var e in g.OrderBy(x=>int.TryParse(x.w.number,out var sn)?sn:999))
                {
                    if(squadSize(g.Key)>=MaxSquad)break;   // plus de place : les numeros les plus bas (effectif professionnel) d'abord
                    // numeros hauts ou absents = jeunes ou joueurs hors effectif professionnel : non crees
                    if(!int.TryParse(e.w.number,out var shirt)||shirt<1||shirt>MaxCreatedNumber)continue;
                    // un joueur liste par deux clubs (pret) n'est cree qu'une fois
                    var np=NewPlayer(e,asOf);
                    if(rep.addedIds.Contains(np.id)||byId.ContainsKey(np.id))continue;created.Add((np,e.game,e.club));createdNumber[np.id]=e.w.number;cr.added.Add(np.name);rep.addedIds.Add(np.id);
                }
            }
            // Joueurs du jeu apparies uniquement a une entree « pret » ou « jeune » : restent ou ils sont.
            // 3. Notes des joueurs crees (modele ouvert), numeros, application.
            foreach(var g in created.GroupBy(x=>x.club.id))
            {
                var club=g.First().club;var remaining=players.Where(p=>p.team==club.id&&!toRemove.Contains(p.id)).ToList();
                float mean=remaining.Count>0?remaining.Average(p=>p.rating):62f;
                var list=g.Select(x=>x.p).ToList();
                OpenDataRatings.RateSquad(list,mean-OpenDataRatings.AgeMixCompensationValue-5f,.4f,null);
                foreach(var p in list){p.wage=Math.Max(WageModel.MinWage,(long)Math.Round(WageModel.Raw(p.rating,p.value)/50)*50);p.salarySource="Estimation Touchline : note et valeur";}
            }
            players.RemoveAll(p=>toRemove.Contains(p.id));
            foreach(var x in created)players.Add(x.p);
            // Numeros uniques par club (numero de Wikipedia si libre).
            var numberOf=new Dictionary<string,string>();
            foreach(var e in entries.Where(e=>e.kind==Kind.Active))if(e.match!=null&&wikiOwner.TryGetValue(e.match.id,out var o)&&o==e&&int.TryParse(e.w.number,out var n)&&n>0)numberOf[e.match.id]=e.w.number;
            foreach(var kv in createdNumber)if(int.TryParse(kv.Value,out var n)&&n>0)numberOf[kv.Key]=kv.Value;
            foreach(var g in players.GroupBy(p=>p.team).Where(g=>clubReports.ContainsKey(g.Key)&&!clubReports[g.Key].skipped))
            {
                var used=new HashSet<int>();var pending=new List<PlayerData>();
                foreach(var p in g.OrderByDescending(p=>numberOf.ContainsKey(p.id)))
                {
                    int want=numberOf.TryGetValue(p.id,out var s)&&int.TryParse(s,out var n)?n:p.number;
                    if(want>0&&used.Add(want))p.number=want;else pending.Add(p);
                }
                foreach(var p in pending){int n=2;while(used.Contains(n)&&n<99)n++;used.Add(n);p.number=n;}
                // Provenance de lecture (rosterSource / rosterAsOf) pour les joueurs relus dans la liste.
                var cr=clubReports[g.Key];cr.after=g.Count();
                foreach(var p in g)if(listed.Contains(p.id)||created.Any(x=>x.p==p)){p.rosterSource=RosterSourceLabel;p.rosterAsOf=asOf;}
            }
            // 4. Taille : au-dela de MaxSquad, on retire d'abord les moins bons joueurs hors liste (jeunes) puis les moins bien notes non listes.
            foreach(var cr in rep.clubs.Where(c=>!c.skipped))
            {
                var squad=players.Where(p=>p.team==cr.clubId).ToList();
                while(squad.Count>MaxSquad)
                {
                    var victim=squad.Where(p=>!listed.Contains(p.id)&&!created.Any(x=>x.p==p)).OrderBy(p=>p.rating).FirstOrDefault()??squad.Where(p=>!created.Any(x=>x.p==p)).OrderBy(p=>p.rating).First();
                    squad.Remove(victim);players.Remove(victim);cr.removed.Add(victim.name+" (effectif > "+MaxSquad+")");rep.removedIds.Add(victim.id);
                }
                cr.after=squad.Count;
            }
            // Statistiques de non-appariement (lecture humaine) : entrees actives creees = non appariees.
            foreach(var cr in rep.clubs)foreach(var n in cr.added)cr.unmatched.Add(n+" (créé)");
            db.players=players.OrderBy(p=>p.id,StringComparer.Ordinal).ToArray();
            return rep;
        }
        static string ClubLabel(Database db,string id)=>db.clubs.FirstOrDefault(c=>c.id==id)?.name??id;
        static string NewId(Entry e)=>"wp-"+(!string.IsNullOrEmpty(e.w.qid)?e.w.qid:OpenDataImporter.Norm(TitleName(e.w)).Replace(' ','-')+"-"+e.game.id);

        static PlayerData NewPlayer(Entry e,string asOf)
        {
            var w=e.w;string name=TitleName(w);
            var main=MapWikiPosition(w.pos);
            PositionFamiliarity.Assign(main,Array.Empty<string>(),null,"Droit","",out var positions,out var levels);
            int age=24;if(!string.IsNullOrEmpty(w.birthDate)&&DateTime.TryParse(w.birthDate,CultureInfo.InvariantCulture,DateTimeStyles.None,out var b))age=OpenDataImporter.AgeAt(w.birthDate,OpenDataImporter.ReferenceDate);
            var p=new PlayerData
            {
                id=NewId(e),name=name,team=e.game.id,position=EaFcMapping.Group(main),positions=positions,positionLevels=levels,nationality=Nationalities.Name(w.nat),preferredFoot="Droit",
                photo="",source="https://en.wikipedia.org/wiki/"+Uri.EscapeDataString((w.wikiTitle??w.name).Replace(' ','_')),
                assessment="Évaluation Touchline (modèle ouvert) : joueur absent d’EA SPORTS FC 27 et de Transfermarkt ; effectif actuel lu sur Wikipédia. Référence de jeu, pas attributs mesurés.",
                valueSource="Modèle ouvert Touchline (non issu de Transfermarkt)",rosterSource=RosterSourceLabel,rosterAsOf=asOf,
                birthDate=w.birthDate??"",evidence=string.IsNullOrEmpty(w.birthDate)?null:new PlayerIdentityEvidence{birthDate=w.birthDate},age=age,number=0,fitness=100,morale=75,injuryProneness=1f,
            };
            var parts=name.Split(' ');p.surname=parts.Length>1?parts[parts.Length-1]:name;p.givenNames=parts.Length>1?string.Join(" ",parts.Take(parts.Length-1)):"";
            return p;
        }
        // Poste Wikipedia (GK, DF, MF, FW ou code detaille) -> poste EA principal.
        public static string MapWikiPosition(string pos)
        {
            var s=(pos??"").Trim().ToUpperInvariant();
            switch(s)
            {
                case "GK":return "GK";case "DF":case "D":return "CB";case "MF":case "M":return "CM";case "FW":case "F":case "ST":return "ST";
                case "CB":case "LB":case "RB":case "LWB":case "RWB":case "CDM":case "DM":case "CM":case "CAM":case "AM":case "LM":case "RM":case "LW":case "RW":case "CF":return s;
                default:return s.StartsWith("G")?"GK":s.StartsWith("D")?"CB":s.StartsWith("M")?"CM":"ST";
            }
        }
    }

    // Codes pays Wikipedia (FIFA) -> nom du jeu (convention EA : anglais).
    public static class Nationalities
    {
        static readonly Dictionary<string,string> Map=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase)
        {
            {"FRA","France"},{"ENG","England"},{"ESP","Spain"},{"GER","Germany"},{"ITA","Italy"},{"POR","Portugal"},{"NED","Netherlands"},{"BEL","Belgium"},{"BRA","Brazil"},{"ARG","Argentina"},{"URU","Uruguay"},{"COL","Colombia"},
            {"SCO","Scotland"},{"WAL","Wales"},{"NIR","Northern Ireland"},{"IRL","Republic of Ireland"},{"SUI","Switzerland"},{"AUT","Austria"},{"DEN","Denmark"},{"SWE","Sweden"},{"NOR","Norway"},{"FIN","Finland"},{"ISL","Iceland"},
            {"POL","Poland"},{"CZE","Czech Republic"},{"SVK","Slovakia"},{"HUN","Hungary"},{"ROU","Romania"},{"BUL","Bulgaria"},{"SRB","Serbia"},{"CRO","Croatia"},{"SVN","Slovenia"},{"BIH","Bosnia and Herzegovina"},{"MNE","Montenegro"},
            {"MKD","North Macedonia"},{"ALB","Albania"},{"KOS","Kosovo"},{"GRE","Greece"},{"TUR","Türkiye"},{"UKR","Ukraine"},{"RUS","Russia"},{"GEO","Georgia"},{"ARM","Armenia"},{"ISR","Israel"},
            {"MAR","Morocco"},{"ALG","Algeria"},{"TUN","Tunisia"},{"EGY","Egypt"},{"SEN","Senegal"},{"CIV","Côte d'Ivoire"},{"GHA","Ghana"},{"NGA","Nigeria"},{"CMR","Cameroon"},{"MLI","Mali"},{"GUI","Guinea"},{"BFA","Burkina Faso"},
            {"COD","DR Congo"},{"CGO","Congo"},{"GAB","Gabon"},{"TOG","Togo"},{"BEN","Benin"},{"CPV","Cape Verde"},{"COM","Comoros"},{"MAD","Madagascar"},{"RSA","South Africa"},{"ZIM","Zimbabwe"},{"ZAM","Zambia"},{"ANG","Angola"},
            {"MTN","Mauritania"},{"GAM","Gambia"},{"SLE","Sierra Leone"},{"LBR","Liberia"},{"NIG","Niger"},{"CTA","Central African Republic"},
            {"USA","USA"},{"CAN","Canada"},{"MEX","Mexico"},{"CRC","Costa Rica"},{"PAN","Panama"},{"JAM","Jamaica"},{"HAI","Haiti"},{"HON","Honduras"},{"CUW","Curaçao"},{"SUR","Suriname"},
            {"CHI","Chile"},{"PER","Peru"},{"ECU","Ecuador"},{"PAR","Paraguay"},{"VEN","Venezuela"},{"BOL","Bolivia"},
            {"JPN","Japan"},{"KOR","Korea Republic"},{"CHN","China PR"},{"AUS","Australia"},{"NZL","New Zealand"},{"IRN","Iran"},{"IRQ","Iraq"},{"KSA","Saudi Arabia"},{"UZB","Uzbekistan"},{"QAT","Qatar"},{"UAE","United Arab Emirates"},
            {"LUX","Luxembourg"},{"CYP","Cyprus"},{"MLT","Malta"},{"EST","Estonia"},{"LVA","Latvia"},{"LTU","Lithuania"},{"BLR","Belarus"},{"MDA","Moldova"},{"KAZ","Kazakhstan"},{"AZE","Azerbaijan"}
        };
        public static string Name(string code)=>!string.IsNullOrWhiteSpace(code)&&Map.TryGetValue(code.Trim(),out var n)?n:"Non documentée";
    }
}
