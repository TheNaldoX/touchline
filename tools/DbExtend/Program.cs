// Extension de la base 2026/27 (feat/bdd-extension) : nouveaux championnats et clubs, effectifs actuels lus sur Wikipedia (CC BY-SA 4.0),
// identites, postes, valeurs et contrats rapproches de Transfermarkt (salimt/football-datasets, instantane 2025, fichiers CSV jamais commites).
// Usage : dotnet run -c Release -- <Assets/Touchline> <wikipedia-squads.json[,autre.json]> <dossier transfermarkt (CSV)> <rapport.md> <date du releve AAAA-MM-JJ>
// Additif et deterministe : ne touche pas aux effectifs des clubs deja dans la base ; un joueur deja present (meme naissance, nom compatible) est deplace, il garde sa note EA.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Touchline.Core;

static class P
{
    sealed class Spec { public string id,name,country,en,format,wikiLeague,group;public int tier;public double medianM; }
    // Niveau : revenu median (M euros) ; reperes du jeu : pol.1 10, rou.1 8, ger.3 6, irl.1 2,5, eng.3 5.
    static Spec[] Specs=
    {
        S("fra.3","Championnat National","France","France",3,"double",3,"fra.3"),
        S("sui.2","Challenge League","Suisse","Switzerland",2,"quadruple",3,"sui.2"),
        S("uae.1","UAE Pro League","Émirats arabes unis","United Arab Emirates",1,"double",40,"uae.1"),
        S("tha.1","Thai League 1","Thaïlande","Thailand",1,"double",8,"tha.1"),
        S("qat.1","Qatar Stars League","Qatar","Qatar",1,"double",25,"qat.1"),
        S("gre.1","Super League","Grèce","Greece",1,"double",12,"gre.1"),
        S("cze.1","Chance Liga","Tchéquie","Czech Republic",1,"double",12,"cze.1"),
        S("cro.1","SuperSport HNL","Croatie","Croatia",1,"quadruple",8,"cro.1"),
        S("srb.1","SuperLiga","Serbie","Serbia",1,"double",6,"srb.1"),
        S("ukr.1","Premier-Liha","Ukraine","Ukraine",1,"double",7,"ukr.1"),
        S("isr.1","Ligat ha'Al","Israël","Israel",1,"double",8,"isr.1"),
        S("cyp.1","First Division","Chypre","Cyprus",1,"double",5,"cyp.1"),
        S("hun.1","NB I","Hongrie","Hungary",1,"double",6,"hun.1"),
        S("mar.1","Botola Pro","Maroc","Morocco",1,"double",4,"mar.1"),
        S("alg.1","Ligue 1 Mobilis","Algérie","Algeria",1,"double",2.5,"alg.1"),
        S("tun.1","Ligue 1","Tunisie","Tunisia",1,"double",2.5,"tun.1"),
        S("egy.1","Premier League","Égypte","Egypt",1,"double",8,"egy.1"),
        S("par.1","Primera División","Paraguay","Paraguay",1,"double",6,"par.1"),
        S("bol.1","División Profesional","Bolivie","Bolivia",1,"double",4,"bol.1"),
        S("ven.1","Liga FUTVE","Venezuela","Venezuela",1,"double",3,"ven.1"),
        S("ita.3a","Serie C · Girone A","Italie","Italy",3,"double",3,"ita.3","A"),S("ita.3b","Serie C · Girone B","Italie","Italy",3,"double",3,"ita.3","B"),S("ita.3c","Serie C · Girone C","Italie","Italy",3,"double",3,"ita.3","C"),
        S("esp.3a","Primera Federación · Groupe 1","Espagne","Spain",3,"double",2.5,"esp.3","1"),S("esp.3b","Primera Federación · Groupe 2","Espagne","Spain",3,"double",2.5,"esp.3","2"),
    };
    static Spec S(string id,string name,string country,string en,int tier,string format,double med,string wl,string group="")=>new Spec{id=id,name=name,country=country,en=en,tier=tier,format=format,medianM=med,wikiLeague=wl,group=group};
    // Ligues dont la liste de clubs vient d'une saison anterieure (page 2026/27 absente de Wikipedia a la date du releve) : signalees dans le rapport et dans sourceSeason.
    static readonly Dictionary<string,string> StaleList=new Dictionary<string,string>
    {
        {"fra.3","liste de clubs 2025/26 (page 2026/27 absente) : montées et descentes de 2026 non appliquées"},
        {"par.1","liste de clubs de la saison 2025 (page 2026 absente)"},{"bol.1","liste de clubs de la saison 2025 (page 2026 absente)"},{"ven.1","liste de clubs de la saison 2025 (page 2026 absente)"},
    };
    // Relegues ou promus en 2026 (infobox 2025/26) : exclus de la liste 2025/26 du National.
    static readonly HashSet<string> Excluded=new HashSet<string>{"LB Châteauroux","Stade Briochin","Dijon FCO","FC Sochaux-Montbéliard"};
    static string GroupKey(string g){g=(g??"").ToUpperInvariant();return g=="I"||g=="1"?"1":g=="II"||g=="2"?"2":g=="III"||g=="3"?"3":g;}
    // Equipes reservees (Serie C, Primera Federacion) : exclues des coupes et des promotions (Club.reserve).
    static bool IsReserveName(string t)=>System.Text.RegularExpressions.Regex.IsMatch(t??"",@"(\bU-?2[0-3]\b|\bNext Gen\b|\bFuturo\b|\bII\b|\bCastilla\b|\bAtl[eè]tic\b|\bFilial\b|\bReserves?\b|\bPromesas\b|\bB$|\bB \()");
    static string Cc(string leagueId)=>leagueId.Split('.')[0];
    sealed class Tm { public string id,name,birth,club,clubId,cit,pos,foot,contract;public int h;public long value;public string valueDate; }
    static string D(Dictionary<string,string> r,string k)=>r.TryGetValue(k,out var v)?v:"";

