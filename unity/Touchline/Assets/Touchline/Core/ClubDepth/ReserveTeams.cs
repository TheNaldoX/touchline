using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Equipes reserve et U19 du club gere : effectifs affectes, championnats simules en bloc (resultats rapides, pas le moteur de match),
    // statistiques individuelles estimees, et minutes de jeu qui alimentent la progression.
    public partial class Career
    {
        public const float ReserveStrengthShare=.80f,YouthStrengthShare=.72f;     // force d'une reserve / U19 adverse par rapport a la premiere equipe du club (notes 0-100)
        public const float StrengthJitter=3f;                                     // dispersion fixe par club et par saison (points de note)
        public const int ReserveDayOffset=2,U19DayOffset=1,DepthSeasonSpanDays=280;  // jours apres le 1er aout (premiere journee) et etalement des journees
        public const int MinFirstTeamPlayers=16,MinFirstTeamKeepers=2,U19MaxAge=21,U19OverageAge=19,U19MaxOverage=3;
        public const float YouthMinutesProgress=.0003f;    // progression d'academie (0-1 par point de note) par minute jouee ; une seance d'entrainement vaut ~.01
        public const float ReserveMinutesGrowth=.00004f;   // croissance (points de note par an) par minute pour un professionnel en reserve
        public const float MatchFitnessCost=5f;            // condition perdue pour 90 minutes
        const int StatYearsKept=2,SeasonSummariesKept=6,SubstitutionsPerMatch=3;

        public ClubDepthState Depth()
        {
            world.clubDepth??=new ClubDepthState();world.clubDepth.Normalize();return world.clubDepth;
        }
        // Tirage deterministe 0..1 a partir d'une cle : jamais le generateur de la carriere.
        public static float DepthUnit(string key)=>(MixedIdentity("depth/"+key)&0xFFFFFF)/16777216f;

        // ---- circuit et calendrier (purs, testables) ----
        public static List<List<string[]>> DepthRounds(IList<string> clubs)
        {
            var ring=clubs.ToList();if(ring.Count%2!=0)ring.Add(null);int n=ring.Count;var first=new List<List<string[]>>();
            for(int r=0;r<n-1;r++){
                var pairs=new List<string[]>();
                for(int i=0;i<n/2;i++){var a=ring[i];var b=ring[n-1-i];if(a!=null&&b!=null)pairs.Add((r+i)%2==0?new[]{a,b}:new[]{b,a});}
                first.Add(pairs);var last=ring[n-1];ring.RemoveAt(n-1);ring.Insert(1,last);
            }
            var all=new List<List<string[]>>(first);
            foreach(var round in first)all.Add(round.Select(p=>new[]{p[1],p[0]}).ToList());
            return all;
        }
        public int DepthRoundDay(string league,int round,int total)
        {
            int start=DayOf(new DateTime(world.year,8,1));
            return start+(int)Math.Round(round*(double)DepthSeasonSpanDays/Math.Max(1,total-1))+(league==DepthTeams.U19?U19DayOffset:ReserveDayOffset);
        }

        // ---- affectation des joueurs ----
        public string DepthTeamOf(Database db,string id)
        {
            var p=db.Find(id);if(p==null)return null;
            bool academy=club!=null&&p.team=="academy-"+club,pro=p.team==club;
            if(!academy&&!pro)return null;
            var d=world?.clubDepth;var set=d?.assignments?.FirstOrDefault(a=>a.player==id);
            if(set!=null&&DepthTeams.All.Contains(set.team)&&!(set.team==DepthTeams.First&&academy))return set.team;
            return academy?(p.age<U19OverageAge?DepthTeams.U19:DepthTeams.Reserve):DepthTeams.First;
        }
        public List<PlayerData> DepthSquad(Database db,string team)
        {
            var list=new List<PlayerData>();if(club==null)return list;
            foreach(var p in db.players)if((p.team==club||p.team=="academy-"+club)&&DepthTeamOf(db,p.id)==team)list.Add(p);
            return list.OrderByDescending(p=>p.rating+p.development).ThenBy(p=>p.id,StringComparer.Ordinal).ToList();
        }
        public string DepthMoveIssue(Database db,string id,string team)
        {
            var p=db.Find(id);if(p==null||!DepthTeams.All.Contains(team))return "Équipe ou joueur inconnu.";
            bool academy=p.team=="academy-"+club;if(!academy&&p.team!=club)return "Ce joueur n’appartient pas à votre club (prêt ou départ).";
            string current=DepthTeamOf(db,id);if(current==team)return "Ce joueur est déjà dans cette équipe.";
            if(team==DepthTeams.First&&academy)return "Seul un jeune intégré au groupe professionnel peut rejoindre l’équipe première : utilisez Formation > Proposer l’intégration.";
            if(team==DepthTeams.U19){
                if(p.age>U19MaxAge)return "Limite d’âge de la U19 : "+U19MaxAge+" ans.";
                if(p.age>=U19OverageAge&&DepthSquad(db,DepthTeams.U19).Count(x=>x.age>=U19OverageAge&&x.id!=id)>=U19MaxOverage)return "La U19 compte déjà "+U19MaxOverage+" joueurs de plus de "+(U19OverageAge-1)+" ans.";
            }
            if(current==DepthTeams.First){
                var rest=DepthSquad(db,DepthTeams.First).Where(x=>x.id!=id).ToList();
                if(rest.Count<MinFirstTeamPlayers)return "L’équipe première doit garder au moins "+MinFirstTeamPlayers+" joueurs.";
                if(p.Goalkeeper&&rest.Count(x=>x.Goalkeeper)<MinFirstTeamKeepers)return "L’équipe première doit garder "+MinFirstTeamKeepers+" gardiens.";
            }
            return null;
        }
        public void MoveToDepthTeam(Database db,string id,string team)
        {
            OffPitch();string issue=DepthMoveIssue(db,id,team);if(issue!=null)throw new InvalidOperationException(issue);
            var d=Depth();d.assignments.RemoveAll(a=>a.player==id);
            var p=db.Find(id);bool academy=p.team=="academy-"+club;
            // Affectation par defaut : pas d'entree a conserver (anciens et nouveaux jeunes se comportent pareil).
            string byDefault=academy?(p.age<U19OverageAge?DepthTeams.U19:DepthTeams.Reserve):DepthTeams.First;
            if(team!=byDefault)d.assignments.Add(new DepthAssignment{player=id,team=team});
        }

        // ---- force et effectifs de match ----
        static float DepthRating(PlayerData p)=>(p.rating+p.development)*(.9f+Mathx.Clamp(p.fitness,50,100)/1000f);
        const float MissingPlayerRating=35f;
        static float EstimatedStrength(IEnumerable<float> ratings)
        {
            var top=ratings.OrderByDescending(x=>x).Take(11).ToList();while(top.Count<11)top.Add(MissingPlayerRating);return top.Average();
        }
        bool DepthAvailable(PlayerData p,int day)
        {
            if(p.unavailableDays>0||p.fitness<45)return false;
            // Un joueur du onze de la premiere equipe ne joue pas la veille ou le lendemain d'un match officiel.
            if(lineup!=null&&lineup.Contains(p.id)&&world.fixtures.Any(f=>(f.home==club||f.away==club)&&Math.Abs(f.day-day)<=1&&f.league!="friendly"))return false;
            return true;
        }
        List<PlayerData> DepthEleven(List<PlayerData> pool,out List<PlayerData> bench)
        {
            var keepers=pool.Where(p=>p.Goalkeeper).OrderByDescending(DepthRating).ThenBy(p=>p.id,StringComparer.Ordinal).ToList();
            var field=pool.Where(p=>!p.Goalkeeper).OrderByDescending(DepthRating).ThenBy(p=>p.id,StringComparer.Ordinal).ToList();
            var xi=new List<PlayerData>();if(keepers.Count>0){xi.Add(keepers[0]);keepers.RemoveAt(0);}
            int need=11-xi.Count;xi.AddRange(field.Take(need));field=field.Skip(need).ToList();
            bench=keepers.Take(1).Concat(field).Take(7).ToList();return xi;
        }

        // ---- journees ----
        void DepthSeasonStart(Database db,ClubDepthState d)
        {
            if(d.year>=0&&d.results.Any()){
                foreach(var team in new[]{DepthTeams.Reserve,DepthTeams.U19}){
                    var table=DepthTable(team);var own=table.FirstOrDefault(t=>t.club==club);
                    if(own!=null&&own.played>0){
                        d.seasons.Add(new DepthSeasonSummary{year=d.year,team=team,rank=table.IndexOf(own)+1,teams=table.Count,points=own.points,gf=own.gf,ga=own.ga});
                        Mail("Responsable de la formation","Bilan "+DepthTeams.Label(team)+" "+d.year+"–"+(d.year+1),DepthTeams.Label(team)+" : "+(table.IndexOf(own)+1)+"e sur "+table.Count+" avec "+own.points+" points ("+own.gf+"–"+own.ga+"). Résultats et statistiques de ces équipes sont estimés par simulation rapide.",null,"academy");
                    }
                }
                while(d.seasons.Count>SeasonSummariesKept*2)d.seasons.RemoveAt(0);
            }
            d.stats.RemoveAll(s=>s.year<world.year-StatYearsKept+1);
            d.results.Clear();d.nextReserveRound=0;d.nextU19Round=0;d.year=world.year;
            var div=world.divisions.FirstOrDefault(x=>x.clubs.Contains(club));
            d.leagueId=div?.id;d.leagueClubs=div==null?new List<string>():div.clubs.ToList();
            d.assignments.RemoveAll(a=>DepthTeamOf(db,a.player)!=a.team);
        }
        void ClubDepthDay(Database db)
        {
            if(world==null||life==null||string.IsNullOrEmpty(club))return;
            var d=Depth();
            if(d.year!=world.year)DepthSeasonStart(db,d);
            if(d.leagueClubs.Count>=4)foreach(var team in new[]{DepthTeams.Reserve,DepthTeams.U19})DepthPlayDue(db,d,team);
            ContractWatchDay(db,d);YouthAcademyDay(db);
            SyncSecondCareerStaff(db);
            ChallengeDay(db);SocialDay(db);AchievementsDay(db);
        }
        public void DepthPlayDueForTests(Database db){var d=Depth();foreach(var team in new[]{DepthTeams.Reserve,DepthTeams.U19})DepthPlayDue(db,d,team);}
        void DepthPlayDue(Database db,ClubDepthState d,string team)
        {
            var rounds=DepthRounds(d.leagueClubs);int next=team==DepthTeams.U19?d.nextU19Round:d.nextReserveRound;
            if(next>=rounds.Count||DepthRoundDay(team,next,rounds.Count)>life.day)return;
            Dictionary<string,float> strengths=null;
            while(next<rounds.Count&&DepthRoundDay(team,next,rounds.Count)<=life.day){
                strengths??=DepthOpponentStrengths(db,d,team);int day=DepthRoundDay(team,next,rounds.Count);
                foreach(var pair in rounds[next]){
                    var r=new DepthResult{league=team,round=next,home=pair[0],away=pair[1]};
                    bool own=pair[0]==club||pair[1]==club;float hs,aws;
                    List<PlayerData> xi=null,bench=null;MatchState engine=null;
                    if(own&&world.managerStatus=="employed"){
                        var pool=DepthSquad(db,team).Where(p=>DepthAvailable(p,day)).ToList();xi=DepthEleven(pool,out bench);var own11=EstimatedStrength(xi.Select(DepthRating));
                        if(team==DepthTeams.U19&&YouthEngine){engine=PlayYouthEngineMatch(db,pair[0]==club?pair[1]:pair[0],pool,d.year+":"+next,out var exi,out var ebench);if(engine!=null){xi=exi;bench=ebench;}}
                        hs=pair[0]==club?own11:strengths[pair[0]];aws=pair[1]==club?own11:strengths[pair[1]];
                    }else{hs=strengths[pair[0]];aws=strengths[pair[1]];}
                    float diff=(hs-aws)/22f;string key=team+":"+d.year+":"+next+":"+pair[0]+":"+pair[1];
                    if(engine!=null){bool ownHome=pair[0]==club;r.hg=engine.score[ownHome?0:1];r.ag=engine.score[ownHome?1:0];}
                    else{r.hg=DepthPoisson(Mathx.Clamp(1.45f+diff,.25f,3.4f),key+":h");r.ag=DepthPoisson(Mathx.Clamp(1.1f-diff,.25f,3.1f),key+":a");}
                    d.results.Add(r);
                    if(xi!=null)DepthRecordOwnMatch(db,d,team,r,xi,bench,pair[0]==club,key,engine);
                }
                next++;
            }
            if(team==DepthTeams.U19)d.nextU19Round=next;else d.nextReserveRound=next;
        }
        // Matchs U19 du club géré joués avec le vrai moteur (11 contre les plus jeunes de l'adversaire) ; repli sur le calcul en bloc si l'effectif ne le permet pas.
        public static bool YouthEngine;   // activé par l'application (Runtime) : les tests et simulations rapides gardent le calcul en bloc
        public const int YouthOpponentPoolSize=18,YouthPeriodSeconds=2700;
        List<PlayerData> YouthOpponentPool(Database db,string opponent)
        {
            var all=db.players.Where(p=>p.team==opponent&&p.unavailableDays<=0).ToList();
            var keepers=all.Where(p=>p.Goalkeeper).OrderBy(p=>p.age).ThenBy(p=>p.id,StringComparer.Ordinal).Take(2).ToList();
            var field=all.Where(p=>!p.Goalkeeper).OrderBy(p=>p.age).ThenBy(p=>p.id,StringComparer.Ordinal).Take(YouthOpponentPoolSize-keepers.Count).ToList();
            return keepers.Count>=1&&field.Count>=11?keepers.Concat(field).ToList():null;
        }
        MatchState PlayYouthEngineMatch(Database db,string opponent,List<PlayerData> pool,string key,out List<PlayerData> xi,out List<PlayerData> bench)
        {
            xi=null;bench=null;
            try{
                var theirs=YouthOpponentPool(db,opponent);if(theirs==null||pool.Count<12||!pool.Any(p=>p.Goalkeeper))return null;
                var ids=SelectFrom(pool,tactic);if(ids==null||ids.Length!=11||ids.Distinct().Count()!=11)return null;
                var byId=pool.ToDictionary(p=>p.id);if(ids.Any(i=>!byId.ContainsKey(i)))return null;
                uint seed=(uint)(DepthUnit("youth-seed:"+key+":"+opponent)*1000000)+1;
                var sim=MatchSimulation.CreateNational(db,tactic,club,ids,opponent,theirs,pool.Select(p=>p.id).ToList(),seed,YouthPeriodSeconds);
                sim.PlayToEnd();
                xi=ids.Select(i=>byId[i]).ToList();var set=new HashSet<string>(ids);bench=pool.Where(p=>!set.Contains(p.id)).Take(7).ToList();
                return sim.State;
            }catch(Exception){xi=null;bench=null;return null;}
        }
        static int DepthPoisson(float mean,string key)
        {
            float limit=(float)Math.Exp(-mean),p=1;int n=0;
            do{n++;p*=DepthUnit(key+":"+n);}while(p>limit&&n<12);return n-1;
        }
        Dictionary<string,float> DepthOpponentStrengths(Database db,ClubDepthState d,string team)
        {
            var wanted=new HashSet<string>(d.leagueClubs);var ratings=new Dictionary<string,List<float>>();
            foreach(var p in db.players)if(p.team!=null&&wanted.Contains(p.team)){if(!ratings.TryGetValue(p.team,out var list)){list=new List<float>();ratings[p.team]=list;}if(p.unavailableDays<=0)list.Add(p.rating+p.development);}
            float share=team==DepthTeams.U19?YouthStrengthShare:ReserveStrengthShare;var result=new Dictionary<string,float>();
            foreach(var id in d.leagueClubs){
                ratings.TryGetValue(id,out var list);float first=EstimatedStrength(list??new List<float>());
                result[id]=first*share+(DepthUnit("strength:"+team+":"+d.year+":"+id)*2-1)*StrengthJitter;
            }
            return result;
        }

        // ---- statistiques estimees et progression ----
        static float PositionScoringWeight(PlayerData p)
        {
            switch(PlayerStats.Group(p.position)){case "FW":return 6;case "MF":return 2.2f;case "DF":return .6f;default:return 0;}
        }
        static float PositionAssistWeight(PlayerData p)
        {
            switch(PlayerStats.Group(p.position)){case "FW":return 3;case "MF":return 4;case "DF":return 1.2f;default:return .05f;}
        }
        static PlayerData PickWeighted(List<PlayerData> people,Func<PlayerData,float> weight,string key,PlayerData exclude=null)
        {
            var pool=people.Where(p=>p!=exclude).ToList();float total=pool.Sum(p=>weight(p)*(p.rating+p.development)/50f);if(pool.Count==0)return null;
            if(total<=0)return pool[(int)(DepthUnit(key)*pool.Count)%pool.Count];
            float at=DepthUnit(key)*total;foreach(var p in pool){at-=weight(p)*(p.rating+p.development)/50f;if(at<=0)return p;}return pool[pool.Count-1];
        }
        void DepthRecordOwnMatch(Database db,ClubDepthState d,string team,DepthResult r,List<PlayerData> xi,List<PlayerData> bench,bool home,string key,MatchState engine=null)
        {
            int gf=home?r.hg:r.ag,ga=home?r.ag:r.hg;var minutes=new Dictionary<string,int>();foreach(var p in xi)minutes[p.id]=90;
            var used=new List<PlayerData>(xi);var starters=new HashSet<string>(xi.Select(p=>p.id));
            int subs=engine!=null?0:Math.Min(SubstitutionsPerMatch,bench.Count);var leaving=new HashSet<string>();
            for(int i=0;i<subs;i++){
                int minute=55+(int)(DepthUnit(key+":sm"+i)*25);var outgoing=xi.Where(p=>!p.Goalkeeper&&!leaving.Contains(p.id)).OrderBy(p=>DepthUnit(key+":so"+i+p.id)).FirstOrDefault();
                var incoming=bench.Where(p=>!used.Contains(p)&&!p.Goalkeeper).OrderByDescending(DepthRating).FirstOrDefault();if(outgoing==null||incoming==null)break;
                leaving.Add(outgoing.id);minutes[outgoing.id]=minute;minutes[incoming.id]=90-minute;used.Add(incoming);
            }
            var goals=new Dictionary<string,int>();var assists=new Dictionary<string,int>();
            if(engine!=null){
                var ids=new HashSet<string>(used.Select(x=>x.id));
                foreach(var e in engine.events)if(e.kind=="goal"&&e.side==0&&e.player!=null&&ids.Contains(e.player)){
                    goals[e.player]=(goals.TryGetValue(e.player,out var gn)?gn:0)+1;
                    if(e.assist!=null&&e.assist!=e.player&&ids.Contains(e.assist))assists[e.assist]=(assists.TryGetValue(e.assist,out var an)?an:0)+1;
                }
            }
            for(int g=0;g<(engine!=null?0:gf);g++){
                var scorer=PickWeighted(used,PositionScoringWeight,key+":g"+g);if(scorer==null)break;goals[scorer.id]=(goals.TryGetValue(scorer.id,out var n)?n:0)+1;
                if(DepthUnit(key+":ac"+g)<.7f){var helper=PickWeighted(used,PositionAssistWeight,key+":a"+g,scorer);if(helper!=null)assists[helper.id]=(assists.TryGetValue(helper.id,out var m)?m:0)+1;}
            }
            float resultBonus=gf>ga?.3f:gf<ga?-.3f:0;
            foreach(var p in used){
                int played=minutes[p.id];var stat=d.stats.FirstOrDefault(s=>s.player==p.id&&s.year==d.year&&s.team==team);
                if(stat==null){stat=new DepthStat{player=p.id,team=team,year=d.year};d.stats.Add(stat);}
                int g=goals.TryGetValue(p.id,out var gg)?gg:0,a=assists.TryGetValue(p.id,out var aa)?aa:0;
                stat.apps++;if(starters.Contains(p.id))stat.starts++;stat.minutes+=played;stat.goals+=g;stat.assists+=a;
                stat.ratingSum+=Mathx.Clamp(6f+.9f*g+.5f*a+resultBonus+(DepthUnit(key+":rt"+p.id)-.5f)*.8f+(PlayerStats.Group(p.position)=="GK"&&ga==0?.4f:0),4.5f,9.5f);
                DepthApplyMinutes(db,p,played);
            }
            d.stats.RemoveAll(s=>s.year<world.year-StatYearsKept+1);
        }
        // Les minutes jouees nourrissent la progression : academie (YouthPath.progress) ou croissance d'un professionnel (PlayerLife.growth).
        void DepthApplyMinutes(Database db,PlayerData p,int minutes)
        {
            if(minutes<=0)return;bool academy=p.team=="academy-"+club;float load=minutes/90f;
            if(academy){
                var path=world.youth.FirstOrDefault(y=>y.player==p.id&&y.group=="academy");
                if(path!=null&&p.rating<p.potential)path.progress=Math.Min(1,path.progress+minutes*YouthMinutesProgress);
                p.fitness=Mathx.Clamp(p.fitness-MatchFitnessCost*load,20,100);p.morale=Math.Min(100,p.morale+.4f*load);SavePlayer(p);
            }else{
                var person=life.players.FirstOrDefault(x=>x.id==p.id);if(person==null)return;
                if(p.age<=23&&p.rating<p.potential)person.growth+=minutes*ReserveMinutesGrowth;
                person.fitness=Mathx.Clamp(person.fitness-MatchFitnessCost*load,20,100);person.morale=Math.Min(100,person.morale+.4f*load);
            }
        }

        // ---- lectures pour l'interface ----
        public List<Standing> DepthTable(string league)
        {
            var d=Depth();var rows=d.leagueClubs.Distinct().ToDictionary(id=>id,id=>new Standing{club=id});
            foreach(var f in d.results.Where(x=>x.league==league)){
                if(!rows.TryGetValue(f.home,out var h)||!rows.TryGetValue(f.away,out var a))continue;
                h.played++;a.played++;h.gf+=f.hg;h.ga+=f.ag;a.gf+=f.ag;a.ga+=f.hg;
                if(f.hg>f.ag){h.won++;a.lost++;h.points+=3;}else if(f.hg<f.ag){a.won++;h.lost++;a.points+=3;}else{h.draw++;a.draw++;h.points++;a.points++;}
            }
            return rows.Values.OrderByDescending(t=>t.points).ThenByDescending(t=>t.gf-t.ga).ThenByDescending(t=>t.gf).ThenBy(t=>t.club,StringComparer.Ordinal).ToList();
        }
        public class DepthMatchInfo { public int round,day,hg,ag;public string home,away;public bool played; }
        public List<DepthMatchInfo> DepthOwnMatches(string league)
        {
            var d=Depth();var list=new List<DepthMatchInfo>();if(d.leagueClubs.Count<4)return list;var rounds=DepthRounds(d.leagueClubs);
            for(int r=0;r<rounds.Count;r++){
                var pair=rounds[r].FirstOrDefault(x=>x[0]==club||x[1]==club);if(pair==null)continue;
                var res=d.results.FirstOrDefault(x=>x.league==league&&x.round==r&&x.home==pair[0]);
                list.Add(new DepthMatchInfo{round=r,day=DepthRoundDay(league,r,rounds.Count),home=pair[0],away=pair[1],played=res!=null,hg=res?.hg??0,ag=res?.ag??0});
            }
            return list;
        }
        public List<DepthStat> DepthStatsOf(string team,int year)=>Depth().stats.Where(s=>s.team==team&&s.year==year).OrderByDescending(s=>s.goals).ThenByDescending(s=>s.assists).ThenByDescending(s=>s.minutes).ThenBy(s=>s.player,StringComparer.Ordinal).ToList();
        public int DepthMinutes(string id)=>Depth().stats.Where(s=>s.player==id&&s.year==world.year).Sum(s=>s.minutes);
    }
}
