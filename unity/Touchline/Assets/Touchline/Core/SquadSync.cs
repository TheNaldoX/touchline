using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace Touchline.Core
{
    // Mise a jour des effectifs depuis les sections « Current squad » de Wikipedia (CC BY-SA 4.0), recuperees par
    // tools/OpenData/fetch_wikipedia_squads.py. Logique pure et testee ; l'outil tools/SquadSync lit/ecrit les fichiers.
    [Serializable] public class WikiPlayer { public string name,wikiTitle,number,pos,nat,section,other,otherRaw,qid,birthDate,natName,posName,footName; public int heightCm; public bool captain; }
    [Serializable] public class WikiClub { public string group,league,title,timestamp,lang,sourceOf,clubQid; public long revid; public SeasonLink[] seasonLinks=Array.Empty<SeasonLink>(); public WikiPlayer[] players=Array.Empty<WikiPlayer>(); }
    [Serializable] public class SeasonLink { public string lang,page,section,timestamp; public string[] links=Array.Empty<string>(); }
    [Serializable] public class WikiSquadFile { public string source,license,fetchedAt; public WikiClub[] clubs=Array.Empty<WikiClub>(); public string[] problems=Array.Empty<string>(); }

    [Serializable] public class ResolvedPlayer { public string status,qid,title,currentClub,currentClubRaw,p54Qid,p54Start,p54Club,lastClub,lastEnd; public string[] infoClubs=Array.Empty<string>(),seasonClubs=Array.Empty<string>(); public bool loan,retired,seasonLoan; }
    public class AbsentPlayer { public string id,name,birthDate,club,clubName,reason; }

    public class ClubSyncReport
    {
        public string clubId,clubName,wikiTitle;public bool skipped;public string skipReason;
        public int before,after;
        public List<string> added=new List<string>(),absent=new List<string>(),removed=new List<string>(),movedIn=new List<string>(),movedOut=new List<string>(),unmatched=new List<string>(),kept=new List<string>(),loansOut=new List<string>(),loansIn=new List<string>(),absentIds=new List<string>();
        public string source;
    }
    public class SquadSyncReport
    {
        public List<ClubSyncReport> clubs=new List<ClubSyncReport>();
        public List<string> loanCreatedIds=new List<string>();
        public List<AbsentPlayer> unresolvedPlayers=new List<AbsentPlayer>();
        public List<string> unmatchedWikiClubs=new List<string>(),unmatchedGameClubs=new List<string>(),removedIds=new List<string>(),abroad=new List<string>(),retired=new List<string>(),unresolved=new List<string>(),resolvedMoved=new List<string>(),resolvedKept=new List<string>(),addedIds=new List<string>(),problems=new List<string>();
        public string asOf;
    }

    public static class SquadSync
    {
        public const int MinPlayerAge=14,MaxPlayerAge=45,MinActiveToTrust=15,MaxSquad=36,YouthMaxAge=20,YouthKeepBelowRating=70;
        public const float MinMatchedShare=.5f;
        public const long MinValue=25000;   // plancher de valeur (euros), comme DbImport : un joueur age du modele ouvert tombe sinon a 0
        public const float ClubMatchMinimum=.62f;
        public const string RosterSourceLabel="Wikipédia (CC BY-SA 4.0), effectif actuel du club";

        enum Kind { Active, LoanOut, Youth }
        sealed class Entry { public WikiClub club;public ClubData game;public WikiPlayer w;public Kind kind;public bool loanIn;public PlayerData match;public float score;public ClubData dest,parent;public string until;public bool corroborated; }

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
            {"Helsingin Jalkapalloklubi","HJK Helsinki"},{"Universidad Central de Venezuela F.C.","UCV FC"},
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
            file=new WikiSquadFile{source=file.source,license=file.license,fetchedAt=file.fetchedAt,problems=file.problems,clubs=MergeSources(db,file.clubs,rep).ToArray()};
            var initialLoans=(db.initialLoans??Array.Empty<InitialLoan>()).ToList();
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
            // Arrivee Wikidata confirmee par l'article de saison du club (section de transferts) : elle l'emporte sur la liste d'un autre club.
            foreach(var e in entries.Where(e=>(e.w.section??"").StartsWith("Wikidata")))
            {
                var linked=new HashSet<string>(e.club.seasonLinks.SelectMany(l=>l.links??Array.Empty<string>()).Select(t=>OpenDataImporter.Norm(t)));
                e.corroborated=linked.Contains(OpenDataImporter.Norm(TitleName(e.w)));
            }
            foreach(var e in entries)
            {
                string o=(e.w.other??"").Trim();
                if(e.kind==Kind.LoanOut){var m=LoanDest.Match(o);if(m.Success){e.dest=FindClub(db,m.Groups[1].Value,e.game.id);e.until=ParseUntil(m.Groups[2].Value);}}
                else if(e.loanIn){var m=LoanParent.Match(o);if(m.Success){e.parent=FindClub(db,m.Groups[1].Value,e.game.id);e.until=ParseUntil(m.Groups[2].Value);}}
            }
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
                    float s=compat*10+(sameClub?5:0)+(yearOk?6:0)+(int.TryParse(e.w.number,out var no)&&no==p.number?1:0)+(e.kind==Kind.Active?.5f:0)+(e.corroborated?20f:0);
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
            var loanMoved=new HashSet<string>();var toRemove=new HashSet<string>();var created=new List<(PlayerData p,ClubData club,WikiClub wc)>();var createdNumber=new Dictionary<string,string>();
            var clubReports=new Dictionary<string,ClubSyncReport>();
            var wikiOwner=new Dictionary<string,Entry>();                   // joueur du jeu -> entree active qui le revendique
            foreach(var e in entries.Where(e=>e.kind==Kind.Active&&e.match!=null))
                if(!wikiOwner.TryGetValue(e.match.id,out var o)||e.score>o.score)wikiOwner[e.match.id]=e;
            foreach(var kv in clubMap.OrderBy(k=>k.Value.id,StringComparer.Ordinal))
            {
                var wc=kv.Key;var c=kv.Value;var cr=new ClubSyncReport{clubId=c.id,clubName=c.name,wikiTitle=wc.title};clubReports[c.id]=cr;rep.clubs.Add(cr);
                var own=squads.TryGetValue(c.id,out var l0)?l0:new List<PlayerData>();cr.before=own.Count;
                var mine=entries.Where(e=>e.club==wc).ToList();
                int active=mine.Count(e=>e.kind==Kind.Active);
                int matchedOwn=own.Count(pl=>mine.Any(e=>e.match==pl));
                if(active<MinActiveToTrust){cr.skipped=true;cr.skipReason="effectif Wikipédia trop court ("+active+" joueurs actifs)";cr.after=own.Count;continue;}
                if(own.Count>0&&matchedOwn<MinMatchedShare*own.Count){cr.skipped=true;cr.skipReason="liste Wikipédia peu concordante ("+matchedOwn+"/"+own.Count+" joueurs de l'effectif reconnus)";cr.after=own.Count;continue;}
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
            // Prets : un joueur liste « prete a X » (X dans le jeu) rejoint X avec un contrat de pret vers son club d'origine ; « prete par Y » : contrat de pret depuis Y.
            foreach(var e in entries)
            {
                var cr=clubReports[e.game.id];if(cr.skipped)continue;
                if(e.kind==Kind.Active&&e.loanIn&&e.parent!=null&&e.match!=null&&wikiOwner.TryGetValue(e.match.id,out var lo)&&lo==e&&e.match.team==e.game.id&&e.parent.id!=e.game.id)
                {initialLoans.RemoveAll(l=>l.player==e.match.id);initialLoans.Add(new InitialLoan{player=e.match.id,parent=e.parent.id,until=e.until??DefaultLoanEnd});cr.loansIn.Add(e.match.name+" (de "+e.parent.name+")");}
                if(e.kind!=Kind.LoanOut||e.dest==null||e.match==null||e.dest.id==e.game.id)continue;
                var p=e.match;
                if(wikiOwner.TryGetValue(p.id,out var wo)&&wo.game.id!=e.dest.id)continue;      // une autre liste active le revendique
                if(wikiOwner.ContainsKey(p.id)&&p.team!=e.dest.id)continue;
                if(p.team==e.game.id||p.team==e.dest.id)
                {
                    if(p.team!=e.dest.id){var dr=clubReports.TryGetValue(e.dest.id,out var d0)?d0:null;dr?.movedIn.Add(p.name+" (prêt, "+e.game.name+")");cr.movedOut.Add(p.name+" -> "+e.dest.name+" (prêt)");p.team=e.dest.id;}
                    initialLoans.RemoveAll(l=>l.player==p.id);initialLoans.Add(new InitialLoan{player=p.id,parent=e.game.id,until=e.until??DefaultLoanEnd});cr.loansOut.Add(p.name+" -> "+e.dest.name);
                    loanMoved.Add(p.id);
                }
            }
            // Joueurs du jeu absents de la liste : jamais supprimes ni deplaces (seul un appariement positif dans un autre club deplace) ; signales dans le rapport.
            var listed=new HashSet<string>(entries.Where(e=>e.match!=null).Select(e=>e.match.id));
            foreach(var cr in rep.clubs.Where(c=>!c.skipped))
                foreach(var p in squads.TryGetValue(cr.clubId,out var l1)?l1:new List<PlayerData>())
                    if(p.team==cr.clubId&&!listed.Contains(p.id)&&!loanMoved.Contains(p.id)){cr.absent.Add(p.name);cr.absentIds.Add(p.id);}
            // Ajouts : entrees actives sans joueur du jeu.
            int squadSize(string club)=>players.Count(p=>p.team==club&&!toRemove.Contains(p.id))+created.Count(x=>x.club.id==club);
            foreach(var g in entries.Where(e=>e.kind==Kind.Active&&e.match==null).GroupBy(e=>e.game.id))
            {
                var cr=clubReports[g.Key];if(cr.skipped)continue;
                foreach(var e in g.OrderBy(x=>int.TryParse(x.w.number,out var sn)?sn:999))
                {
                    if(squadSize(g.Key)>=MaxSquad)break;   // plus de place : les numeros les plus bas (effectif professionnel) d'abord
                    // un joueur liste par deux clubs (pret) n'est cree qu'une fois
                    var np=NewPlayer(e,asOf);
                    if(rep.addedIds.Contains(np.id)||byId.ContainsKey(np.id))continue;created.Add((np,e.game,e.club));createdNumber[np.id]=e.w.number;cr.added.Add(np.name);rep.addedIds.Add(np.id);
                }
            }
            // Prets : joueur prete (club d'accueil dans le jeu) absent de la base : cree au club d'accueil, avec le pret vers le club d'origine.
            foreach(var e in entries.Where(e=>e.kind==Kind.LoanOut&&e.match==null&&e.dest!=null&&e.dest.id!=e.game.id))
            {
                var pcr=clubReports[e.game.id];if(pcr.skipped||string.IsNullOrEmpty(e.w.birthDate)||squadSize(e.dest.id)>=MaxSquad)continue;
                var np=NewPlayer(new Entry{club=e.club,game=e.dest,w=e.w,kind=Kind.Active},asOf);
                if(rep.addedIds.Contains(np.id)||byId.ContainsKey(np.id))continue;
                created.Add((np,e.dest,e.club));createdNumber[np.id]="";rep.addedIds.Add(np.id);rep.loanCreatedIds.Add(np.id);
                pcr.loansOut.Add(np.name+" -> "+e.dest.name+" (créé)");
                initialLoans.RemoveAll(l=>l.player==np.id);initialLoans.Add(new InitialLoan{player=np.id,parent=e.game.id,until=e.until??DefaultLoanEnd});
            }
            // Joueurs du jeu apparies uniquement a une entree « pret » ou « jeune » : restent ou ils sont.
            // 3. Notes des joueurs crees (modele ouvert), numeros, application.
            foreach(var g in created.GroupBy(x=>x.club.id))
            {
                var club=g.First().club;var remaining=players.Where(p=>p.team==club.id&&!toRemove.Contains(p.id)).ToList();
                float mean=remaining.Count>0?remaining.Average(p=>p.rating):62f;
                var list=g.Select(x=>x.p).ToList();
                OpenDataRatings.RateSquad(list,mean-OpenDataRatings.AgeMixCompensationValue-5f,.4f,null);
                foreach(var p in list){p.value=Math.Max(MinValue,p.value);p.wage=Math.Max(WageModel.MinWage,(long)Math.Round(WageModel.Raw(p.rating,p.value)/50)*50);p.salarySource="Estimation Touchline : note et valeur";}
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
            foreach(var g in players.GroupBy(p=>p.team).Where(g=>!clubReports.ContainsKey(g.Key)&&g.Any(p=>p.number<=0)))
            {
                var used=new HashSet<int>(g.Where(p=>p.number>0).Select(p=>p.number));
                foreach(var p in g.Where(p=>p.number<=0)){int n=2;while(used.Contains(n)&&n<99)n++;used.Add(n);p.number=n;}
            }
            foreach(var cr in rep.clubs.Where(c=>!c.skipped))cr.after=players.Count(p=>p.team==cr.clubId);
            // Statistiques de non-appariement (lecture humaine) : entrees actives creees = non appariees.
            foreach(var cr in rep.clubs)foreach(var n in cr.added)cr.unmatched.Add(n+" (créé)");
            db.players=players.OrderBy(p=>p.id,StringComparer.Ordinal).ToArray();
            db.initialLoans=initialLoans.Where(l=>players.Any(p=>p.id==l.player)).OrderBy(l=>l.player,StringComparer.Ordinal).ToArray();
            return rep;
        }
        public const string DefaultLoanEnd="2027-06-30";
        static readonly System.Text.RegularExpressions.Regex LoanDest=new System.Text.RegularExpressions.Regex(@"^(?:on\s+loan\s+)?(?:to|at)\s+(.+?)(?:\s+until\s+(.+))?$",System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        static readonly System.Text.RegularExpressions.Regex LoanParent=new System.Text.RegularExpressions.Regex(@"loan\s+from\s+(.+?)(?:\s+until\s+(.+))?$",System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        static string ParseUntil(string t)
        {
            if(string.IsNullOrWhiteSpace(t))return null;
            return DateTime.TryParse(t.Trim().TrimEnd('.',')'),CultureInfo.GetCultureInfo("en-GB"),DateTimeStyles.None,out var d)&&d.Year>=2026&&d.Year<=2031?d.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture):null;
        }
        const float DestMinimum=.82f;
        // Club du jeu d'apres un nom ecrit (hors reserves, hors club d'origine) ; null si trop different.
        public static ClubData FindClub(Database db,string name,string exceptId=null)
        {
            if(string.IsNullOrWhiteSpace(name)||YouthName.IsMatch(name))return null;
            string n=ClubAliases.TryGetValue(name.Trim(),out var al)?al:name.Trim();
            ClubData best=null;float bs=0;
            foreach(var c in db.clubs)
            {
                if(c.reserve||c.id==exceptId)continue;
                float s=Math.Max(ClubNameMatch.Similarity(n,c.name),ClubNameMatch.Similarity(name.Trim(),c.name));
                if(s>bs||(s==bs&&best!=null&&string.CompareOrdinal(c.id,best.id)<0)){bs=s;best=c;}
            }
            return bs>=DestMinimum?best:null;
        }
        static readonly System.Text.RegularExpressions.Regex ClubToken=new System.Text.RegularExpressions.Regex(@"\b(KV|FC|AFC|FK|SK|SV|CF|CD|UD|RC|AS|AC|SS|US|OGC|OSC|SC|BK|IF|FF)\b");
        static readonly System.Text.RegularExpressions.Regex YouthName=new System.Text.RegularExpressions.Regex(@"\b(B|II|III|U-?\d\d|Castilla|Reserves?|Youth|Academy|Jong|Primavera|Under-?\d\d)\b",System.Text.RegularExpressions.RegexOptions.IgnoreCase);

        // 4e passe : un absent non resolu est cherche dans TOUTES les listes lues (toutes langues, tous clubs du jeu), pas seulement la liste retenue.
        // Meme club (liste active, jeunes ou reserve) : confirme ; un doublon cree depuis Wikipedia (id wp-, meme Wikidata ou meme naissance) est fusionne dans le joueur existant (notes EA conservees).
        // Meme club, section de pret vers un club du jeu : deplace avec pret. Autre club du jeu : deplace seulement si Wikidata ou naissance complete concordent et un seul club le liste.
        static readonly System.Text.RegularExpressions.Regex NotSquadSection=new System.Text.RegularExpressions.Regex(@"transfer|topscor|\btop\s*\d|record|rekor|trofee|troph|altas y bajas|zu- und|abg[aä]nge|zug[aä]nge|trainer|staff|captain",System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        static readonly System.Text.RegularExpressions.Regex SectionYear=new System.Text.RegularExpressions.Regex(@"(?<!\d)(19|20)\d\d(?!\d)");
        public static bool CurrentSquadSection(string section,int seasonStart)
        {
            section=section??"";if(section.StartsWith("Wikidata")||NotSquadSection.IsMatch(section))return false;
            var ys=SectionYear.Matches(section).Cast<System.Text.RegularExpressions.Match>().Select(m=>int.Parse(m.Value)).ToList();
            return ys.Count==0||ys.Min()>=seasonStart;
        }
        static bool ExactDate(string d)=>!string.IsNullOrEmpty(d)&&d.Length==10&&!d.Contains("-00")&&DateTime.TryParseExact(d,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out _);
        // Verification manuelle sourcee (Reports/manual-resolved.json) : club du jeu (deplacement, ou confirmation si c'est son club), vide = hors du jeu (etranger ou libre, retire).
        [Serializable] public sealed class ManualResolution { public string club,note,source; }
        public sealed class CrossCheckReport { public List<string> removed=new List<string>(); public List<string> confirmed=new List<string>(),merged=new List<string>(),moved=new List<string>(),conflicts=new List<string>(),removedIds=new List<string>();public List<AbsentPlayer> remaining=new List<AbsentPlayer>(); }
        public static CrossCheckReport CrossCheckAbsents(Database db,WikiSquadFile file,IEnumerable<AbsentPlayer> absents,IDictionary<string,ResolvedPlayer> resolved,string asOf,IDictionary<string,ManualResolution> manual=null)
        {
            var rep=new CrossCheckReport();int season=BirthYear(asOf)-(asOf!=null&&asOf.Length>=7&&string.CompareOrdinal(asOf.Substring(5,2),"07")<0?1:0);
            var primary=file.clubs.Where(c=>string.IsNullOrEmpty(c.lang)||c.lang=="en").ToList();var map=MatchClubs(db,primary);
            var byTitle=new Dictionary<string,ClubData>();foreach(var kv in map)byTitle[kv.Key.title]=kv.Value;
            var lists=new List<(ClubData club,WikiPlayer w,Kind kind,bool loanIn,bool primary)>();
            foreach(var c in file.clubs)
            {
                ClubData g=null;
                if(string.IsNullOrEmpty(c.lang)||c.lang=="en")map.TryGetValue(c,out g);else if(c.sourceOf!=null)byTitle.TryGetValue(c.sourceOf,out g);
                if(g==null)continue;
                foreach(var w in c.players)if(CurrentSquadSection(w.section,season)){var k=Classify(w,out var li);lists.Add((g,w,k,li,string.IsNullOrEmpty(c.lang)||c.lang=="en"));}
            }
            var players=db.players.ToList();var byId=players.ToDictionary(p=>p.id);var loans=(db.initialLoans??Array.Empty<InitialLoan>()).ToList();
            string Birth(PlayerData p)=>!string.IsNullOrEmpty(p.evidence?.birthDate)?p.evidence.birthDate:p.birthDate;
            int Strength(WikiPlayer w,PlayerData p,string qid)
            {
                if(!string.IsNullOrEmpty(qid)&&w.qid==qid)return 2;
                int nc=Math.Max(NameMatch.Compat(TitleName(w),p.name),NameMatch.Compat(w.name??"",p.name));
                // Meme naissance : un nom commun autre que le seul nom de famille (des jumeaux partagent naissance et nom de famille).
                if(ExactDate(w.birthDate)&&w.birthDate==Birth(p)&&(nc>0||NameKeys(w.name??"").Intersect(NameKeys(p.name)).Any(t=>t!=NameMatch.Tokens(p.name).Last())))return 2;
                bool farBirth=ExactDate(w.birthDate)&&ExactDate(Birth(p))&&Math.Abs(BirthYear(w.birthDate)-PlayerYear(p))>2;
                return nc==3&&NameMatch.Tokens(p.name).Length>=2&&!farBirth?1:0;
            }
            // Doublon cree depuis Wikipedia au club vise : meme Wikidata (id wp-Q...) ou meme naissance complete et nom compatible avec l'entree de liste.
            PlayerData Duplicate(PlayerData p,string club,WikiPlayer w,string qid)=>players.FirstOrDefault(d=>d.id!=p.id&&d.team==club&&d.id.StartsWith("wp-")&&d.rosterSource==RosterSourceLabel&&
                ((!string.IsNullOrEmpty(qid)&&d.id=="wp-"+qid)||(Strength(w,p,qid)==2&&NameMatch.Compat(d.name,TitleName(w))==3)||(!string.IsNullOrEmpty(w.qid)&&d.id=="wp-"+w.qid&&Strength(w,p,qid)==2)||(ExactDate(Birth(d))&&Birth(d)==Birth(p)&&(NameMatch.Compat(d.name,TitleName(w))>0||NameMatch.Compat(d.name,w.name??"")>0))));
            void Merge(PlayerData p,PlayerData d)
            {
                if(d.number>0&&!players.Any(o=>o!=d&&o!=p&&o.team==d.team&&o.number==d.number))p.number=d.number;
                p.rosterSource=d.rosterSource;p.rosterAsOf=d.rosterAsOf;
                foreach(var l in loans.Where(l=>l.player==d.id).ToList()){loans.Remove(l);if(!loans.Any(o=>o.player==p.id)){l.player=p.id;loans.Add(l);}}
                players.Remove(d);rep.removedIds.Add(d.id);rep.merged.Add(p.name+" ("+p.id+") <- "+d.name+" ("+d.id+")");
            }
            foreach(var a in absents.OrderBy(a=>a.id,StringComparer.Ordinal))
            {
                if(!byId.TryGetValue(a.id,out var p)||p.team!=a.club||rep.removedIds.Contains(a.id))continue;
                string label=(a.clubName??p.team)+" : "+p.name;
                if(manual!=null&&manual.TryGetValue(a.id,out var mr))
                {
                    var mc=string.IsNullOrEmpty(mr.club)?null:db.clubs.FirstOrDefault(c=>c.id==mr.club);
                    if(mc==null){players.Remove(p);rep.removedIds.Add(p.id);rep.removed.Add(label+" : "+mr.note+" ("+mr.source+")");continue;}
                    if(mc.id==p.team){rep.confirmed.Add(label+" (vérifié : "+mr.source+")");continue;}
                    loans.RemoveAll(l=>l.player==p.id);p.team=mc.id;p.rosterSource=mr.source;p.rosterAsOf=asOf;
                    if(p.number>0&&players.Any(o=>o!=p&&o.team==mc.id&&o.number==p.number))p.number=Enumerable.Range(2,98).First(n=>!players.Any(o=>o!=p&&o.team==mc.id&&o.number==n));
                    rep.moved.Add(label+" -> "+mc.name+" : "+mr.note+" ("+mr.source+")");continue;
                }
                string qid=resolved!=null&&resolved.TryGetValue(a.id,out var r)&&r.status=="found"?r.qid:null;
                var hits=lists.Select(e=>(e,s:Strength(e.w,p,qid))).Where(h=>h.s>0).ToList();
                var own=hits.Where(h=>h.e.club.id==p.team).ToList();
                var other=hits.Where(h=>h.e.club.id!=p.team&&h.s==2&&h.e.kind==Kind.Active).GroupBy(h=>h.e.club.id).Select(g=>g.First()).ToList();
                var ownStay=own.Where(h=>h.e.kind!=Kind.LoanOut).ToList();
                var ownLoan=new List<(WikiPlayer w,ClubData dest,string until)>();
                foreach(var h in own.Where(h=>h.e.kind==Kind.LoanOut)){var m=LoanDest.Match((h.e.w.other??"").Trim());var dc=m.Success?FindClub(db,m.Groups[1].Value,p.team):null;if(dc!=null)ownLoan.Add((h.e.w,dc,ParseUntil(m.Groups[2].Value)));}
                // Listes natives parfois perimees : si seul un tableau natif du club le cite et qu'un autre club du jeu le liste aussi, rien n'est tranche.
                if(ownStay.Count>0&&other.Count>0&&!ownStay.Any(h=>h.e.primary)){rep.conflicts.Add(label+" : listé par son club (langue native) et par "+string.Join(", ",other.Select(h=>h.e.club.name))+" (non tranché)");rep.remaining.Add(a);continue;}
                if(ownStay.Count>0)
                {
                    if(other.Count>0)rep.conflicts.Add(label+" : aussi listé par "+string.Join(", ",other.Select(h=>h.e.club.name))+" (conservé)");
                    var best=ownStay.OrderByDescending(h=>h.s).First();var d=Duplicate(p,p.team,best.e.w,qid);if(d!=null)Merge(p,d);
                    rep.confirmed.Add(label+" ("+(best.e.kind==Kind.Youth?"jeunes/réserve, ":"")+best.e.w.section+")");continue;
                }
                if(ownLoan.Select(x=>x.dest.id).Distinct().Count()==1)
                {
                    var dest=ownLoan[0].dest;var d=Duplicate(p,dest.id,ownLoan[0].w,qid);if(d!=null)Merge(p,d);
                    loans.RemoveAll(l=>l.player==p.id);loans.Add(new InitialLoan{player=p.id,parent=p.team,until=ownLoan[0].until??DefaultLoanEnd});
                    p.team=dest.id;p.rosterSource=RosterSourceLabel;p.rosterAsOf=asOf;
                    if(p.number>0&&players.Any(o=>o!=p&&o.team==dest.id&&o.number==p.number))p.number=Enumerable.Range(2,98).First(n=>!players.Any(o=>o!=p&&o.team==dest.id&&o.number==n));
                    rep.moved.Add(label+" -> "+dest.name+" (prêt)");continue;
                }
                // Liste d'un autre club seule (souvent un tableau natif perime) : candidat signale, pas de deplacement.
                if(other.Count>0||ownLoan.Count>1)rep.conflicts.Add(label+" : listé par "+string.Join(", ",other.Select(h=>h.e.club.name).Concat(ownLoan.Select(x=>"prêt "+x.dest.name)))+" (non déplacé)");
                rep.remaining.Add(a);
            }
            db.players=players.ToArray();
            db.initialLoans=loans.Where(l=>players.Any(p=>p.id==l.player)).OrderBy(l=>l.player,StringComparer.Ordinal).ToArray();
            return rep;
        }
        // Plusieurs sources pour un meme club (anglais, francais, langue du pays) : la page modifiee en dernier qui est exploitable
        // (>= 15 joueurs actifs et la moitie de l'effectif connu reconnu) est retenue ; sinon union de toutes les sources.
        // Les arrivees Wikidata (section « Wikidata ») s'ajoutent toujours.
        public static List<WikiClub> MergeSources(Database db,IEnumerable<WikiClub> all,SquadSyncReport rep=null)
        {
            var list=all.ToList();var res=new List<WikiClub>();
            var primary=list.Where(c=>string.IsNullOrEmpty(c.lang)||c.lang=="en").ToList();
            var clubMap=MatchClubs(db,primary);
            var squads=db.players.GroupBy(p=>p.team).ToDictionary(g=>g.Key,g=>g.ToList());
            foreach(var en in primary)
            {
                var sources=new List<WikiClub>{en};sources.AddRange(list.Where(c=>!string.IsNullOrEmpty(c.lang)&&c.lang!="en"&&c.sourceOf==en.title));
                if(sources.Count==1){res.Add(en);continue;}
                var own=clubMap.TryGetValue(en,out var g)&&squads.TryGetValue(g.id,out var l0)?l0:new List<PlayerData>();
                // Une liste native n'est retenue que si elle est au moins aussi complete que la liste anglaise : les tableaux d'autres langues perdent parfois les joueurs sans article.
                foreach(var w in sources)w.players=w.players.Where(p=>!ClubToken.IsMatch(TitleName(p))).ToArray();
                (int act,float share) Stat(WikiClub w)
                {
                    var a=w.players.Where(p=>Classify(p,out _)==Kind.Active&&!(p.section??"").StartsWith("Wikidata")).ToList();
                    int m=own.Count(pl=>a.Any(x=>NameMatch.Compat(TitleName(x),pl.name)>0||NameMatch.Compat(x.name,pl.name)>0));
                    return (a.Count,own.Count==0?1f:m/(float)own.Count);
                }
                var stat=sources.ToDictionary(w=>w,Stat);
                bool Basic(WikiClub w)=>stat[w].act>=MinActiveToTrust&&stat[w].share>=MinMatchedShare;
                bool Usable(WikiClub w)=>Basic(w)&&(w==en||!Basic(en)||(stat[w].act>=.9f*stat[en].act&&stat[w].share>=stat[en].share));
                var ok=sources.Where(Usable).OrderByDescending(w=>w.timestamp??"",StringComparer.Ordinal).ToList();
                WikiClub chosen;
                if(ok.Count>0)
                {
                    var b=ok[0];chosen=new WikiClub{league=en.league,title=en.title,timestamp=b.timestamp,revid=b.revid,lang=null,clubQid=en.clubQid,seasonLinks=en.seasonLinks,players=b.players.ToArray()};
                    if(rep!=null&&b!=en)rep.problems.Add("source retenue pour "+en.title+" : "+b.lang+" "+b.title+" ("+b.timestamp+")");
                }
                else
                {
                    var seen=new HashSet<string>();var ps=new List<WikiPlayer>();
                    foreach(var w in sources.OrderByDescending(w=>w.timestamp??"",StringComparer.Ordinal))foreach(var p in w.players)if(seen.Add(string.IsNullOrEmpty(p.qid)?OpenDataImporter.Norm(TitleName(p)):p.qid))ps.Add(p);
                    chosen=new WikiClub{league=en.league,title=en.title,timestamp=sources.Max(w=>w.timestamp??""),revid=en.revid,clubQid=en.clubQid,seasonLinks=en.seasonLinks,players=ps.ToArray()};
                }
                var have=new HashSet<string>(chosen.players.Select(p=>OpenDataImporter.Norm(TitleName(p))));var haveQ=new HashSet<string>(chosen.players.Where(p=>!string.IsNullOrEmpty(p.qid)).Select(p=>p.qid));
                var extra=sources.SelectMany(w=>w.players).Where(p=>(p.section??"").StartsWith("Wikidata")&&!have.Contains(OpenDataImporter.Norm(TitleName(p)))&&(string.IsNullOrEmpty(p.qid)||!haveQ.Contains(p.qid))).GroupBy(p=>OpenDataImporter.Norm(TitleName(p))).Select(x=>x.First());
                chosen.players=chosen.players.Concat(extra).ToArray();
                res.Add(chosen);
            }
            return res;
        }

        static string ClubLabel(Database db,string id)=>db.clubs.FirstOrDefault(c=>c.id==id)?.name??id;
        static string NewId(Entry e)=>"wp-"+(!string.IsNullOrEmpty(e.w.qid)?e.w.qid:OpenDataImporter.Norm(TitleName(e.w)).Replace(' ','-')+"-"+e.game.id);

        static PlayerData NewPlayer(Entry e,string asOf)
        {
            var w=e.w;string name=TitleName(w);
            var main=MapWikiPosition(!string.IsNullOrEmpty(w.pos)?w.pos:w.posName);
            PositionFamiliarity.Assign(main,Array.Empty<string>(),null,"Droit","",out var positions,out var levels);
            int age=24;if(!string.IsNullOrEmpty(w.birthDate)&&DateTime.TryParse(w.birthDate,CultureInfo.InvariantCulture,DateTimeStyles.None,out var b))age=OpenDataImporter.AgeAt(w.birthDate,OpenDataImporter.ReferenceDate);
            var p=new PlayerData
            {
                id=NewId(e),name=name,team=e.game.id,position=EaFcMapping.Group(main),positions=positions,positionLevels=levels,nationality=!string.IsNullOrWhiteSpace(w.natName)?w.natName:Nationalities.Name(w.nat),preferredFoot=w.footName=="Left"?"Gauche":w.footName=="Right"?"Droit":"Droit",heightCm=w.heightCm>=140&&w.heightCm<=220?w.heightCm:0,
                photo="",source="https://en.wikipedia.org/wiki/"+Uri.EscapeDataString((w.wikiTitle??w.name).Replace(' ','_')),
                assessment="Évaluation Touchline (modèle ouvert) : joueur absent d’EA SPORTS FC 27 et de Transfermarkt ; effectif actuel lu sur Wikipédia. Référence de jeu, pas attributs mesurés.",
                valueSource="Estimation Touchline : modèle ouvert (non issu de Transfermarkt)",rosterSource=RosterSourceLabel,rosterAsOf=asOf,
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
    // Joueurs « absents de la liste » : leur page Wikipedia / Wikidata (tools/OpenData/resolve_players.py) dit ou ils jouent maintenant.
    public static class AbsentResolver
    {
        public static List<AbsentPlayer> Collect(SquadSyncReport rep,Database db)
        {
            var byId=db.players.ToDictionary(p=>p.id);var res=new List<AbsentPlayer>();
            foreach(var cr in rep.clubs)foreach(var id in cr.absentIds)
                if(byId.TryGetValue(id,out var p))res.Add(new AbsentPlayer{id=p.id,name=p.name,birthDate=!string.IsNullOrEmpty(p.evidence?.birthDate)?p.evidence.birthDate:p.birthDate,club=cr.clubId});
            return res.OrderBy(a=>a.id,StringComparer.Ordinal).ToList();
        }
        // Retraite : team "retired". Club du jeu : deplacement (pret : contrat vers l'ancien club). Club hors jeu : retire de la base (« a l'etranger »).
        // Page non trouvee ou sans club : reste en place, liste dans « non resolus » par club.
        public const string RecentSince="2026-06";
        static readonly Regex NotAClub=new Regex(@"national|regional|\bunder\b|\bU-?\d\d\b|Olympic (football )?team|\bB$|\bII$|\bIII$|Reserves?|Youth|Academy|Castilla|Jong |Primavera|Retired|Free agent|Unattached|\bFortuna$",RegexOptions.IgnoreCase);
        public static void Apply(Database db,SquadSyncReport rep,IDictionary<string,ResolvedPlayer> resolved)
        {
            var players=db.players.ToList();var byId=players.ToDictionary(p=>p.id);var remove=new HashSet<string>();
            var loans=(db.initialLoans??Array.Empty<InitialLoan>()).ToList();
            foreach(var cr in rep.clubs)
                foreach(var id in cr.absentIds.ToList())
                {
                    if(!byId.TryGetValue(id,out var p))continue;
                    void Unres(string why){rep.unresolved.Add(cr.clubName+" : "+p.name+" ("+why+")");rep.unresolvedPlayers.Add(new AbsentPlayer{id=p.id,name=p.name,birthDate=!string.IsNullOrEmpty(p.evidence?.birthDate)?p.evidence.birthDate:p.birthDate,club=cr.clubId,clubName=cr.clubName,reason=why});}
                    if(resolved==null||!resolved.TryGetValue(id,out var r)||r.status!="found"){Unres("page introuvable");continue;}
                    if(r.retired){p.team="retired";rep.retired.Add(cr.clubName+" : "+p.name);continue;}
                    string raw=null;bool trusted=false;
                    if(!string.IsNullOrWhiteSpace(r.currentClub)&&!NotAClub.IsMatch(r.currentClub)){raw=r.currentClub;trusted=true;}
                    else
                    {
                        // Infobox des Wikipedia natives : un club n'est retenu que si deux langues concordent, ou si une seule langue le donne et que c'est le club actuel du jeu (confirmation).
                        var votes=new Dictionary<string,(string raw,int n,ClubData club)>();int total=0;
                        foreach(var ic in r.infoClubs??Array.Empty<string>())
                        {
                            int k=ic.IndexOf(':');var v=k>=0?ic.Substring(k+1).Trim():ic;
                            if(v.Length<=2||NotAClub.IsMatch(v))continue;total++;
                            var cg=SquadSync.FindClub(db,v);string key=cg!=null?"c"+cg.id:OpenDataImporter.Norm(v);
                            votes[key]=votes.TryGetValue(key,out var o)?(o.raw,o.n+1,o.club):(v,1,cg);
                        }
                        var top=votes.Values.OrderByDescending(x=>x.n).ThenBy(x=>x.raw,StringComparer.Ordinal).FirstOrDefault();
                        if(top.n>=2||(top.n==1&&top.club?.id==p.team)){raw=top.raw;trusted=true;}
                    }
                    if(raw==null&&!string.IsNullOrWhiteSpace(r.p54Club)&&!NotAClub.IsMatch(r.p54Club))raw=r.p54Club;
                    string why=null;ClubData club=raw==null?null:SquadSync.FindClub(db,raw);
                    // Wikidata (P54 sans fin) : seule une arrivee posterieure a la base EA (septembre 2026) fait foi ; une vieille ligne ne contredit pas la base.
                    if(raw!=null&&!trusted&&string.CompareOrdinal(r.p54Start??"",RecentSince)<0&&club?.id!=p.team){why="Wikidata : "+raw+" depuis "+(r.p54Start??"?");raw=null;club=null;}
                    if(raw==null)
                    {
                        // Article de saison du club (section de transferts) : un seul club du jeu cite en dehors de son club actuel.
                        var cands=(r.seasonClubs??Array.Empty<string>()).Select(t=>SquadSync.FindClub(db,t,p.team)).Where(c=>c!=null).GroupBy(c=>c.id).Select(g=>g.First()).ToList();
                        if(cands.Count==1){club=cands[0];raw=club.name;if(r.seasonLoan)r.loan=true;}
                        else{Unres(why??(r.lastClub!=null?"dernier club "+r.lastClub+" jusqu'au "+r.lastEnd:"aucun club courant"));continue;}
                    }
                    else if(club==null)
                    {
                        remove.Add(p.id);rep.abroad.Add(cr.clubName+" : "+p.name+" -> "+raw);continue;
                    }
                    if(club.id==p.team){rep.resolvedKept.Add(cr.clubName+" : "+p.name);continue;}
                    string old=p.team;p.team=club.id;
                    rep.resolvedMoved.Add(cr.clubName+" : "+p.name+" -> "+club.name+(r.loan?" (prêt)":""));
                    loans.RemoveAll(l=>l.player==p.id);
                    if(r.loan)loans.Add(new InitialLoan{player=p.id,parent=old,until=SquadSync.DefaultLoanEnd});
                }
            players.RemoveAll(p=>remove.Contains(p.id));
            db.players=players.ToArray();rep.removedIds.AddRange(remove);
            db.initialLoans=loans.Where(l=>players.Any(p=>p.id==l.player)).OrderBy(l=>l.player,StringComparer.Ordinal).ToArray();
        }
    }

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