    static void Main(string[] a)
    {
        var opt=new JsonSerializerOptions{IncludeFields=true,DefaultIgnoreCondition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull};
        var enc=new JsonSerializerOptions{Encoder=System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping};
        string data=Path.Combine(a[0],"Resources","Data"),dbPath=Path.Combine(data,"database.json"),provPath=Path.Combine(data,"data-provenance.json");
        if(a.Length>5&&a[5]!="")Specs=Specs.Where(x=>!a[5].Split(',').Contains(x.id)).ToArray();   // championnats trop incomplets (< 8 clubs avec dates de naissance reelles) : non ajoutes
        string asOf=a[4];var text=File.ReadAllText(dbPath);var db=JsonSerializer.Deserialize<Database>(text,opt);var root=JsonNode.Parse(text);var prov=JsonNode.Parse(File.ReadAllText(provPath));
        var rep=new StringBuilder();int before=db.players.Length;
        // --- Wikipedia : clubs et effectifs
        var wiki=new List<WikiClub>();var leagueClubPages=new Dictionary<string,List<string>>();var problems=new List<string>();
        foreach(var f in a[1].Split(',')){var wf=JsonSerializer.Deserialize<WikiSquadFile>(File.ReadAllText(f),opt);wiki.AddRange(wf.clubs.Where(c=>string.IsNullOrEmpty(c.sourceOf)&&c.lang!="fr"||c.lang=="fr"&&false));problems.AddRange(wf.problems??new string[0]);
            using var doc=JsonDocument.Parse(File.ReadAllText(f));foreach(var l in doc.RootElement.GetProperty("leagues").EnumerateObject())leagueClubPages[l.Name]=l.Value.GetProperty("clubPages").EnumerateArray().Select(x=>x.GetString()).ToList();}
        wiki=wiki.GroupBy(c=>c.league+"|"+c.title).Select(g=>g.OrderByDescending(c=>c.players.Length).First()).ToList();
        // --- Transfermarkt
        string tmDir=a[2];var tm=LoadTm(tmDir,out var tmClubCountry);
        var tmByDob=tm.Where(t=>t.birth.Length>=10).GroupBy(t=>t.birth).ToDictionary(g=>g.Key,g=>g.ToList());
        var tmByClub=tm.GroupBy(t=>t.clubId).ToDictionary(g=>g.Key,g=>g.ToList());
        var tmClubName=tm.GroupBy(t=>t.clubId).ToDictionary(g=>g.Key,g=>g.First().club);
        // --- base existante
        var byIdP=db.players.ToDictionary(p=>p.id);var existingByDob=db.players.Where(p=>!string.IsNullOrEmpty(p.birthDate)).GroupBy(p=>p.birthDate).ToDictionary(g=>g.Key,g=>g.ToList());
        var clubsArr=root["clubs"].AsArray();var playersArr=root["players"].AsArray();var leaguesArr=root["leagues"].AsArray();
        var pa=prov["players"].AsArray();var pc=prov["clubs"].AsArray();
        var newClubs=new List<(ClubData c,Spec s,WikiClub w)>();var created=new List<PlayerData>();var moved=new List<string>();var flags=new List<string>();
        var squadOf=new Dictionary<string,List<PlayerData>>();var usedClubIds=new HashSet<string>(db.clubs.Select(c=>c.id));var stats=new Dictionary<string,int[]>();   // ligue -> clubs, joueurs, existants, TM apparies, sans naissance
        var placed=new HashSet<string>();var createdIds=new HashSet<string>();
        var leagueClubs=new Dictionary<string,List<string>>();   // ligue -> ids de clubs (existants ou crees)
        var existingMoved=new Dictionary<string,string>();   // id de club existant -> ligue
        foreach(var spec in Specs)
        {
            var ws=wiki.Where(w=>w.league==spec.wikiLeague&&(spec.group==""||GroupKey(w.group)==GroupKey(spec.group))).ToList();
            if(ws.Count==0){flags.Add($"{spec.id} : aucun club lu sur Wikipédia (voir problèmes de récupération)");continue;}
            leagueClubs[spec.id]=new List<string>();stats[spec.id]=new int[5];if(StaleList.TryGetValue(spec.id,out var sl))flags.Add($"{spec.id} : {sl}");
            foreach(var w in ws.OrderBy(w=>w.title,StringComparer.Ordinal))
            {
                if(Excluded.Contains(w.title)&&spec.id=="fra.3"){flags.Add($"{spec.id} : {w.title} exclu (relégué ou promu en 2026)");continue;}
                // Club existant du meme pays (ou du vivier europe) ?
                bool reserveName=IsReserveName(w.title);
                var cand=db.clubs.Where(c=>!c.reserve&&!reserveName&&(c.country==spec.country)).Select(c=>(c,s:ClubNameMatch.Similarity(w.title,c.name))).Where(x=>x.s>=SquadSync.ClubMatchMinimum).OrderByDescending(x=>x.s).FirstOrDefault();
                if(cand.c!=null&&cand.c.league!=spec.id&&cand.c.league!="europe"&&!Specs.Any(s=>s.id==cand.c.league)&&cand.s<.95f)cand=(null,0f);   // ressemblance partielle avec un club d'un autre championnat : club distinct
                if(cand.c!=null)
                {
                    bool otherLeague=cand.c.league!=spec.id&&cand.c.league!="europe"&&!Specs.Any(s=>s.id==cand.c.league);
                    if(otherLeague){flags.Add($"{spec.id} : {w.title} correspond au club existant {cand.c.name} ({cand.c.league}) : ignoré, pas de doublon");continue;}
                    if(existingMoved.ContainsKey(cand.c.id))continue;
                    existingMoved[cand.c.id]=spec.id;leagueClubs[spec.id].Add(cand.c.id);stats[spec.id][0]++;stats[spec.id][2]++;continue;
                }
                // Nouveau club : effectif Wikipedia, completé/remplacé par Transfermarkt (instantane 2025) seulement si trop court ; non vérifié 26/27 alors.
                var players=w.players.Where(p=>!(p.section??"").ToLowerInvariant().Contains("loan")&&!(p.section??"").ToLowerInvariant().Contains("prêt")).ToList();
                var seen=new HashSet<string>();players=players.Where(p=>seen.Add(string.IsNullOrEmpty(p.qid)?OpenDataImporter.Norm(Title(p)):p.qid)).ToList();
                string clubId=NewClubId(spec,w.title,usedClubIds);
                var poolIds=tmClubName.Where(kv=>tmClubCountry.TryGetValue(kv.Key,out var cn)&&cn==spec.en&&ClubNameMatch.Similarity(w.title,kv.Value)>=.8f).Select(kv=>kv.Key).ToList();
                var clubPool=poolIds.SelectMany(i=>tmByClub[i]).ToList();
                var movedHere=new List<(PlayerData p,string team,string src,string asOf,int idx)>();
                var squad=new List<PlayerData>();var tmUsed=0;var stale=false;int noBirth=0;
                foreach(var wp in players)
                {
                    var t=FindTm(wp,w.title,tmByDob,clubPool);if(t!=null)tmUsed++;
                    // Joueur deja dans la base (meme naissance, nom compatible) : deplace, note EA conservee.
                    var ex=FindExisting(wp,t,existingByDob);
                    if(ex!=null&&(squad.Contains(ex)||placed.Contains(ex.id)))continue;   // deja place (liste en double ou pret)
                    if(ex!=null&&db.clubs.Any(c=>c.id==ex.team)&&!existingMoved.ContainsKey(ex.team)&&!leagueClubs.Values.Any(l=>l.Contains(ex.team))){var oldTeam=ex.team;movedHere.Add((ex,oldTeam,ex.rosterSource,ex.rosterAsOf,moved.Count));ex.team=clubId;ex.rosterSource=RosterLabel;ex.rosterAsOf=asOf;squad.Add(ex);placed.Add(ex.id);moved.Add(ex.name+" : "+oldTeam+" → "+w.title);stats[spec.id][2]++;continue;}
                    var np=NewPlayer(wp,t,clubId,asOf);if(np==null){stats[spec.id][4]++;continue;}if(!createdIds.Add(np.id)||byIdP.ContainsKey(np.id))continue;squad.Add(np);created.Add(np);
                }
                if(squad.Count<16)
                {
                    // Repli : club connu de Transfermarkt (meme pays) -> effectif de l'instantane 2025, signale.
                    var best=tmClubName.Where(kv=>tmClubCountry.TryGetValue(kv.Key,out var cn)&&cn==spec.en).Select(kv=>(kv.Key,s:ClubNameMatch.Similarity(w.title,kv.Value))).Where(x=>x.s>=.8f).OrderByDescending(x=>x.s).FirstOrDefault();
                    if(best.Key!=null&&tmByClub[best.Key].Count>=16)
                    {
                        foreach(var t in tmByClub[best.Key].Take(34)){if(squad.Any(p=>p.tmId==t.id))continue;var np=NewPlayer(null,t,clubId,asOf);if(np==null||!createdIds.Add(np.id)||byIdP.ContainsKey(np.id))continue;squad.Add(np);created.Add(np);tmUsed++;}
                        stale=true;flags.Add($"{spec.id} : {w.title} — effectif Wikipédia incomplet ({players.Count}), complété par Transfermarkt (instantané 2025, non vérifié 26/27)");
                    }
                }
                if(squad.Count<16){flags.Add($"{spec.id} : {w.title} — club NON ajouté : {squad.Count} joueurs vérifiables seulement");foreach(var p in squad)if(created.Contains(p))created.Remove(p);
                    foreach(var m in movedHere){m.p.team=m.team;m.p.rosterSource=m.src;m.p.rosterAsOf=m.asOf;placed.Remove(m.p.id);moved.Remove(m.p.name+" : "+m.team+" → "+w.title);}   // club non ajoute : les joueurs deplaces retournent a leur club
                    continue;}
                foreach(var extra in squad.Skip(34))created.Remove(extra);   // plus de 34 joueurs : seuls les 34 premiers sont gardes (pas d'orphelin dans la base)
                squad=squad.Take(34).ToList();
                var club=new ClubData{id=clubId,name=ClubDisplay(w.title),league=spec.id,country=spec.country,color=Color(clubId),logo="",playable=true,reserve=reserveName,
                    rosterSource=stale?"Wikipédia (CC BY-SA 4.0) + Transfermarkt (instantané 2025, non vérifié 26/27)":RosterLabel,rosterAsOf=asOf,sourceSeason="2026-27 "+spec.name+(stale?" · effectif partiellement non vérifié":"")+(StaleList.ContainsKey(spec.id)?" · "+StaleList[spec.id]:""),
                    stadium="Stade non documenté",stadiumSource="Non documenté dans les sources de cette extension",stadiumCapacity=0,capacitySource="Capacité non documentée"};
                newClubs.Add((club,spec,w));squadOf[clubId]=squad;leagueClubs[spec.id].Add(clubId);stats[spec.id][0]++;stats[spec.id][1]+=squad.Count;stats[spec.id][3]+=tmUsed;stats[spec.id][4]+=noBirth;
                if(!stale&&players.Count<20)flags.Add($"{spec.id} : {w.title} — effectif Wikipédia court ({players.Count})");
            }
            foreach(var c in db.clubs.Where(c=>c.league==spec.id&&!existingMoved.ContainsKey(c.id)&&!newClubs.Any(n=>n.c.id==c.id)))flags.Add($"{spec.id} : club existant {c.name} absent de la page de saison 2026/27 : conservé dans le championnat (à vérifier)");
            // clubs de la page de saison sans effectif lu
            foreach(var t in leagueClubPages.GetValueOrDefault(spec.wikiLeague,new List<string>()))if(!wiki.Any(w=>w.league==spec.wikiLeague&&OpenDataImporter.Norm(w.title)==OpenDataImporter.Norm(t))&&(spec.group==""))flags.Add($"{spec.id} : {t} — présent sur la page de saison, effectif Wikipédia non lu : club non ajouté");
        }
        // --- notes, potentiel, valeur, salaire
        var revenues=new Dictionary<string,long>();
        foreach(var spec in Specs)
        {
            if(!leagueClubs.TryGetValue(spec.id,out var ids))continue;
            var mine=newClubs.Where(n=>n.s==spec).ToList();if(mine.Count==0)continue;
            double Strength(string id)=>squadOf[id].Where(p=>p.value>0).OrderByDescending(p=>p.value).Take(14).Sum(p=>(double)p.value);
            var anyValue=mine.Any(n=>Strength(n.c.id)>0);
            var order=mine.OrderBy(n=>anyValue?Strength(n.c.id)+OpenDataRatings.Unit(n.c.id,5):OpenDataRatings.Unit(n.c.id,5)).ToList();
            var strength=new List<(string id,float strength,bool reserve)>();
            for(int i=0;i<order.Count;i++)strength.Add((order[i].c.id,i,order[i].c.reserve));
            foreach(var kv in LeagueRevenueModel.Revenues(spec.medianM*1e6,strength))revenues[kv.Key]=kv.Value;
            for(int i=0;i<order.Count;i++)
            {
                var c=order[i].c;c.annualRevenue=revenues[c.id];float pct=order.Count>1?i/(float)(order.Count-1):.5f;
                RateSquad(squadOf[c.id],OpenDataRatings.LeagueMean(spec.id,spec.tier),pct,spec);WageModel.ScaleSquad(squadOf[c.id],c.annualRevenue);
                AssignNumbers(squadOf[c.id]);
            }
        }
        // --- ecriture : joueurs, clubs, championnats, regles, provenance
        var movedIds=new HashSet<string>(moved.Select(m=>m));   // (info seulement)
        foreach(var n in playersArr){var id=n["id"].ToString();if(byIdP.TryGetValue(id,out var pp)&&n["team"]?.ToString()!=pp.team){n["team"]=pp.team;n["rosterSource"]=pp.rosterSource;n["rosterAsOf"]=pp.rosterAsOf;}}
        foreach(var p in created)playersArr.Add(JsonNode.Parse(JsonSerializer.Serialize(p,opt)));
        var haveP=pa.ToDictionary(n=>n["id"].ToString());
        foreach(var (c,spec,w) in newClubs)
        {
            var cj=new JsonObject{["id"]=c.id,["name"]=c.name,["short"]=Short(c.name),["league"]=c.league,["country"]=c.country,["color"]=c.color,["logo"]="",["source"]="https://github.com/salimt/football-datasets",["playable"]=true,["stadium"]=c.stadium,["reserve"]=c.reserve,
                ["sourceSeason"]=c.sourceSeason,["initialLeague"]=c.league,["annualRevenue"]=c.annualRevenue,["financeSource"]="Modèle de jeu · revenus estimés selon le niveau du championnat et la valeur de l'effectif",["stadiumSource"]=c.stadiumSource,["stadiumCapacity"]=0,["capacitySource"]=c.capacitySource,
                ["rosterSource"]=c.rosterSource,["rosterAsOf"]=asOf,["referenceRevenue"]=0};
            clubsArr.Add(cj);string url=WikiUrl(w);
            pc.Add(new JsonObject{["id"]=c.id,["rosterUrl"]=url,["rosterAsOf"]=Day(w,asOf),["financeSource"]="Modèle de jeu · revenus estimés"});
            foreach(var p in squadOf[c.id])
            {
                if(haveP.TryGetValue(p.id,out var ex)){ex["baselineClub"]=c.id;ex["rosterUrl"]=url;ex["rosterAsOf"]=Day(w,asOf);continue;}
                var tmp=tm.FirstOrDefault(t=>t.id==p.tmId);bool isTm=!string.IsNullOrEmpty(p.tmId);
                var n=new JsonObject{["id"]=p.id,["baselineClub"]=c.id,["identityUrl"]=p.source??"",["rosterUrl"]=url,["rosterAsOf"]=Day(w,asOf),["ratingProvider"]="Touchline",["ratingEdition"]="Modèle ouvert v"+OpenDataRatings.ModelVersion+(isTm?" + valeur Transfermarkt":""),
                    ["ratingUrl"]=isTm?"https://www.transfermarkt.com/-/profil/spieler/"+p.tmId:"",["ratingDate"]=asOf,["valueUrl"]=isTm?"https://www.transfermarkt.com/-/profil/spieler/"+p.tmId:"",["valueDate"]=isTm?"2025-09":"",["referenceValue"]=isTm?p.value:0,["salaryStatus"]="simulation",["contractStatus"]="simulation"};
                pa.Add(n);haveP[p.id]=n;
            }
        }
        foreach(var n in clubsArr){var id=n["id"].ToString();if(existingMoved.TryGetValue(id,out var lg)){n["league"]=lg;n["initialLeague"]=lg;n["playable"]=true;var s=Specs.First(x=>x.id==lg);n["country"]=s.country;}}
        // championnats
        var gen=new[]{"Calendrier généré par le moteur (aller-retour)"};
        foreach(var spec in Specs)
        {
            if(!leagueClubs.TryGetValue(spec.id,out var ids)||ids.Count<2)continue;
            string format=spec.format;if(spec.id=="gre.1"&&ids.Count==14)format="splitGreek";
            var old=leaguesArr.FirstOrDefault(l=>l["id"].ToString()==spec.id)?.AsObject();
            if(old!=null){old.Remove("scoutingOnly");old["format"]=format;old["name"]=spec.name;old["tier"]=spec.tier;old["sourceSeason"]=JsonNode.Parse("{\"displayName\":\"2026-27\",\"year\":2026}");old["calendarSource"]=gen[0];}
            else leaguesArr.Add(new JsonObject{["id"]=spec.id,["name"]=spec.name,["country"]=spec.country,["sourceSeason"]=JsonNode.Parse("{\"displayName\":\"2026-27\",\"year\":2026}"),["tier"]=spec.tier,["calendarSource"]=gen[0],["format"]=format});
        }
        // montees/descentes simples (mode « direct » : sans barrage), declarees provisoires
        var rules=root["pyramidRules"].AsArray();
        void Rule(string up,string low,int n,string note){if(!leagueClubs.ContainsKey(low)||!db.leagues.Any(l=>l.id==up))return;rules.Add(JsonNode.Parse(JsonSerializer.Serialize(new{upper=up,lower=low,direct=n,down=n,mode="direct",provisionalRules=true,description=note,source="Règle simplifiée Touchline (sans barrage) : à vérifier auprès des règlements fédéraux"})));}
        Rule("fra.2","fra.3",3,"Ligue 2 / National : trois montées directes, trois descentes (règle simplifiée, sans barrage).");
        Rule("sui.1","sui.2",1,"Super League / Challenge League : une montée, une descente (règle simplifiée, sans barrage).");
        // provenance globale
        string tail=" Extension 2026/27 : clubs et effectifs lus sur Wikipédia (CC BY-SA 4.0) le "+asOf+", identités et valeurs rapprochées de Transfermarkt (salimt/football-datasets, instantané 2025) ; notes du modèle ouvert Touchline.";
        string p0=root["provenance"]?.ToString()??"";int cut=p0.IndexOf(" Extension 2026/27",StringComparison.Ordinal);if(cut>=0)p0=p0.Substring(0,cut);root["provenance"]=p0+tail;
        File.WriteAllText(dbPath,root.ToJsonString(enc));File.WriteAllText(provPath,prov.ToJsonString(enc));
        // rapport
        rep.AppendLine("# Extension de la base 2026/27 (feat/bdd-extension)").AppendLine();
        rep.AppendLine($"Relevé Wikipédia du {asOf}. Joueurs : {before} → {before+created.Count} (+{created.Count} créés, {moved.Count} déplacés depuis la base avec leur note EA). Clubs créés : {newClubs.Count} ; clubs existants rattachés à un nouveau championnat : {existingMoved.Count}.").AppendLine();
        rep.AppendLine("| Championnat | Clubs | Créés (joueurs) | Déjà dans la base (clubs rattachés / joueurs déplacés) | Joueurs appariés Transfermarkt | Retirés (sans date de naissance sourcée) |").AppendLine("|---|---|---|---|---|---|");
        foreach(var s in Specs)if(stats.TryGetValue(s.id,out var st))rep.AppendLine($"| {s.id} {s.name} | {leagueClubs[s.id].Count} | {st[1]} | {st[2]} | {st[3]} | {st[4]} |");
        rep.AppendLine().AppendLine("## À signaler").AppendLine();foreach(var f in flags)rep.AppendLine("- "+f);
        rep.AppendLine().AppendLine("## Joueurs déplacés (déjà dans la base)").AppendLine();foreach(var m in moved.Take(200))rep.AppendLine("- "+m);
        rep.AppendLine().AppendLine("## Clubs existants rattachés").AppendLine();foreach(var kv in existingMoved)rep.AppendLine("- "+db.clubs.First(c=>c.id==kv.Key).name+" → "+kv.Value);
        rep.AppendLine().AppendLine("## Problèmes de récupération Wikipédia").AppendLine();foreach(var p in problems)rep.AppendLine("- "+p);
        File.WriteAllText(a[3],rep.ToString());Console.WriteLine(string.Join("\n",rep.ToString().Split('\n').Take(40)));
    }

