// Usage : dotnet run -c Release -- <EA players.csv> <Transfermarkt datalake/transfermarkt dir> <Assets/Touchline dir> [report.md]
// Remplace/complete les effectifs du jeu par les joueurs EA SPORTS FC 27 des clubs apparies, fusionne Transfermarkt,
// calcule potentiel et salaires. Les CSV bruts ne sont jamais copies dans le depot (voir docs/open-data.md).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Touchline.Core;

static partial class P
{
    const string SnapshotDate="2026-09-12";           // snapshot_date du jeu de donnees EA
    const int MinForwards=3,MinDefenders=6,MaxSquad=36,MinSquad=22,MinContractYear=2027,TrimAbove=36,TrimTarget=30;
    // Championnat EA -> championnat du jeu (bonus d'appariement et rapport ; l'appariement ne depend pas de cette table).
    static readonly Dictionary<string,string> LeagueMap=new Dictionary<string,string>
    {
        {"Premier League","eng.1"},{"EFL Championship","eng.2"},{"EFL League One","eng.3"},{"EFL League Two","eng.4"},{"LALIGA EA SPORTS","esp.1"},{"LALIGA HYPERMOTION","esp.2"},
        {"Bundesliga","ger.1"},{"Bundesliga 2","ger.2"},{"Serie A Enilive","ita.1"},{"Serie BKT","ita.2"},{"Ligue 1 McDonald's","fra.1"},{"Ligue 2 BKT","fra.2"},{"Liga Portugal","por.1"},
        {"Eredivisie","ned.1"},{"1A Pro League","bel.1"},{"Trendyol Süper Lig","tur.1"},{"Scottish Premiership","sco.1"},{"Ö. Bundesliga","aut.1"},{"Brack Super League","sui.1"},
        {"MLS","usa.1"},{"LPF","arg.1"},{"Liga BBVA MX","mex.1"},{"ROSHN Saudi League","ksa.1"},{"CSL","chn.1"},{"Isuzu UTE A League","aus.1"},{"Liga Colombia","col.1"},{"Liga do Brasil","bra.1"}
    };
    static string Iso(DateTime d)=>d.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture);
    static int Year(string d)=>d!=null&&d.Length>=4&&int.TryParse(d.Substring(0,4),out var y)?y:0;
    static string Born(PlayerData p)=>!string.IsNullOrEmpty(p.evidence?.birthDate)?p.evidence.birthDate:p.birthDate;
    static string LastTok(string n){var t=NameMatch.Tokens(n);return t.Length==0?"":t[t.Length-1];}

    static string Composition(IEnumerable<List<PlayerData>> clubs)
    {
        var l=clubs.Where(c=>c.Count>0).ToList();double n=l.Count;
        string Avg(string g)=>(l.Sum(c=>c.Count(p=>p.position==g))/n).ToString("F1",CultureInfo.InvariantCulture);
        return $"{n} clubs, GB {Avg("GB")} DEF {Avg("DEF")} MIL {Avg("MIL")} ATT {Avg("ATT")} ; < {MinForwards} ATT : {l.Count(c=>c.Count(p=>p.position=="ATT")<MinForwards)} ; < {MinDefenders} DEF : {l.Count(c=>c.Count(p=>p.position=="DEF")<MinDefenders)}";
    }
    static void Main(string[] a)
    {
        var opt=new JsonSerializerOptions{IncludeFields=true,DefaultIgnoreCondition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull};
        string data=Path.Combine(a[2],"Resources","Data"),dbPath=Path.Combine(data,"database.json");
        string reportPath=a.Length>3?a[3]:Path.Combine(AppContext.BaseDirectory,"report.md");
        var rep=new StringBuilder();void R(string s=""){rep.AppendLine(s);Console.WriteLine(s);}
        var text=File.ReadAllText(dbPath);var db=JsonSerializer.Deserialize<Database>(text,opt);
        var old=db.players.ToDictionary(p=>p.id,p=>(p.rating,p.potential,p.value,p.wage,p.name,p.team));
        var clubById=db.clubs.ToDictionary(c=>c.id);var leagueTier=db.leagues.ToDictionary(l=>l.id,l=>l.tier);
        int playersBefore=db.players.Length;
        var before=LeagueAvg(db);

        // 1. EA (hommes uniquement : le jeu est masculin)
        var ea=new List<EaFcRow>();
        foreach(var d in Csv.Rows(a[0]))
        {
            if(!(d.GetValueOrDefault("gender")??"").StartsWith("Men"))continue;
            var r=new EaFcRow{id=d["player_id"],common=d["common_name"],first=d["first_name"],last=d["last_name"],position=d["position"],alternates=d["alternate_positions"],club=d["club"],league=d["league"],
                nationality=d["nationality"],foot=d["preferred_foot"],birth=EaFcMapping.IsoDate(d["birthdate"]),playstyles=d["playstyles"]};
            int.TryParse(d["overall_rating"],out r.overall);int.TryParse(d["skill_moves"],out r.skillMoves);int.TryParse(d["weak_foot"],out r.weakFoot);
            foreach(var (key,col) in EaFcMapping.Direct)if(int.TryParse(d.GetValueOrDefault(col),out var v))r.stat[col]=v;
            if(r.overall>0&&!string.IsNullOrEmpty(r.club)&&!string.IsNullOrEmpty(r.position))ea.Add(r);
        }
        // Doublons du jeu de donnees EA (meme nom et meme naissance listes dans deux clubs, ex : pret) : on garde la meilleure note puis l'identifiant le plus bas.
        int eaDup=0;
        ea=ea.GroupBy(r=>OpenDataImporter.Norm(r.FullName)+"|"+r.birth).SelectMany(g=>{if(g.Key.EndsWith("|"))return g.AsEnumerable();var l=g.OrderByDescending(r=>r.overall).ThenBy(r=>long.Parse(r.id)).ToList();eaDup+=l.Count-1;return l.Take(1);}).ToList();
        R($"EA : {ea.Count} joueurs masculins ({eaDup} doublons nom+naissance retires), {ea.Select(r=>r.club+"|"+r.league).Distinct().Count()} clubs");

        // 2. Appariement des clubs : joueurs communs (nom + naissance) et similarite du nom
        var gamePlayersByLast=db.players.GroupBy(p=>LastTok(p.name)).ToDictionary(g=>g.Key,g=>g.ToList());
        var gameByBirth=db.players.Where(p=>!string.IsNullOrEmpty(Born(p))).GroupBy(Born).ToDictionary(g=>g.Key,g=>g.ToList());
        bool BirthOk(EaFcRow r,PlayerData p)
        {
            string b=Born(p);
            if(!string.IsNullOrEmpty(b))return b==r.birth;
            int ea1=OpenDataImporter.AgeAt(r.birth,OpenDataImporter.ReferenceDate);return Math.Abs(ea1-p.age)<=1;
        }
        int Compat(EaFcRow r,PlayerData p)=>Math.Max(NameMatch.Compat(r.FullName,p.name),Math.Max(NameMatch.Compat(r.first+" "+r.last,p.name),string.IsNullOrEmpty(r.last)?0:NameMatch.Compat(r.last,p.name)>=3?2:0));
        var eaClubs=ea.GroupBy(r=>r.club+"|"+r.league).ToDictionary(g=>g.Key,g=>g.ToList());
        var overlap=new Dictionary<(string,string),int>();
        foreach(var r in ea)
        {
            var cands=new HashSet<PlayerData>();
            foreach(var k in new[]{LastTok(r.FullName),LastTok(r.last??"")})if(k!=""&&gamePlayersByLast.TryGetValue(k,out var l))foreach(var p in l)cands.Add(p);
            foreach(var p in cands)if(Compat(r,p)>=1&&BirthOk(r,p)&&(Compat(r,p)>=2||(!string.IsNullOrEmpty(Born(p)))))
            {var key=(r.club+"|"+r.league,p.team);overlap[key]=overlap.GetValueOrDefault(key)+1;}
        }
        var gameSquadOld=db.players.GroupBy(p=>p.team).ToDictionary(g=>g.Key,g=>g.ToList());
        var pairs=new List<(string ea,string g,float total,float s,int ov)>();
        foreach(var ek in eaClubs.Keys)
        {
            string en=ek.Split('|')[0],el=ek.Split('|')[1];LeagueMap.TryGetValue(el,out var mapped);
            foreach(var c in db.clubs)
            {
                float s=ClubNameMatch.Similarity(en,c.name);int ov=overlap.GetValueOrDefault((ek,c.id));
                float f=ov/(float)Math.Max(1,Math.Min(eaClubs[ek].Count,gameSquadOld.TryGetValue(c.id,out var gs)?gs.Count:1));
                bool lg=mapped!=null&&mapped==c.league;
                bool ok=ov>=3||(s>=.8f&&(ov>=1||lg))||s>=.95f&&(mapped==null||lg);
                if(ok)pairs.Add((ek,c.id,.6f*f+.4f*s+(lg?.05f:0f),s,ov));
            }
        }
        var clubMap=new Dictionary<string,string>();var usedGame=new HashSet<string>();
        foreach(var pr in pairs.OrderByDescending(x=>x.total))
            if(!clubMap.ContainsKey(pr.ea)&&usedGame.Add(pr.g))clubMap[pr.ea]=pr.g;
        // 2b. Nouveaux championnats : clubs EA sans equivalent (et clubs "europe" apparies de ces championnats) rattaches a un championnat genere.
        var newClubs=new List<ClubData>();var movedClubs=new List<string>();var clubShort=new Dictionary<string,string>();var newLeagueIds=new HashSet<string>(NewLeagues.Specs.Select(s=>s.id));
        foreach(var spec in NewLeagues.Specs)
        {
            var members=new List<(string key,string id,bool reserve)>();
            foreach(var ek in eaClubs.Keys.Where(k=>k.Split('|')[1]==spec.eaLeague).OrderBy(k=>k,StringComparer.Ordinal))
            {
                if(clubMap.TryGetValue(ek,out var gid)){if(clubById[gid].league=="europe"){movedClubs.Add(gid);members.Add((ek,gid,false));}continue;}
                var club=NewLeagues.MakeClub(spec,ek.Split('|')[0]);clubMap[ek]=club.id;newClubs.Add(club);clubById[club.id]=club;clubShort[club.id]=NewLeagues.Short(club.name);members.Add((ek,club.id,club.reserve));
            }
            var revs=NewLeagues.Revenues(spec,members.Select(m=>(m.id,eaClubs[m.key].OrderByDescending(r=>r.overall).Take(14).Average(r=>(float)r.overall),m.reserve)).ToList());
            foreach(var m in members){var c=clubById[m.id];c.league=spec.id;c.playable=true;c.annualRevenue=revs[m.id];c.financeSource="Modèle de jeu · revenus estimés selon le niveau du championnat et la force de l'effectif EA";}
            leagueTier[spec.id]=spec.tier;
        }
        var homeMembers=AddHomeClubs(eaClubs,clubMap,clubById,newClubs,clubShort,leagueTier);
        db.clubs=db.clubs.Concat(newClubs).ToArray();
        var gameToEa=clubMap.ToDictionary(kv=>kv.Value,kv=>kv.Key);
        var unmatchedEa=eaClubs.Keys.Where(k=>!clubMap.ContainsKey(k)).ToList();
        var unmatchedGame=db.clubs.Where(c=>!gameToEa.ContainsKey(c.id)).ToList();
        R($"Clubs : {clubMap.Count} apparies / {eaClubs.Count} EA ; {unmatchedGame.Count} clubs du jeu sans EA");

        // 3. Transfermarkt
        string tmDir=a[1];var tmById=new Dictionary<string,TmProfile>();
        var profiles=new List<TmProfile>();
        foreach(var d in Csv.Rows(Path.Combine(tmDir,"player_profiles","player_profiles.csv")))
        {
            string club=d.GetValueOrDefault("current_club_name");if(club=="Retired"||club=="Unknown"||club=="---"||string.IsNullOrEmpty(d["date_of_birth"]))continue;
            string nm=System.Text.RegularExpressions.Regex.Replace(d["player_name"]??"",@"\s*\(\d+\)$","");
            var p=new TmProfile{id=d["player_id"],name=nm,birth=d["date_of_birth"],club=club,citizenship=d.GetValueOrDefault("citizenship")?.Replace("  ",","),contractExpires=d.GetValueOrDefault("contract_expires"),position=d.GetValueOrDefault("position")};
            if(float.TryParse(d.GetValueOrDefault("height"),NumberStyles.Float,CultureInfo.InvariantCulture,out var h)&&h>=150&&h<=215)p.heightCm=(int)h;
            profiles.Add(p);tmById[p.id]=p;
        }
        var tm=new TmIndex(profiles);R($"Transfermarkt : {profiles.Count} profils actifs");
        foreach(var d in Csv.Rows(Path.Combine(tmDir,"player_latest_market_value","player_latest_market_value.csv")))
            if(tmById.TryGetValue(d["player_id"],out var tp)&&double.TryParse(d["value"],NumberStyles.Float,CultureInfo.InvariantCulture,out var v)&&v>0&&string.CompareOrdinal(d["date_unix"],tp.valueDate??"")>=0){tp.value=(long)v;tp.valueDate=d["date_unix"];}
        var hist=new Dictionary<string,List<(string date,long value)>>();   // trajectoire de valeur (joueurs nes apres 1996 : potentiel, PotentialTrend)
        foreach(var d in Csv.Rows(Path.Combine(tmDir,"player_market_value","player_market_value.csv")))
            if(tmById.TryGetValue(d["player_id"],out var tp)&&string.CompareOrdinal(d["date_unix"],tp.valueDate??"")>0&&double.TryParse(d["value"],NumberStyles.Float,CultureInfo.InvariantCulture,out var v)&&v>0){tp.value=(long)v;tp.valueDate=d["date_unix"];}
        foreach(var d in Csv.Rows(Path.Combine(tmDir,"player_market_value","player_market_value.csv")))
            if(tmById.TryGetValue(d["player_id"],out var tq)&&Year(tq.birth)>=1996&&double.TryParse(d["value"],NumberStyles.Float,CultureInfo.InvariantCulture,out var hv)&&hv>0)
            {if(!hist.TryGetValue(tq.id,out var hl))hist[tq.id]=hl=new List<(string,long)>();hl.Add((d["date_unix"],(long)hv));}
        var injDays=new Dictionary<string,double>();
        string injFile=Path.Combine(tmDir,"player_injuries","player_injuries_updated_20260929.csv");if(!File.Exists(injFile))injFile=Path.Combine(tmDir,"player_injuries","player_injuries.csv");
        foreach(var d in Csv.Rows(injFile))
        {
            string s=d["season_name"];if(string.CompareOrdinal(s,"21/22")<0||string.CompareOrdinal(s,"25/26")>0||s.StartsWith("9")||s.StartsWith("0"))continue;
            if(double.TryParse(d["days_missed"],NumberStyles.Float,CultureInfo.InvariantCulture,out var dm))injDays[d["player_id"]]=injDays.GetValueOrDefault(d["player_id"])+dm;
        }
        foreach(var tp in profiles)tp.injuryDaysPerYear=(float)(injDays.GetValueOrDefault(tp.id)/5.0);
        foreach(var d in Csv.Rows(Path.Combine(tmDir,"player_national_performances","player_national_performances.csv")))
            if(tmById.TryGetValue(d["player_id"],out var tp)&&int.TryParse(d["matches"],out var m)&&m>tp.caps){tp.caps=m;int.TryParse(d["goals"],out tp.capGoals);}

        // 4. Joueurs : appariement EA <-> jeu, effectifs
        var used=new HashSet<string>();var newPlayers=new List<PlayerData>();var eaOf=new Dictionary<string,EaFcRow>();
        var keepIds=new HashSet<string>();
        var portPath=Path.Combine(data,"portraits.json");var portrait=new HashSet<string>();var remap=new Dictionary<string,string>();
        if(File.Exists(portPath))foreach(var n in JsonNode.Parse(File.ReadAllText(portPath))["entries"].AsArray())portrait.Add(n["player"].ToString());
        foreach(var fa in db.freeAgents??new FreeAgentReference[0]){if(!string.IsNullOrEmpty(fa.playerId))keepIds.Add(fa.playerId);}
        var provPath=Path.Combine(data,"data-provenance.json");var prov=JsonNode.Parse(File.ReadAllText(provPath));var pa=prov["players"].AsArray();
        var refSalary=new HashSet<string>(pa.Where(n=>n["salaryStatus"]?.ToString()!="simulation").Select(n=>n["id"].ToString()));
        keepIds.UnionWith(portrait);keepIds.UnionWith(refSalary);
        var byId=db.players.ToDictionary(p=>p.id);
        int matchedExisting=0,addedNew=0,dropped=0,keptFill=0,movedClub=0;
        var squads=new Dictionary<string,List<PlayerData>>();
        foreach(var kv in clubMap)
        {
            var rows=eaClubs[kv.Key].OrderByDescending(r=>r.overall).ThenBy(r=>r.id,StringComparer.Ordinal).ToList();
            if(rows.Count>MaxSquad){var top=rows.Take(MaxSquad).ToList();int gk=top.Count(r=>r.position=="GK");if(gk<3){var extra=rows.Skip(MaxSquad).Where(r=>r.position=="GK").Take(3-gk).ToList();top.RemoveRange(top.Count-extra.Count,extra.Count);top.AddRange(extra);}rows=top;}
            string team=kv.Value;var oldSquad=gameSquadOld.GetValueOrDefault(team)??new List<PlayerData>();var squad=new List<PlayerData>();
            foreach(var r in rows)
            {
                PlayerData hit=null;int best=0;
                if(byId.TryGetValue("ea-"+r.id,out var re)&&!used.Contains(re.id))hit=re;
                if(hit==null)foreach(var p in oldSquad){if(used.Contains(p.id))continue;int c=Compat(r,p);if(c>best&&BirthOk(r,p)){best=c;hit=p;}}
                if(hit==null&&gameByBirth.TryGetValue(r.birth,out var same))foreach(var p in same){if(used.Contains(p.id))continue;int c=Compat(r,p);if(c>=2&&c>best){best=c;hit=p;}}
                PlayerData np;
                if(hit!=null){np=hit;matchedExisting++;if(hit.team!=team){movedClub++;hit.rosterSource="EA SPORTS FC 27 (jeu de données communautaire)";hit.rosterAsOf=SnapshotDate;}}
                else
                {
                    np=new PlayerData{id="ea-"+r.id,name=r.FullName,surname=r.last,givenNames=r.first,age=OpenDataImporter.AgeAt(r.birth,OpenDataImporter.ReferenceDate),source="EA SPORTS FC 27 (jeu de données communautaire)",rosterSource="EA SPORTS FC 27 (jeu de données communautaire)",rosterAsOf=SnapshotDate,fitness=100,morale=75};addedNew++;
                    np.nationality=r.nationality;
                }
                used.Add(np.id);eaOf[np.id]=r;np.team=team;squad.Add(np);
            }
            squads[team]=squad;
        }
        // Phase 2 : complements (anciens joueurs non apparies) une fois tous les joueurs EA attribues, pour ne pas voler un transfert.
        foreach(var kv in clubMap)
        {
            string team=kv.Value;var squad=squads[team];var oldSquad=gameSquadOld.GetValueOrDefault(team)??new List<PlayerData>();
            foreach(var p in oldSquad.Where(p=>!used.Contains(p.id)).OrderByDescending(p=>p.rating).ToList())
            {
                var dup=squad.FirstOrDefault(q=>NameMatch.Compat(q.name,p.name)>=2&&Math.Abs(q.age-p.age)<=1&&(eaOf.ContainsKey(q.id)||!string.IsNullOrEmpty(Born(q))));
                if(dup!=null){if(portrait.Contains(p.id))remap[p.id]=dup.id;dropped++;continue;}
                if(keepIds.Contains(p.id)||squad.Count<MinSquad){used.Add(p.id);squad.Add(p);keptFill++;}else dropped++;
            }
            foreach(var grp in new[]{"GB","DEF","MIL","ATT"})if(!squad.Any(p=>p.position==grp)){var fillP=oldSquad.Where(p=>!used.Contains(p.id)&&p.position==grp).OrderByDescending(p=>p.rating).FirstOrDefault();if(fillP!=null){used.Add(fillP.id);squad.Add(fillP);keptFill++;dropped--;}}

        }
        // Joueurs des clubs sans EA : inchanges (sauf ceux deja deplaces vers un club apparie)
        var rest=db.players.Where(p=>!used.Contains(p.id)&&!gameToEa.ContainsKey(p.team)).ToList();
        // Effectifs trop gros (clubs sans EA : ESPN, ex. bresiliens et japonais) : reduits a TrimTarget en gardant les meilleurs, l'equilibre des postes et la jeunesse.
        int trimmed=0;var trimmedClubs=new List<string>();
        foreach(var g in rest.GroupBy(p=>p.team).Where(g=>g.Count()>TrimAbove).ToList())
        {
            var kept=SquadTrim.Select(g.ToList(),keepIds,TrimTarget);trimmed+=g.Count()-kept.Count;trimmedClubs.Add(clubById.TryGetValue(g.Key,out var tc)?tc.name:g.Key);
            var keptSet=new HashSet<string>(kept.Select(p=>p.id));rest.RemoveAll(p=>p.team==g.Key&&!keptSet.Contains(p.id));
        }
        R($"Effectifs reduits : {trimmedClubs.Count} clubs, {trimmed} joueurs retires ({string.Join(", ",trimmedClubs.Take(60))})");
        R($"Joueurs : apparies a un joueur existant {matchedExisting} (dont changement de club {movedClub}), nouveaux EA {addedNew}, anciens gardes en complement {keptFill}, supprimes {dropped}, clubs sans EA conserves {rest.Count}");

        // 5. Attributs, notes, TM, potentiel
        foreach(var squad in squads.Values)
        {
            var usedNum=new HashSet<int>(squad.Where(p=>eaOf.ContainsKey(p.id)&&p.number>0&&!p.id.StartsWith("ea-")).Select(p=>p.number));
            foreach(var p in squad)
            {
                if(!eaOf.TryGetValue(p.id,out var r))continue;
                p.rating=EaFcMapping.RatingFrom(r);p.attributes=EaFcMapping.Attributes(r);
                p.positions=EaFcMapping.Positions(r);p.position=EaFcMapping.Group(r.position);
                var foot=EaFcMapping.Foot(r.foot);if(foot!="")p.preferredFoot=foot;
                if(!string.IsNullOrEmpty(r.birth)){p.birthDate=r.birth;p.evidence=new PlayerIdentityEvidence{birthDate=r.birth};p.age=OpenDataImporter.AgeAt(r.birth,OpenDataImporter.ReferenceDate);}
                if(string.IsNullOrEmpty(p.nationality))p.nationality=r.nationality;
                if(p.number<=0||(p.id.StartsWith("ea-")&&!usedNum.Add(p.number))){int n=r.position=="GK"&&!usedNum.Contains(1)?1:2;while(usedNum.Contains(n))n++;p.number=n;usedNum.Add(n);}
                p.development=0;p.performanceModifier=0;p.unavailableDays=p.id.StartsWith("ea-")?0:p.unavailableDays;
                if(string.IsNullOrEmpty(p.assessment))p.assessment="Évaluation tierce EA SPORTS FC 27 (jeu de données communautaire), instantané du 12/09/2026. Référence de jeu, pas attributs mesurés.";
            }
            var seen=new HashSet<int>();foreach(var p in squad)if(!seen.Add(p.number)){int n=2;while(seen.Contains(n))n++;p.number=n;seen.Add(n);}
        }
        int tmMatched=0,tmValue=0;var tmOf=new Dictionary<string,TmProfile>();
        foreach(var p in squads.Values.SelectMany(s=>s).Concat(rest))
        {
            eaOf.TryGetValue(p.id,out var r);string cname=r!=null?r.club:(clubById.TryGetValue(p.team,out var cc)?cc.name:"");
            var t=tm.Find(r!=null?r.FullName:p.name,r!=null?r.birth:Born(p),cname,r!=null?r.nationality:p.nationality)??(r!=null?tm.Find(p.name,r.birth,cname,r.nationality):null);
            if(t==null)continue;
            tmMatched++;tmOf[p.id]=t;p.tmId=t.id;p.contractUntil=TmMerge.ContractUntil(t.contractExpires,MinContractYear);p.caps=t.caps;p.capGoals=t.capGoals;
            p.injuryProneness=TmMerge.InjuryProneness(t.injuryDaysPerYear);
            if(p.heightCm==0&&t.heightCm>0){p.heightCm=t.heightCm;p.physiqueSource="Transfermarkt (jeu de données salimt/football-datasets)";}
            if(t.value>0&&(r!=null||p.value==0)){p.value=t.value;p.valueSource="Transfermarkt (jeu de données salimt/football-datasets), "+t.valueDate;tmValue++;}
        }
        // Postes : Transfermarkt detaille (principal) sinon EA ; alternatifs EA et voisins avec familiarite (Core/PositionFamiliarity).
        int mainFromTm=0;
        foreach(var p in squads.Values.SelectMany(s=>s).Where(p=>eaOf.ContainsKey(p.id)))
        {
            var r=eaOf[p.id];tmOf.TryGetValue(p.id,out var t);string tmPos=t?.position;
            var alts=(r.alternates??"").Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries);
            PositionFamiliarity.Assign(r.position,alts,tmPos,p.preferredFoot,null,out var pos,out var lev);
            if(PositionFamiliarity.FromTransfermarkt(tmPos)!="")mainFromTm++;
            p.positions=pos;p.positionLevels=lev;p.position=EaFcMapping.Group(pos[0]);
        }
        R($"Postes : principal issu du poste Transfermarkt detaille pour {mainFromTm} joueurs EA, sinon EA");
        // Clubs EA presque sans attaquant (EA classe les ailiers en RM/LM/CAM) : promotion des meilleurs joueurs ayant ST/CF/LW/RW parmi leurs postes, jusqu'a MinForwards.
        var promoted=new List<string>();
        foreach(var kv in squads)
        {
            var sq=kv.Value;if(sq.Count(p=>p.position=="ATT")>=MinForwards)continue;
            foreach(var p in sq.Where(p=>p.position!="ATT"&&p.positions!=null&&p.positions.Any(x=>x=="ST"||x=="CF"||x=="LW"||x=="RW")).OrderByDescending(p=>p.rating).Take(MinForwards-sq.Count(p=>p.position=="ATT")).ToList())
            {
                string f=p.positions.First(x=>x=="ST"||x=="CF"||x=="LW"||x=="RW");PositionFamiliarity.Assign(p.positions[0],p.positions.Skip(1),null,p.preferredFoot,f,out var pp,out var pl);p.positions=pp;p.positionLevels=pl;p.position="ATT";promoted.Add(p.name+" ("+clubById[kv.Key].name+")");
            }
        }
        R($"Attaquants rattaches par poste secondaire EA : {promoted.Count} ({string.Join(", ",promoted.Take(30))})");
        // Meme garde-fou en defense : un club EA a moins de MinDefenders defenseurs rattache ses meilleurs joueurs ayant CB/LB/RB/LWB/RWB parmi leurs postes.
        var promotedDef=new List<string>();bool IsDefRole(string x)=>x=="CB"||x=="LB"||x=="RB"||x=="LWB"||x=="RWB";
        foreach(var kv in squads)
        {
            var sq=kv.Value;if(!sq.Any(p=>eaOf.ContainsKey(p.id))||sq.Count(p=>p.position=="DEF")>=MinDefenders)continue;
            foreach(var p in sq.Where(p=>p.position!="DEF"&&p.position!="GB"&&p.positions!=null&&p.positions.Any(IsDefRole)).OrderByDescending(p=>p.rating).Take(MinDefenders-sq.Count(p=>p.position=="DEF")).ToList())
            {
                string f=p.positions.First(IsDefRole);PositionFamiliarity.Assign(p.positions[0],p.positions.Skip(1),null,p.preferredFoot,f,out var pp,out var pl);p.positions=pp;p.positionLevels=pl;p.position="DEF";promotedDef.Add(p.name+" ("+clubById[kv.Key].name+")");
            }
        }
        R($"Defenseurs rattaches par poste secondaire EA : {promotedDef.Count} ({string.Join(", ",promotedDef.Take(30))})");
        var composition=Composition(squads.Values);
        R("Composition des clubs EA (moyenne de joueurs GB/DEF/MIL/ATT ; clubs avec moins de "+MinForwards+" attaquants ; moins de "+MinDefenders+" defenseurs) : "+composition);
        // Valeur des joueurs EA sans cotation TM : regression ln(valeur) ~ note, age (joueurs EA apparies a TM).
        var train=squads.Values.SelectMany(s=>s).Where(p=>eaOf.ContainsKey(p.id)&&tmOf.TryGetValue(p.id,out var t)&&t.value>0).ToList();
        var coef=Fit(train);
        R($"Regression valeur : ln(v) = {coef[0]:F3} + {coef[1]:F4}*note + {coef[2]:F3}*max(0,age-29) + {coef[3]:F3}*max(0,22-age) (n={train.Count})");
        foreach(var p in squads.Values.SelectMany(s=>s).Where(p=>eaOf.ContainsKey(p.id)))
        {
            long mv=tmOf.TryGetValue(p.id,out var t)?t.value:0;
            var lg=clubById[p.team].league;int tier=leagueTier.GetValueOrDefault(lg??"",2);
            p.potential=PotentialModel.Compute(p.id,p.rating,p.age,lg,tier,mv);
            if(mv==0)
            {
                double lv=coef[0]+coef[1]*p.rating+coef[2]*Math.Max(0,p.age-29)+coef[3]*Math.Max(0,22-p.age);
                double v=Math.Exp(lv);double step=v>=1e6?1e5:v>=1e5?1e4:5e3;p.value=Math.Max(25000,(long)(Math.Round(v/step)*step));p.valueSource="Estimation Touchline d'après la note et l'âge (régression sur les cotations Transfermarkt)";
            }
        }
        // 4. Bresil, Japon : notes tirees de la valeur Transfermarkt (clubs sans EA) ; 6. potentiel selon la trajectoire de valeur.
        var modelRated=RateFromValue(rest,train,tmOf,clubById,leagueTier,refSalary,R);
        var potBefore=ApplyPotentialTrend(squads.Values.SelectMany(sq=>sq).Concat(rest),tmOf,hist,R);
        // 6. Salaires : par club, echelle selon les revenus ; references salariales sourcees conservees
        foreach(var kv in squads)
        {
            var eaPlayers=kv.Value.Where(p=>eaOf.ContainsKey(p.id)).ToList();
            if(eaPlayers.Count==0)continue;
            var before2=kv.Value.ToDictionary(p=>p.id,p=>p.wage);
            WageModel.ScaleSquad(kv.Value,clubById[kv.Key].annualRevenue);
            foreach(var p in kv.Value)if(refSalary.Contains(p.id)||!eaOf.ContainsKey(p.id))p.wage=before2[p.id];
            foreach(var p in eaPlayers.Where(p=>!refSalary.Contains(p.id)))p.salarySource="Estimation Touchline : note, valeur Transfermarkt et revenus du club";
        }
        // Joueurs sans valeur ou salaire (ajouts Wikidata anterieurs) : valeur du modele ouvert, salaire par la courbe de note.
        foreach(var p in squads.Values.SelectMany(s=>s).Concat(rest))
        {
            if(p.value<=0){p.value=OpenDataRatings.Value(p.rating,p.potential,p.age);p.valueSource="Estimation Touchline d'après la note et l'âge";}
            if(p.wage<=0){p.wage=Math.Max(WageModel.MinWage,(long)Math.Round(WageModel.Raw(p.rating,p.value)/50)*50);p.salarySource="Estimation Touchline : note et valeur";}
        }
        db.players=squads.Values.SelectMany(s=>s).Concat(rest).OrderBy(p=>p.id,StringComparer.Ordinal).ToArray();
        // Doublons dans un club (meme nom, meme annee de naissance) : on garde le joueur EA, sinon la meilleure note ; le portrait suit le joueur conserve.
        int dupDropped=0;var dropIds=new HashSet<string>();
        foreach(var g in db.players.GroupBy(p=>p.team+"|"+OpenDataImporter.Norm(p.name)+"|"+Year(Born(p))).Where(g=>g.Count()>1))
        {
            var ordered=g.OrderByDescending(p=>eaOf.ContainsKey(p.id)).ThenByDescending(p=>p.rating).ThenBy(p=>p.id,StringComparer.Ordinal).ToList();
            foreach(var d in ordered.Skip(1)){dropIds.Add(d.id);dupDropped++;if(portrait.Contains(d.id)&&!portrait.Contains(ordered[0].id))remap[d.id]=ordered[0].id;}
        }
        if(dropIds.Count>0)db.players=db.players.Where(p=>!dropIds.Contains(p.id)).ToArray();
        R($"Doublons retires : {dupDropped}");
        ApplyStadiums(db,a.Length>5?Path.Combine(a[5],"wikidata-stadiums.json"):"",opt,R);
        var dbIssues=OpenDataImporter.Validate(db);
        // 7. Ecriture
        var root=JsonNode.Parse(text);
        root["players"]=JsonNode.Parse(JsonSerializer.Serialize(db.players,opt));
        var rootClubs=root["clubs"].AsArray();
        foreach(var id in movedClubs)
        {
            var n=rootClubs.First(x=>x["id"].ToString()==id);var c=clubById[id];
            n["league"]=c.league;n["initialLeague"]=c.league;n["playable"]=true;n["annualRevenue"]=c.annualRevenue;n["financeSource"]=c.financeSource;
        }
        foreach(var c in newClubs)
        {
            var n=JsonNode.Parse(JsonSerializer.Serialize(c,opt)).AsObject();n["short"]=clubShort[c.id];n["source"]="https://github.com/salimt/football-datasets";n["initialLeague"]=c.league;rootClubs.Add(n);
        }
        var rootLeagues=root["leagues"].AsArray();
        foreach(var spec in NewLeagues.Specs)
        {
            if(rootLeagues.Any(x=>x["id"].ToString()==spec.id))continue;
            var n=new JsonObject{["id"]=spec.id,["name"]=spec.name,["country"]=spec.country,["tier"]=spec.tier,["format"]=spec.format,
                ["calendarSource"]="Calendrier généré par le jeu (aller-retour ; aucun calendrier officiel importé)",
                ["rulesNote"]="Effectifs EA SPORTS FC 27 (instantané du 12/09/2026) et Transfermarkt ; la composition du championnat suit le jeu de données EA, pas la saison réelle."};
            if(spec.outsideEurope)n["outsideEurope"]=true;rootLeagues.Add(n);
        }
        foreach(var kv in NewLeagues.HomeLeagues)
        {
            if(!newClubs.Any(c=>c.league==kv.Key)||rootLeagues.Any(x=>x["id"].ToString()==kv.Key))continue;
            rootLeagues.Add(new JsonObject{["id"]=kv.Key,["name"]=kv.Value.name,["country"]=kv.Value.country,["tier"]=1,["scoutingOnly"]=true,["format"]="scouting-only",
                ["calendarSource"]="Aucun calendrier importé · vivier de recrutement uniquement",["rulesNote"]="Effectifs EA SPORTS FC 27 (instantané du 12/09/2026) ; ne constituent pas une compétition jouable."});
        }
        SyncStadiumFields(rootClubs,db.clubs.Where(c=>!newClubs.Contains(c)));
        var rootRules=root["pyramidRules"].AsArray();
        if(!rootRules.Any(x=>x["upper"].ToString()=="ger.2"))rootRules.Add(new JsonObject{["upper"]="ger.2",["lower"]="ger.3",["direct"]=2,["mode"]="duel",["provisionalRules"]=true,
            ["description"]="Deux montées directes de 3. Liga ; le 3e affronte le 16e de 2. Bundesliga en aller-retour. Les équipes réserves ne montent pas. Pas de division inférieure modélisée : les relégués de 3. Liga restent dans le jeu.",
            ["source"]="Règle modélisée d'après l'accession 3. Liga / 2. Bundesliga (provisoire)"});
        root["provenance"]="Touchline : identités ESPN et Wikidata (CC0), portraits Wikimedia Commons (licences libres) ; notes et attributs : EA SPORTS FC 27 (jeu de données communautaire) puis EFEM.club puis modèle ouvert Touchline ; valeurs, contrats, sélections et blessures : Transfermarkt (jeu de données salimt/football-datasets) ; potentiel et salaires : modèles Touchline (docs/open-data.md). Projet personnel.";
        var enc=new JsonSerializerOptions{Encoder=System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping};
        File.WriteAllText(dbPath,root.ToJsonString(enc));
        var keep=new HashSet<string>(db.players.Select(p=>p.id));
        for(int i=pa.Count-1;i>=0;i--)if(!keep.Contains(pa[i]["id"].ToString()))pa.RemoveAt(i);
        var have=pa.Select(n=>n["id"].ToString()).ToHashSet();
        foreach(var p in db.players.Where(p=>!have.Contains(p.id)))pa.Add(JsonNode.Parse(JsonSerializer.Serialize(new{id=p.id,baselineClub=p.team,identityUrl="",rosterUrl="",rosterAsOf="",ratingProvider="",ratingEdition="",ratingUrl="",ratingDate="",valueUrl="",valueDate="",referenceValue=0,salaryStatus="simulation",contractStatus="simulation"})));
        foreach(var n in pa)
        {
            string id=n["id"].ToString();if(!eaOf.ContainsKey(id))continue;
            n["ratingProvider"]="EA SPORTS";n["ratingEdition"]="FC 27";n["ratingUrl"]="https://github.com/salimt/football-datasets";n["ratingDate"]=SnapshotDate;
            var pl=db.Find(id);n["baselineClub"]=pl.team;
            if(tmOf.TryGetValue(id,out var t)){n["valueUrl"]="https://www.transfermarkt.com/-/profil/spieler/"+t.id;n["valueDate"]=t.valueDate??"";if(t.value>0)n["referenceValue"]=t.value;}
        }
        foreach(var n in pa)
        {
            string id=n["id"].ToString();if(!modelRated.Contains(id))continue;var t=tmOf[id];
            n["ratingProvider"]="Touchline";n["ratingEdition"]="Modèle valeur Transfermarkt v"+ValueRatingModel.ModelVersion;n["ratingUrl"]="https://www.transfermarkt.com/-/profil/spieler/"+t.id;n["ratingDate"]=t.valueDate??"";
            n["valueUrl"]="https://www.transfermarkt.com/-/profil/spieler/"+t.id;n["valueDate"]=t.valueDate??"";n["referenceValue"]=t.value;
        }
        var provClubs=prov["clubs"].AsArray();
        foreach(var c in newClubs)if(!provClubs.Any(x=>x["id"].ToString()==c.id))provClubs.Add(new JsonObject{["id"]=c.id,["rosterUrl"]="",["rosterAsOf"]=SnapshotDate,["financeSource"]=c.financeSource});
        foreach(var id in movedClubs){var n=provClubs.FirstOrDefault(x=>x["id"].ToString()==id);if(n!=null)n["financeSource"]=clubById[id].financeSource;}
        File.WriteAllText(provPath,prov.ToJsonString(enc));
        // Portraits : seuls les joueurs conserves gardent leur portrait
        string pdir=Path.Combine(a[2],"StreamingAssets","Portraits");int portDropped=0;
        if(File.Exists(portPath))
        {
            var pj=JsonNode.Parse(File.ReadAllText(portPath));var arr=pj["entries"].AsArray();
            var haveP=new HashSet<string>(arr.Select(n=>n["player"].ToString()));
            for(int i=arr.Count-1;i>=0;i--){string pid=arr[i]["player"].ToString();if(remap.TryGetValue(pid,out var np2)&&haveP.Add(np2)){arr[i]["player"]=np2;pid=np2;}}
            for(int i=arr.Count-1;i>=0;i--)if(!keep.Contains(arr[i]["player"].ToString())){var f=Path.Combine(pdir,arr[i]["file"].ToString());if(File.Exists(f))File.Delete(f);arr.RemoveAt(i);portDropped++;}
            File.WriteAllText(portPath,pj.ToJsonString(enc));R($"Portraits : {arr.Count} conserves, {portDropped} retires (joueur supprime)");
        }

        // 7b. Historique reel (transferts, saisons par club) : fichier reduit par .github/workflows/career-history.yml (branche data/open-data), joueurs du jeu uniquement.
        if(a.Length>4&&File.Exists(Path.Combine(a[4],"career-history.json.gz")))
        {
            var tmIds=db.players.Where(p=>!string.IsNullOrEmpty(p.tmId)).GroupBy(p=>p.tmId).ToDictionary(g=>g.Key,g=>g.First());
            JsonNode doc;using(var fs=File.OpenRead(Path.Combine(a[4],"career-history.json.gz")))using(var gz=new System.IO.Compression.GZipStream(fs,System.IO.Compression.CompressionMode.Decompress))doc=JsonNode.Parse(gz);
            var sb=new StringBuilder();int kept2=0,nT=0,nS=0;
            foreach(var kv in doc["players"].AsObject().OrderBy(k=>k.Key,StringComparer.Ordinal))
            {
                if(!tmIds.ContainsKey(kv.Key))continue;
                var ts=kv.Value["t"].AsArray().Select(x=>new RealTransfer{date=x[0].ToString(),from=x[1].ToString(),to=x[2].ToString(),fee=(long)x[3],type=x[4].ToString()}).ToList();
                var ss=kv.Value["s"].AsArray().Select(x=>new RealSeason{season=x[0].ToString(),club=x[1].ToString(),apps=(int)x[2],goals=(int)x[3],assists=(int)x[4],minutes=(int)x[5]}).ToList();
                if(ts.Count==0&&ss.Count==0)continue;
                sb.Append(RealCareerHistory.Encode(kv.Key,ts,ss));kept2++;nT+=ts.Count;nS+=ss.Count;
            }
            string outPath=Path.Combine(data,"career-history.bytes");
            using(var fo=File.Create(outPath))using(var gzo=new System.IO.Compression.GZipStream(fo,System.IO.Compression.CompressionLevel.SmallestSize))gzo.Write(Encoding.UTF8.GetBytes(sb.ToString()));
            R($"Historique reel : {kept2} joueurs, {nT} transferts, {nS} saisons-clubs ; {new FileInfo(outPath).Length/1024} Ko (gzip)");
            string meta=outPath+".meta";if(!File.Exists(meta))File.WriteAllText(meta,"fileFormatVersion: 2\nguid: "+Guid.NewGuid().ToString("N")+"\nTextScriptImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n");
        }
        // 8. Rapport
        R($"Joueurs {playersBefore} -> {db.players.Length}, clubs {db.clubs.Length} ; controles : {dbIssues.Count} problemes");foreach(var i in dbIssues.Take(15))R("  "+i);
        int eaCount=db.players.Count(p=>eaOf.ContainsKey(p.id));
        R($"TM : {tmMatched} joueurs apparies ; EA apparies a TM {eaOf.Keys.Count(id=>tmOf.ContainsKey(id))}/{eaCount} ({100.0*eaOf.Keys.Count(id=>tmOf.ContainsKey(id))/Math.Max(1,eaCount):F1} %) ; valeurs TM appliquees {tmValue}");
        R("Sources de note : EA "+eaCount+", conservees (EFEM ou modele ouvert) "+(db.players.Length-eaCount));
        R("## Moyennes de note par championnat (avant -> apres)");var after=LeagueAvg(db);
        foreach(var l in after.OrderByDescending(k=>k.Value))R($"  {l.Key} : {before.GetValueOrDefault(l.Key):F1} -> {l.Value:F1}");
        R("## Clubs EA -> jeu");
        foreach(var kv in clubMap.OrderBy(k=>k.Key))R($"  {kv.Key} -> {clubById[kv.Value].name} [{clubById[kv.Value].league}] recouvrement={overlap.GetValueOrDefault((kv.Key,kv.Value))} similarite={ClubNameMatch.Similarity(kv.Key.Split('|')[0],clubById[kv.Value].name):F2}");
        R("## Clubs EA sans club du jeu (joueurs)");
        foreach(var k in unmatchedEa.OrderBy(k=>k.Split('|')[1]).ThenBy(k=>k))R($"  {k} ({eaClubs[k].Count})");
        R("## Clubs du jeu sans EA (effectif conserve)");
        foreach(var c in unmatchedGame.OrderBy(c=>c.league))R($"  {c.name} [{c.league}] {gameSquadOld.GetValueOrDefault(c.id)?.Count??0} joueurs");
        R("## Potentiel (joueurs EA) par age : moyenne note / potentiel / ecart");
        foreach(var g in db.players.Where(p=>eaOf.ContainsKey(p.id)).GroupBy(p=>p.age<=18?18:p.age>=34?34:p.age).OrderBy(g=>g.Key))R($"  {g.Key}{(g.Key==18?"-":g.Key==34?"+":"")} : n={g.Count()} note {g.Average(p=>p.rating):F1} pot {g.Average(p=>p.potential):F1} ecart {g.Average(p=>p.potential-p.rating):F1}");
        R("## Salaires : masse salariale / revenus (clubs EA), mediane et extremes");
        var ratios=squads.Where(k=>clubById[k.Key].annualRevenue>0).Select(k=>k.Value.Sum(p=>(double)p.wage)*52/clubById[k.Key].annualRevenue).OrderBy(x=>x).ToList();
        R($"  min {ratios.First():F2} med {ratios[ratios.Count/2]:F2} max {ratios.Last():F2}");
        R("## Echantillon de joueurs connus (ancienne note -> nouvelle, potentiel)");
        foreach(var nm in new[]{"Mbappe","Haaland","Courtois","Harry Kane","Messi","Cristiano Ronaldo","Vinicius","Bellingham","Salah","De Bruyne","Lamine Yamal","Rodri","Pedri","Saka","Musiala","Wirtz","Dembele","Donnarumma","Neymar","Modric"})
        {
            var p=db.players.Where(x=>NameMatch.Compat(nm,x.name)>=2||OpenDataImporter.Norm(x.name).Contains(OpenDataImporter.Norm(nm))).OrderByDescending(x=>x.rating).FirstOrDefault();
            if(p==null){R($"  {nm} : introuvable");continue;}
            var o=old.GetValueOrDefault(p.id);string oldTxt=old.ContainsKey(p.id)?$"{o.rating:F0}/{o.potential:F0} val {o.value/1e6:F1}M sal {o.wage}":"nouveau";
            R($"  {p.name} ({p.age} ans, {(clubById.TryGetValue(p.team,out var cl)?cl.name:p.team)}) : {oldTxt} -> {p.rating:F0}/{p.potential:F0} val {p.value/1e6:F1}M sal {p.wage}/sem");
        }
        R("## Jeunes connus : potentiel avant / apres la trajectoire de valeur (note, age, valeur, croissance annualisee de ln(valeur), croissance attendue a cet age, variation)");
        foreach(var nm in new[]{"Lamine Yamal","Endrick","Mainoo","Zaire-Emery","Musiala","Wirtz","Gavi","Doue","Guler","Mastantuono"})
        {
            var p=db.players.Where(x=>NameMatch.Compat(nm,x.name)>=2||OpenDataImporter.Norm(x.name).Contains(OpenDataImporter.Norm(nm))).OrderByDescending(x=>x.rating).FirstOrDefault();
            if(p==null){R($"  {nm} : introuvable");continue;}
            if(!potBefore.TryGetValue(p.id,out var pb)||!tmOf.TryGetValue(p.id,out var tt)||!hist.TryGetValue(tt.id,out var pts)){R($"  {p.name} ({p.age} ans) : note {p.rating:F0}, potentiel {p.potential:F0}, pas de trajectoire de valeur (non apparie a Transfermarkt ou historique trop court)");continue;}
            double g=PotentialTrend.Growth(pts);int ao=PotentialTrend.AgeAt(tt.birth,pts.Max(x=>x.date));
            R($"  {p.name} ({p.age} ans) : note {p.rating:F0}, valeur {p.value/1e6:F1} M, croissance {g:+0.00;-0.00} (attendue {lastExpected(ao):0.00}) : potentiel {pb:F0} -> {p.potential:F0}");
        }
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(reportPath)));
        File.WriteAllText(reportPath,rep.ToString());
    }
    static Dictionary<string,double> LeagueAvg(Database db)=>db.players.Join(db.clubs,p=>p.team,c=>c.id,(p,c)=>new{c.league,p.rating}).GroupBy(x=>x.league??"").ToDictionary(g=>g.Key,g=>g.Average(x=>(double)x.rating));
    // Moindres carres : ln(valeur) ~ 1 + note + max(0,age-29) + max(0,22-age).
    static double[] Fit(List<PlayerData> ps)
    {
        const int n=4;var A=new double[n,n+1];
        foreach(var p in ps)
        {
            var x=new double[]{1,p.rating,Math.Max(0,p.age-29),Math.Max(0,22-p.age)};double y=Math.Log(Math.Max(1000,p.value));
            for(int i=0;i<n;i++){for(int j=0;j<n;j++)A[i,j]+=x[i]*x[j];A[i,n]+=x[i]*y;}
        }
        for(int i=0;i<n;i++)
        {
            int piv=i;for(int r=i+1;r<n;r++)if(Math.Abs(A[r,i])>Math.Abs(A[piv,i]))piv=r;
            for(int c=0;c<=n;c++){var t=A[i,c];A[i,c]=A[piv,c];A[piv,c]=t;}
            for(int r=0;r<n;r++)if(r!=i){double f=A[r,i]/A[i,i];for(int c=i;c<=n;c++)A[r,c]-=f*A[i,c];}
        }
        return Enumerable.Range(0,n).Select(i=>A[i,n]/A[i,i]).ToArray();
    }
}