    const string RosterLabel="Wikipédia (CC BY-SA 4.0), effectif actuel du club";
    static string Title(WikiPlayer w){var t=string.IsNullOrWhiteSpace(w.wikiTitle)?w.name:w.wikiTitle;int i=t.IndexOf(" (",StringComparison.Ordinal);return (i>0?t.Substring(0,i):t).Trim();}
    static string WikiUrl(WikiClub w)=>"https://en.wikipedia.org/w/index.php?title="+Uri.EscapeDataString(w.title.Replace(' ','_'))+"&oldid="+w.revid;
    static string Day(WikiClub w,string asOf)=>!string.IsNullOrEmpty(w.timestamp)&&w.timestamp.Length>=10?w.timestamp.Substring(0,10):asOf;
    static string ClubDisplay(string t){int i=t.IndexOf(" (",StringComparison.Ordinal);return (i>0?t.Substring(0,i):t).Trim();}
    static string NewClubId(Spec s,string title,HashSet<string> used){string id="wp-"+Cc(s.id)+"-"+OpenDataImporter.Norm(ClubDisplay(title)).Replace(' ','-');string b=id;int k=2;while(!used.Add(id))id=b+"-"+k++;return id;}
    static string Short(string name)
    {
        var t=OpenDataImporter.Norm(name).Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries).Where(x=>x.Length>1&&!char.IsDigit(x[0])).ToArray();if(t.Length==0)return "CLB";
        string s=t.Length==1?t[0]:string.Concat(t.Take(3).Select(x=>x[0]));if(s.Length<3)s=(string.Concat(t)+"xxx").Substring(0,3);return s.Substring(0,Math.Min(4,s.Length)).ToUpperInvariant();
    }
    static string Color(string id)
    {
        double h=OpenDataRatings.Unit(id,57)*360,s=.55,v=.7;double c=v*s,x=c*(1-Math.Abs(h/60%2-1)),m=v-c;double r,g,b;int k=(int)(h/60);
        switch(k){case 0:r=c;g=x;b=0;break;case 1:r=x;g=c;b=0;break;case 2:r=0;g=c;b=x;break;case 3:r=0;g=x;b=c;break;case 4:r=x;g=0;b=c;break;default:r=c;g=0;b=x;break;}
        return "#"+((int)((r+m)*255)).ToString("x2")+((int)((g+m)*255)).ToString("x2")+((int)((b+m)*255)).ToString("x2");
    }
    static List<Tm> LoadTm(string dir,out Dictionary<string,string> clubCountry)
    {
        var vals=new Dictionary<string,(string d,long v)>();
        foreach(var r in Csv.Rows(Path.Combine(dir,"player_latest_market_value.csv"))){var id=D(r,"player_id");if(!long.TryParse(Math.Round(double.Parse(D(r,"value"),CultureInfo.InvariantCulture)).ToString(CultureInfo.InvariantCulture),out var v))continue;var d=D(r,"date_unix");if(!vals.TryGetValue(id,out var o)||string.CompareOrdinal(d,o.d)>=0)vals[id]=(d,v);}
        clubCountry=new Dictionary<string,string>();
        foreach(var r in Csv.Rows(Path.Combine(dir,"team_details.csv"))){var id=D(r,"club_id");if(!string.IsNullOrEmpty(id)&&!string.IsNullOrEmpty(D(r,"country_name")))clubCountry[id]=D(r,"country_name");}
        var list=new List<Tm>();
        foreach(var r in Csv.Rows(Path.Combine(dir,"player_profiles.csv")))
        {
            string club=D(r,"current_club_name");if(club==""||club=="Retired"||club=="Without Club"||club=="Career break"||D(r,"date_of_death")!="")continue;
            var t=new Tm{id=D(r,"player_id"),name=System.Text.RegularExpressions.Regex.Replace(D(r,"player_name"),@"\s*\(\d+\)$",""),birth=D(r,"date_of_birth"),club=club,clubId=D(r,"current_club_id"),cit=D(r,"citizenship"),pos=D(r,"position"),foot=D(r,"foot"),contract=D(r,"contract_expires")};
            if(double.TryParse(D(r,"height"),NumberStyles.Float,CultureInfo.InvariantCulture,out var h)&&h>=1.4&&h<=2.15)t.h=(int)Math.Round(h*100);
            if(vals.TryGetValue(t.id,out var v)){t.value=v.v;t.valueDate=v.d;}
            list.Add(t);
        }
        return list;
    }
    static Tm FindTm(WikiPlayer w,string club,Dictionary<string,List<Tm>> byDob,List<Tm> pool)
    {
        string name=Title(w);
        if(!string.IsNullOrEmpty(w.birthDate)&&byDob.TryGetValue(w.birthDate,out var l)){var c=l.Select(t=>(t,s:NameMatch.Compat(name,t.name))).Where(x=>x.s>=2||x.s==1&&ClubNameMatch.Similarity(club,x.t.club)>=.8f).OrderByDescending(x=>x.s).FirstOrDefault();return c.t;}
        // Sans date de naissance : nom compatible (2+) parmi les joueurs du club Transfermarkt de meme nom (club et pays confirmes), sans ambiguite.
        var m=pool.Select(t=>(t,s:NameMatch.Compat(name,t.name))).Where(x=>x.s>=2).ToList();
        return m.Count==1?m[0].t:null;
    }
    static PlayerData FindExisting(WikiPlayer wp,Tm t,Dictionary<string,List<PlayerData>> byDob)
    {
        string dob=!string.IsNullOrEmpty(wp?.birthDate)?wp.birthDate:t?.birth;if(string.IsNullOrEmpty(dob)||!byDob.TryGetValue(dob,out var l))return null;
        string name=wp!=null?Title(wp):t.name;var c=l.Select(p=>(p,s:NameMatch.Compat(name,p.name))).Where(x=>x.s>=2).OrderByDescending(x=>x.s).FirstOrDefault();return c.p;
    }
    static PlayerData NewPlayer(WikiPlayer w,Tm t,string clubId,string asOf)
    {
        string name=w!=null?Title(w):t.name;string birth=!string.IsNullOrEmpty(w?.birthDate)?w.birthDate:t?.birth??"";
        if(!DateTime.TryParseExact(birth,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out _)){var tb=t?.birth??"";if(DateTime.TryParseExact(tb,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out _))birth=tb;else return null;}   // dates Wikidata a precision annee (« 2003-00-00 ») refusees   // consigne du proprietaire : pas de joueur sans date de naissance reelle sourcee (Wikidata P569 ou Transfermarkt)
        string main=w!=null&&(w.pos=="GK"||(w.posName??"").ToLowerInvariant().Contains("goalkeeper"))?"GK":null;
        string wp=w==null?null:OpenDataImporter.MapPosition(new[]{w.posName});
        string foot=t!=null&&t.foot=="left"?"Gauche":t!=null&&(t.foot=="right"||t.foot=="both")?"Droit":"Droit";
        if(main==null)main=!string.IsNullOrEmpty(PositionFamiliarity.FromTransfermarkt(t?.pos))?null:(wp??(w!=null?SquadSync.MapWikiPosition(w.pos):"CM"));
        PositionFamiliarity.Assign(main??"CM",Array.Empty<string>(),t?.pos,foot,main=="GK"?"GK":"",out var positions,out var levels);
        string mainPos=positions[0];
        int age=string.IsNullOrEmpty(birth)?24:OpenDataImporter.AgeAt(birth,OpenDataImporter.ReferenceDate);if(age<15||age>46)age=24;
        string nat=w!=null&&!string.IsNullOrWhiteSpace(w.natName)?w.natName:w!=null&&!string.IsNullOrWhiteSpace(w.nat)?Nationalities.Name(w.nat):"";
        if(string.IsNullOrEmpty(nat)&&t!=null)nat=(t.cit??"").Split(new[]{"  ",", "},StringSplitOptions.RemoveEmptyEntries).FirstOrDefault()?.Trim()??"";
        string idBase=t!=null?"tm-"+t.id:"wp-"+(!string.IsNullOrEmpty(w.qid)?w.qid:OpenDataImporter.Norm(name).Replace(' ','-')+"-"+clubId);
        var p=new PlayerData{id=idBase,name=name,team=clubId,position=EaFcMapping.Group(mainPos),positions=positions,positionLevels=levels,nationality=string.IsNullOrEmpty(nat)?"Non documenté":nat,preferredFoot=foot,photo="",
            source=w!=null?"https://en.wikipedia.org/wiki/"+Uri.EscapeDataString((w.wikiTitle??w.name).Replace(' ','_')):"https://www.transfermarkt.com/-/profil/spieler/"+t.id,
            assessment="Évaluation Touchline (modèle ouvert) : joueur absent d’EA SPORTS FC 27 ; "+(t!=null?"valeur et identité rapprochées de Transfermarkt (instantané 2025) ; ":"")+(w!=null?"effectif 2026/27 lu sur Wikipédia. ":"effectif de l’instantané Transfermarkt 2025, non vérifié pour 2026/27. ")+"Référence de jeu, pas attributs mesurés.",
            valueSource=t!=null&&t.value>0?"Transfermarkt (jeu de données salimt/football-datasets), instantané 2025":"Estimation Touchline : modèle ouvert (non issu de Transfermarkt)",rosterSource=w!=null?RosterLabel:"Transfermarkt (instantané 2025, non vérifié 26/27)",rosterAsOf=asOf,
            birthDate=birth,evidence=string.IsNullOrEmpty(birth)?null:new PlayerIdentityEvidence{birthDate=birth},age=age,number=int.TryParse(w?.number,out var nb)&&nb>0&&nb<100?nb:0,fitness=100,morale=75,injuryProneness=1f,
            tmId=t?.id??"",contractUntil=TmMerge.ContractUntil(t?.contract,2027),heightCm=w!=null&&w.heightCm>=140&&w.heightCm<=215?w.heightCm:t?.h??0,value=t?.value??0};
        var parts=name.Split(' ');p.surname=parts.Length>1?parts[parts.Length-1]:name;p.givenNames=parts.Length>1?string.Join(" ",parts.Take(parts.Length-1)):"";
        return p;
    }
    // Notes : comme OpenDataRatings.RateSquad, mais le signal « niveau » vient de la valeur Transfermarkt quand elle existe (sinon bruit a graine).
    static void RateSquad(List<PlayerData> squad,float leagueMean,float pct,Spec spec)
    {
        var raw=new float[squad.Count];
        for(int i=0;i<squad.Count;i++){var p=squad[i];float noise=(float)(OpenDataRatings.Noise(p.id,7)*.5+.5);float lv=p.value>0?(float)Math.Max(0,Math.Min(1,Math.Log(p.value/25000.0)/Math.Log(5e6/25000.0))):.3f;raw[i]=p.value>0?.65f*lv+.35f*noise:.4f*lv+.6f*noise;}
        float mean=raw.Average(),sd=(float)Math.Sqrt(raw.Select(r=>(r-mean)*(r-mean)).Average());if(sd<1e-4f)sd=1;
        for(int i=0;i<squad.Count;i++)
        {
            var p=squad[i];if(byEa(p)){continue;}
            long tmValue=p.value;float z=(raw[i]-mean)/sd;
            p.rating=Math.Max(30f,Math.Min(92f,(float)Math.Round(leagueMean+OpenDataRatings.AgeMixCompensationValue+(pct-.5f)*10f+4.5f*z+OpenDataRatings.AgeRatingOffset(p.age))));
            p.potential=PotentialModel.Compute(p.id,p.rating,p.age,spec.id,spec.tier,tmValue);
            p.value=tmValue>0?tmValue:Math.Max(10000L,OpenDataRatings.Value(p.rating,p.potential,p.age));
            p.attributes=OpenDataRatings.BuildAttributes(p,OpenDataRatings.Archetype(p));
        }
    }
    static bool byEa(PlayerData p)=>p.attributes!=null&&p.attributes.Length>0;   // joueur deplace : note EA conservee
    static void AssignNumbers(List<PlayerData> squad)
    {
        var used=new HashSet<int>();foreach(var p in squad.Where(p=>p.number>0))if(!used.Add(p.number))p.number=0;
        int n=2;foreach(var p in squad.Where(p=>p.number==0)){while(used.Contains(n))n++;p.number=n;used.Add(n);}
    }
}
