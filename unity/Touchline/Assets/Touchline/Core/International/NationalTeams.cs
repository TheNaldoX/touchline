using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Selections nationales, partie monde : classement Elo, calendrier des fenetres internationales, qualifications, tournois d'ete et absences des joueurs.
    // Tout est deterministe (tirages cles par MixedIdentity) : le generateur de la carriere n'est jamais consomme, donc le reste du jeu est inchange.
    public partial class Career
    {
        public const int MinNationPlayers=11;              // joueurs eligibles pour qu'une nation existe
        public const int NationStrengthPlayers=18;         // meilleurs joueurs pris pour la force d'une nation
        public const float EloBase=1500f,EloMeanRating=68f,EloPerRating=28f,EloFloor=900f,EloCeiling=2100f;   // graine : 1500 + 28 x (moyenne des 18 meilleurs - 68)
        public const float EloSquadBlend=.25f;             // part de la graine "effectif" reprise chaque saison (limite la dérive du haut du classement)
        public const float NationalHomeElo=100f,NationalEloGoalScale=450f,NationalGoalBase=1.3f,FriendlyEloNoise=120f;   // points Elo de l'avantage du terrain ; buts attendus a force egale
        public const float EloKFriendly=20f,EloKQualifier=40f,EloKTournament=50f,EloKWorldCup=60f;   // facteur K (World Football Elo) : amical 20, qualification 40, phase finale continentale 50, Coupe du monde 60
        public const int MatchdayOffsetA=1,MatchdayOffsetB=4;   // deux journees par fenetre, a J+1 et J+4 de son debut
        public const int QualifierRounds=6;                // journees de qualification (trois fenetres de deux journees)
        public const int TournamentSetupDays=14;           // le tableau est tire deux semaines avant le premier match
        public const int GroupGapDays=4,KnockoutGapDays=4; // jours entre deux journees de groupe / deux tours
        public const int TournamentStartMonth=6,TournamentStartDay=8,TournamentFinalMonth=7,TournamentFinalDay=3;
        public const float TournamentFatigueBase=6f,TournamentFatiguePerMatch=1.8f,TournamentReturnInjuryChance=.035f;   // points de condition perdus ; risque de blessure au retour
        public const int TournamentRestBase=8,TournamentRestPerMatch=2;   // jours de repos apres le tournoi (+ par match joue)
        public const int NationalNewsKept=80;

        NationalState Nat=>world.national??=new NationalState();
        [NonSerialized] Dictionary<string,List<PlayerData>> natPool;[NonSerialized] int natPoolDay=int.MinValue;

        public static string[] TournamentKinds(int year)=>year%4==2?new[]{"WC"}:year%2==0?new[]{"EURO","COPA"}:new[]{"AFCON"};
        public static int TournamentSize(string kind)=>kind=="WC"?32:kind=="COPA"?16:24;
        static readonly string[] Confederations={"UEFA","CAF","AFC","CONMEBOL","CONCACAF","OFC"};
        // Places de qualification d'une confederation (Coupe du monde : 32 places, Euro et CAN : 24).
        public static int QualifierQuota(string kind,string confed)
        {
            if(kind=="WC")return confed=="UEFA"?12:confed=="CAF"||confed=="AFC"||confed=="CONMEBOL"?5:confed=="CONCACAF"?4:confed=="OFC"?1:0;
            return kind=="EURO"&&confed=="UEFA"||kind=="AFCON"&&confed=="CAF"?24:0;
        }
        static int NextPow2(int v){int p=1;while(p<v)p*=2;return p;}
        static int Log2(int v){int l=0;while(v>1){v/=2;l++;}return l;}
        static float NatRoll(string key)=>(float)(MixedIdentity(key)/4294967296.0);
        static int NatPoisson(float mean,string key){float limit=(float)Math.Exp(-mean),p=1;int k=0;do{k++;p*=NatRoll(key+"/"+k);}while(p>limit&&k<12);return k-1;}

        // ---- joueurs eligibles et force des nations ----
        public Dictionary<string,List<PlayerData>> NationPools(Database db)
        {
            if(natPool!=null&&natPoolDay==life.day)return natPool;
            natPool=db.players.Where(p=>p.age>=MinCallUpAge&&p.team!=null&&p.team!="retired"&&!p.team.StartsWith("academy-")).Select(p=>new{p,n=NationOf(p.nationality)}).Where(x=>x.n.Length>0)
                .GroupBy(x=>x.n,StringComparer.Ordinal).ToDictionary(g=>g.Key,g=>g.Select(x=>x.p).OrderByDescending(p=>p.rating+p.development).ThenBy(p=>p.id,StringComparer.Ordinal).ToList(),StringComparer.Ordinal);
            natPoolDay=life.day;return natPool;
        }
        public List<PlayerData> NationPool(Database db,string nation)=>NationPools(db).TryGetValue(nation??"",out var l)?l:new List<PlayerData>();
        public float NationAverage(Database db,string nation)
        {
            var top=NationPool(db,nation).Take(NationStrengthPlayers).ToList();
            return (top.Sum(p=>p.rating+p.development)+(NationStrengthPlayers-top.Count)*40f)/NationStrengthPlayers;
        }
        public static float SeedElo(float average)=>Mathx.Clamp(EloBase+(average-EloMeanRating)*EloPerRating,EloFloor,EloCeiling);
        public NationRating RatingOf(string nation)=>Nat.ratings.FirstOrDefault(r=>r.nation==nation);
        public float Elo(string nation)=>RatingOf(nation)?.elo??EloFloor;
        public List<NationRating> NationalRanking()=>Nat.ratings.OrderByDescending(r=>r.elo).ThenBy(r=>r.nation,StringComparer.Ordinal).ToList();
        public int NationalRank(string nation)=>NationalRanking().FindIndex(r=>r.nation==nation)+1;
        public List<string> ConfedNations(string confed)=>NationalRanking().Where(r=>NationConfederation(r.nation)==confed).Select(r=>r.nation).ToList();
        public IEnumerable<NationalNews> NationalNewsFeed()=>Nat.news.OrderByDescending(x=>x.day);
        void AddNationalNews(string text){var n=Nat;n.news.Add(new NationalNews{day=life.day,text=text});if(n.news.Count>NationalNewsKept)n.news.RemoveRange(0,n.news.Count-NationalNewsKept);}

        // Cree les nations qui existent (au moins 11 joueurs) a la graine "effectif" ; ensuite ramene chaque saison 10 % vers la graine.
        void NationalRatings(Database db)
        {
            var n=Nat;var index=n.ratings.ToDictionary(r=>r.nation,StringComparer.Ordinal);
            foreach(var kv in NationPools(db).OrderBy(k=>k.Key,StringComparer.Ordinal)){
                if(kv.Value.Count<MinNationPlayers)continue;float seed=SeedElo(NationAverage(db,kv.Key));
                if(index.TryGetValue(kv.Key,out var r))r.elo+=(seed-r.elo)*EloSquadBlend;else n.ratings.Add(new NationRating{nation=kv.Key,elo=seed});
            }
        }

        // ---- calendrier ----
        public IEnumerable<int> WindowStartsOf(int season)
        {
            yield return DayOf(new DateTime(season,9,4));yield return DayOf(new DateTime(season,10,9));
            yield return DayOf(new DateTime(season,11,13));yield return DayOf(new DateTime(season+1,3,20));
        }
        public IEnumerable<int> NationalMatchdays(int season){foreach(var s in WindowStartsOf(season)){yield return s+MatchdayOffsetA;yield return s+MatchdayOffsetB;}}
        NationalFixture AddNational(string comp,string group,string home,string away,int day,int round,bool knockout,bool neutral,string tie=null)
        {
            var n=Nat;var f=new NationalFixture{id="n"+world.year+"-"+(++n.serial),comp=comp,group=group,home=home,away=away,day=day,round=round,knockout=knockout,neutral=neutral,tie=tie};n.fixtures.Add(f);return f;
        }
        static List<List<Tuple<string,string>>> RoundRobin(List<string> teams)
        {
            var ring=teams.ToList();if(ring.Count%2!=0)ring.Add(null);int size=ring.Count;var rounds=new List<List<Tuple<string,string>>>();
            for(int r=0;r<size-1;r++){
                var pairs=new List<Tuple<string,string>>();
                for(int i=0;i<size/2;i++){var a=ring[i];var b=ring[size-1-i];if(a==null||b==null)continue;pairs.Add((r+i)%2==0?Tuple.Create(a,b):Tuple.Create(b,a));}
                rounds.Add(pairs);var last=ring[size-1];ring.RemoveAt(size-1);ring.Insert(1,last);
            }
            return rounds;
        }
        // Groupes de 3 a 5 : double aller-retour a 3 ou 4 (6 journees), simple a 5 (5 journees).
        void AddGroupFixtures(NationalCompetition c,NationalGroup g,IList<int> days,bool neutral,bool single=false)
        {
            var rounds=RoundRobin(g.nations);int legs=single||g.nations.Count>=5?1:2,r=0;
            for(int leg=0;leg<legs;leg++)foreach(var pairs in rounds){
                foreach(var p in pairs)AddNational(c.id,g.name,leg==0?p.Item1:p.Item2,leg==0?p.Item2:p.Item1,days[Math.Min(r,days.Count-1)],r+1,false,neutral);
                r++;
            }
        }
        static List<NationalGroup> DealGroups(List<string> ordered,int count)   // serpentin : les mieux classes sont repartis entre les groupes
        {
            var groups=Enumerable.Range(0,count).Select(i=>new NationalGroup{name=((char)('A'+i)).ToString()}).ToList();
            for(int i=0;i<ordered.Count;i++){int row=i/count,col=i%count;groups[row%2==0?col:count-1-col].nations.Add(ordered[i]);}
            return groups;
        }

        public void NationalDayForTests(Database db)=>NationalDay(db);
        void NationalDay(Database db)
        {
            if(world==null||life==null)return;var n=Nat;
            if(!n.initialized){NationalRatings(db);n.initialized=true;}
            if(n.seasonBuilt<world.year)BuildNationalSeason(db);
            PlanTournaments(db);
            foreach(int day in NationalMatchdays(world.year).Where(d=>d<=life.day&&d>n.lastFriendlyDay).ToArray()){AiFriendlyRound(db,day);n.lastFriendlyDay=day;}
            for(int guard=0;guard<2000;guard++){
                var f=n.fixtures.Where(x=>!x.played&&(x.day<life.day||x.day==life.day&&!IsManagedFixture(x))).OrderBy(x=>x.day).ThenBy(x=>x.id,StringComparer.Ordinal).FirstOrDefault();
                if(f==null)break;SimulateNational(db,f);NationalProgress(db);
            }
            TournamentAbsenceDay(db);NationalManagementDay(db);
        }
        void BuildNationalSeason(Database db)
        {
            var n=Nat;n.seasonBuilt=world.year;if(n.initialized)NationalRatings(db);
            BuildQualifiers(db);
            n.fixtures.RemoveAll(f=>f.played&&f.day<life.day-450);n.comps.RemoveAll(c=>c.finished&&c.year<world.year);
            if(n.managed!=""){UpdateNationalObjective(db);FillManagedFriendlies(db);}
        }
        void BuildQualifiers(Database db)
        {
            var n=Nat;int year=world.year+1;var days=NationalMatchdays(world.year).Take(QualifierRounds).ToList();
            foreach(var kind in TournamentKinds(year))foreach(var confed in Confederations){
                int quota=QualifierQuota(kind,confed);string id="Q"+kind+year+"-"+confed;if(quota<=0||n.comps.Any(c=>c.id==id))continue;
                var hosts=TournamentHosts(kind,year);var nations=ConfedNations(confed).Where(x=>!hosts.Contains(x)).ToList();int open=Math.Max(0,quota-hosts.Count(x=>NationConfederation(x)==confed));   // les pays hôtes sont qualifiés d'office et prennent une place de leur confédération
                var c=new NationalCompetition{id=id,kind=kind,confed=confed,year=year,qualifying=true,slots=Math.Min(open,nations.Count),field=nations};n.comps.Add(c);
                if(nations.Count<=open||open<=0){c.qualified=open<=0?new List<string>():nations.ToList();c.finished=true;continue;}
                c.groups=DealGroups(nations,(nations.Count+4)/5);foreach(var g in c.groups)AddGroupFixtures(c,g,days,false);
            }
        }
        // Matchs amicaux de l'IA : nations de force voisine, resultat tire de l'Elo, rien n'est conserve sauf le classement.
        void AiFriendlyRound(Database db,int day)
        {
            var n=Nat;var busy=new HashSet<string>(n.fixtures.Where(f=>f.day==day).SelectMany(f=>new[]{f.home,f.away}));if(n.managed!="")busy.Add(n.managed);
            var free=n.ratings.Where(r=>!busy.Contains(r.nation)).OrderBy(r=>r.elo+(NatRoll("fr/"+day+"/"+r.nation)-.5f)*FriendlyEloNoise).ThenBy(r=>r.nation,StringComparer.Ordinal).ToList();
            for(int i=0;i+1<free.Count;i+=2){
                bool swap=NatRoll("frh/"+day+"/"+free[i].nation)<.5f;
                SimulateNational(db,new NationalFixture{id="fr"+day+"-"+i,comp="FR",day=day,home=free[swap?i:i+1].nation,away=free[swap?i+1:i].nation});
            }
        }

        // ---- resultats ----
        bool IsManagedFixture(NationalFixture f)=>Nat.managed!=""&&(f.home==Nat.managed||f.away==Nat.managed);
        void SimulateNational(Database db,NationalFixture f)
        {
            float dr=Elo(f.home)-Elo(f.away)+(f.neutral?0:NationalHomeElo);
            float lh=Mathx.Clamp(NationalGoalBase*(float)Math.Exp(dr/NationalEloGoalScale),.2f,4.2f),la=Mathx.Clamp(NationalGoalBase*(float)Math.Exp(-dr/NationalEloGoalScale),.2f,4.2f);
            CommitNational(f,NatPoisson(lh,"g/"+f.id+"/h"),NatPoisson(la,"g/"+f.id+"/a"),false);
        }
        static float EloK(NationalFixture f)=>f.comp=="FR"?EloKFriendly:f.comp.StartsWith("Q")?EloKQualifier:f.comp.StartsWith("WC")?EloKWorldCup:EloKTournament;
        void CommitNational(NationalFixture f,int hg,int ag,bool engine)
        {
            if(f.played)throw new InvalidOperationException("Résultat déjà enregistré.");
            f.hg=hg;f.ag=ag;f.played=true;f.viaEngine=engine;float dr=Elo(f.home)-Elo(f.away)+(f.neutral?0:NationalHomeElo);
            string tieWinner=hg>ag?f.home:ag>hg?f.away:null;
            if(f.knockout){
                if(f.leg==1)tieWinner=null;   // aller : la qualification se joue au retour
                else{
                    int ah=hg,aa=ag;var first=f.leg==2?Nat.fixtures.FirstOrDefault(x=>x.comp==f.comp&&x.tie==f.tie&&x.leg==1&&x.played):null;if(first!=null){ah+=first.ag;aa+=first.hg;}
                    tieWinner=ah>aa?f.home:aa>ah?f.away:null;
                    if(tieWinner==null){
                        tieWinner=NatRoll("pen/"+f.id)<.5f+dr/3000f?f.home:f.away;int win=4+(int)(NatRoll("penw/"+f.id)*2);int lose=Math.Max(0,win-1-(int)(NatRoll("penl/"+f.id)*2));
                        f.penHome=tieWinner==f.home?win:lose;f.penAway=tieWinner==f.home?lose:win;
                    }
                }
            }
            f.winner=tieWinner;
            float we=1f/(1f+(float)Math.Pow(10,-dr/400f)),w=hg>ag?1f:hg<ag?0f:f.penHome+f.penAway>0?(f.penHome>f.penAway?.75f:.25f):.5f;
            if(IsManagedFixture(f)&&f.comp!=null){float own=f.home==Nat.managed?w-we:we-w;Nat.federationTrust=Mathx.Clamp(Nat.federationTrust+own*FederationTrustPerResult,0,100);}
            var h=RatingOf(f.home);var a=RatingOf(f.away);if(h==null||a==null)return;
            int gd=Math.Abs(hg-ag);float multiplier=gd<=1?1f:gd==2?1.5f:gd==3?1.75f:1.75f+(gd-3)/8f,delta=EloK(f)*multiplier*(w-we);h.elo+=delta;a.elo-=delta;h.played++;a.played++;
        }

        // ---- progression des competitions ----
        public List<Standing> NationalTable(string comp,string group)
        {
            var n=Nat;var g=n.comps.FirstOrDefault(c=>c.id==comp)?.groups.FirstOrDefault(x=>x.name==group);if(g==null)return new List<Standing>();
            var rows=g.nations.ToDictionary(x=>x,x=>new Standing{club=x},StringComparer.Ordinal);
            foreach(var f in n.fixtures.Where(f=>f.comp==comp&&f.group==group&&f.played&&!f.knockout)){UpdateStanding(rows[f.home],f.hg,f.ag);UpdateStanding(rows[f.away],f.ag,f.hg);}
            return rows.Values.OrderByDescending(t=>t.points).ThenByDescending(t=>t.gf-t.ga).ThenByDescending(t=>t.gf).ThenByDescending(t=>Elo(t.club)).ThenBy(t=>t.club,StringComparer.Ordinal).ToList();
        }
        void NationalProgress(Database db)
        {
            var n=Nat;
            for(int guard=0;guard<60;guard++){
                var c=n.comps.FirstOrDefault(x=>!x.finished&&n.fixtures.Any(f=>f.comp==x.id)&&n.fixtures.All(f=>f.comp!=x.id||f.played));if(c==null)break;
                if(c.qualifying)FinishQualifier(db,c);else if(c.stage==0)StartKnockout(db,c);else AdvanceKnockout(db,c);
            }
        }
        public const int PlayoffPathSize=4,MaxPlayoffPaths=2,PlayoffMinSlots=4;   // barrages : voies de 4 nations (demi-finales puis finale) pour les dernières places
        public static int PlayoffSpots(int slots,int nations)=>slots>=PlayoffMinSlots?Math.Max(0,Math.Min(MaxPlayoffPaths,(nations-slots)/PlayoffPathSize)):0;
        static bool TwoLegPlayoffFinal(string confed)=>confed=="CAF"||confed=="AFC";   // finale aller-retour ; ailleurs match sec
        List<string> RankedGroupTeams(NationalCompetition c)
        {
            var rows=new List<Tuple<Standing,int>>();foreach(var g in c.groups){var t=NationalTable(c.id,g.name);for(int i=0;i<t.Count;i++)rows.Add(Tuple.Create(t[i],i));}
            return rows.OrderBy(x=>x.Item2).ThenByDescending(x=>x.Item1.points/(float)Math.Max(1,x.Item1.played)).ThenByDescending(x=>(x.Item1.gf-x.Item1.ga)/(float)Math.Max(1,x.Item1.played)).ThenByDescending(x=>x.Item1.gf).ThenBy(x=>x.Item1.club,StringComparer.Ordinal).Select(x=>x.Item1.club).ToList();
        }
        string TieWinner(string comp,string tie)=>Nat.fixtures.Where(f=>f.comp==comp&&f.tie==tie&&f.played).OrderBy(f=>f.leg).Select(f=>f.winner).LastOrDefault();
        void AddPlayoffTie(NationalCompetition c,string tie,string a,string b,int round,int day,bool twoLegs)
        {
            if(!twoLegs){AddNational(c.id,null,a,b,day,round,true,false,tie);return;}
            AddNational(c.id,null,a,b,day,round,true,false,tie).leg=1;AddNational(c.id,null,b,a,day+1,round,true,false,tie).leg=2;
        }
        void FinishQualifier(Database db,NationalCompetition c)
        {
            var md=NationalMatchdays(c.year-1).ToList();int semiDay=md[QualifierRounds],finalDay=md[QualifierRounds+1];
            if(c.stage==0){
                var ranked=RankedGroupTeams(c);int ps=PlayoffSpots(c.slots,ranked.Count);
                if(ps>0){
                    c.playoffs=ps;c.qualified=ranked.Take(c.slots-ps).ToList();c.stage=1;var rest=ranked.Skip(c.slots-ps).Take(PlayoffPathSize*ps).ToList();
                    for(int b=0;b<ps;b++){var p=rest.Skip(b*PlayoffPathSize).Take(PlayoffPathSize).ToList();AddPlayoffTie(c,"p"+b+"s0",p[0],p[3],1,semiDay,false);AddPlayoffTie(c,"p"+b+"s1",p[1],p[2],1,semiDay,false);}
                    AddNationalNews("Barrages "+TournamentLabel(c.kind)+" "+c.year+" ("+c.confed+") : "+rest.Count+" nations pour "+ps+" place"+(ps>1?"s":"")+".");return;
                }
                c.qualified=ranked.Take(c.slots).ToList();
            }
            else if(c.stage==1){
                c.stage=2;for(int b=0;b<c.playoffs;b++)AddPlayoffTie(c,"p"+b+"f",TieWinner(c.id,"p"+b+"s0"),TieWinner(c.id,"p"+b+"s1"),2,finalDay,TwoLegPlayoffFinal(c.confed));return;
            }
            else for(int b=0;b<c.playoffs;b++)c.qualified.Add(TieWinner(c.id,"p"+b+"f"));
            c.finished=true;
            AddNationalNews("Qualifications "+TournamentLabel(c.kind)+" "+c.year+" ("+c.confed+") terminées : "+c.qualified.Count+" nations qualifiées.");
            if(Nat.managed!=""&&c.field.Contains(Nat.managed))ReviewQualification(db,c);
        }
        // Pays hôtes d'une édition : table des hôtes annoncés, sinon tirage déterministe parmi les 12 meilleures nations de la confédération.
        public List<string> TournamentHosts(string kind,int year)
        {
            var n=Nat;string id=kind+year;var plan=n.hostPlans.FirstOrDefault(p=>p.comp==id);if(plan!=null)return plan.hosts;
            var list=(KnownHostTable.TryGetValue(id,out var known)?known:new string[0]).Where(x=>RatingOf(x)!=null).ToList();
            if(list.Count==0){
                var pool=NationalRanking().Select(r=>r.nation).Where(x=>kind=="WC"?NationConfederation(x)!="":NationConfederation(x)==(kind=="EURO"?"UEFA":kind=="AFCON"?"CAF":"CONMEBOL")).Take(12).ToList();
                for(int i=0;i<(kind=="EURO"?2:1)&&pool.Count>0;i++){var pick=pool[(int)(NatRoll("host/"+id+"/"+i)*pool.Count)];list.Add(pick);pool.Remove(pick);}
            }
            n.hostPlans.Add(new NationalHostPlan{comp=id,hosts=list});if(n.hostPlans.Count>12)n.hostPlans.RemoveAt(0);return list;
        }
        // Le pays hôte reçoit : son match n'est plus en terrain neutre (avantage du terrain dans l'Elo et au moteur).
        void ApplyHost(NationalCompetition c,NationalFixture f)
        {
            bool homeHost=c.hosts.Contains(f.home),awayHost=c.hosts.Contains(f.away);if(!homeHost&&!awayHost)return;
            if(!homeHost){var t=f.home;f.home=f.away;f.away=t;}f.neutral=false;
        }
        int FinalDay(NationalCompetition c)=>DayOf(new DateTime(c.year,TournamentFinalMonth,TournamentFinalDay));
        int GroupCountFor(int teams){foreach(var g in new[]{8,6,4,3,2,1})if(4*g<=teams)return g;return 0;}
        List<string> TournamentField(string kind,int year)
        {
            var n=Nat;List<string> field;var hosts=TournamentHosts(kind,year);
            if(kind=="COPA")field=ConfedNations("CONMEBOL").Concat(ConfedNations("CONCACAF")).Take(TournamentSize(kind)).ToList();
            else{
                field=n.comps.Where(c=>c.qualifying&&c.kind==kind&&c.year==year).SelectMany(c=>c.qualified).Distinct().ToList();
                if(field.Count<TournamentSize(kind))field.AddRange(NationalRanking().Select(r=>r.nation).Where(x=>!field.Contains(x)&&(kind=="WC"?NationConfederation(x)!="":NationConfederation(x)==(kind=="EURO"?"UEFA":"CAF"))).Take(TournamentSize(kind)-field.Count).ToList());
            }
            field=field.Where(x=>!hosts.Contains(x)).OrderByDescending(Elo).ThenBy(x=>x,StringComparer.Ordinal).Take(TournamentSize(kind)-hosts.Count).ToList();
            return hosts.Concat(field).ToList();
        }
        void PlanTournaments(Database db)
        {
            var n=Nat;int year=Date.Year;int start=DayOf(new DateTime(year,TournamentStartMonth,TournamentStartDay));
            foreach(var kind in TournamentKinds(year)){
                string id=kind+year;if(n.comps.Any(c=>c.id==id)||n.honours.Any(h=>h.comp==id)||life.day<start-TournamentSetupDays||life.day>=start)continue;
                var field=TournamentField(kind,year);int g=GroupCountFor(field.Count);if(g==0)continue;
                var c=new NationalCompetition{id=id,kind=kind,year=year,field=field.Take(4*g).ToList()};c.hosts=TournamentHosts(kind,year).Where(x=>c.field.Contains(x)).ToList();
                c.groups=DealGroups(c.field.OrderByDescending(x=>c.hosts.Contains(x)?1e6f:Elo(x)).ToList(),g);n.comps.Add(c);   // hôtes têtes de série
                var days=new List<int>{start,start+GroupGapDays,start+2*GroupGapDays};foreach(var group in c.groups)AddGroupFixtures(c,group,days,true,true);
                foreach(var f in n.fixtures.Where(f=>f.comp==c.id))ApplyHost(c,f);
                AddNationalNews(TournamentLabel(kind)+" "+year+" : tirage au sort effectué ("+c.field.Count+" nations, "+g+" groupes).");
                if(n.managed!=""&&c.field.Contains(n.managed))Mail("Fédération","Tirage de "+TournamentLabel(kind)+" "+year,"Votre sélection est qualifiée. Groupe "+c.groups.First(x=>x.nations.Contains(n.managed)).name+" : "+string.Join(", ",c.groups.First(x=>x.nations.Contains(n.managed)).nations.Select(NationLabel))+". Confirmez votre liste de 23 avant le premier match.",null,"national");
            }
        }
        void StartKnockout(Database db,NationalCompetition c)
        {
            var tables=c.groups.Select(g=>NationalTable(c.id,g.name)).ToList();int ko=NextPow2(2*tables.Count);var adv=new List<Standing>();
            for(int pos=0;adv.Count<ko&&pos<4;pos++)
                adv.AddRange(tables.Where(t=>t.Count>pos).Select(t=>t[pos]).OrderByDescending(x=>x.points).ThenByDescending(x=>x.gf-x.ga).ThenByDescending(x=>x.gf).ThenByDescending(x=>Elo(x.club)).ThenBy(x=>x.club,StringComparer.Ordinal).Take(ko-adv.Count));
            int lastGroupDay=Nat.fixtures.Where(f=>f.comp==c.id).Max(f=>f.day);
            foreach(var out_ in c.field.Except(adv.Select(x=>x.club)).ToList())EndAbsence(c,out_,lastGroupDay);
            c.slots=ko;c.stage=1;var seeds=adv.Select(x=>x.club).ToList();var pairs=new List<string[]>();for(int i=0;i<ko/2;i++)pairs.Add(new[]{seeds[i],seeds[ko-1-i]});
            AddKnockoutRound(c,pairs);
        }
        void AddKnockoutRound(NationalCompetition c,List<string[]> pairs)
        {
            int rounds=Log2(c.slots),day=FinalDay(c)-KnockoutGapDays*(rounds-c.stage);
            for(int i=0;i<pairs.Count;i++)ApplyHost(c,AddNational(c.id,null,pairs[i][0],pairs[i][1],day,c.stage,true,true,"r"+c.stage+"-"+i));
        }
        void AdvanceKnockout(Database db,NationalCompetition c)
        {
            var round=Nat.fixtures.Where(f=>f.comp==c.id&&f.knockout&&f.round==c.stage).OrderBy(f=>int.Parse(f.tie.Substring(f.tie.IndexOf('-')+1))).ToList();
            foreach(var f in round)EndAbsence(c,f.winner==f.home?f.away:f.home,f.day);
            if(round.Count==1){FinishTournament(db,c,round[0]);return;}
            c.stage++;var pairs=new List<string[]>();for(int i=0;i+1<round.Count;i+=2)pairs.Add(new[]{round[i].winner,round[i+1].winner});AddKnockoutRound(c,pairs);
        }
        // Etape atteinte : 0 absent, 1 groupes, 2 huitiemes, 3 quarts, 4 demies, 5 finale, 6 vainqueur.
        public int NationalStageReached(NationalCompetition c,string nation)
        {
            if(!c.field.Contains(nation))return 0;
            var ko=Nat.fixtures.Where(f=>f.comp==c.id&&f.knockout&&(f.home==nation||f.away==nation)).OrderBy(f=>f.round).ToList();if(ko.Count==0)return 1;
            var last=ko[ko.Count-1];int teams=c.slots>>(last.round-1);bool won=last.played&&last.winner==nation;
            int Tier(int t)=>t>=16?2:t==8?3:t==4?4:5;
            return teams==2?(won?6:5):won?Tier(teams/2):Tier(teams);
        }
        void FinishTournament(Database db,NationalCompetition c,NationalFixture final)
        {
            c.champion=final.winner;c.runnerUp=final.winner==final.home?final.away:final.home;c.finished=true;
            Nat.honours.Add(new NationalHonour{year=c.year,comp=c.id,champion=c.champion,runnerUp=c.runnerUp,managedStage=Nat.managed!=""?NationalStageReached(c,Nat.managed):-1});
            if(Nat.honours.Count>40)Nat.honours.RemoveAt(0);
            foreach(var a in Nat.absences.Where(a=>a.comp==c.id&&!a.resting))a.until=Math.Min(a.until,FinalDay(c)+1);
            AddNationalNews(NationLabel(c.champion)+" remporte "+TournamentLabel(c.kind)+" "+c.year+" face à "+NationLabel(c.runnerUp)+" ("+final.hg+"-"+final.ag+(final.penHome+final.penAway>0?", tab "+final.penHome+"-"+final.penAway:"")+").");
            if(Nat.managed!=""&&c.field.Contains(Nat.managed))ReviewTournament(db,c);
        }
        void EndAbsence(NationalCompetition c,string nation,int day){var a=Nat.absences.FirstOrDefault(x=>x.comp==c.id&&x.nation==nation&&!x.resting);if(a!=null)a.until=Math.Min(a.until,day+1);}

        // ---- absence des joueurs pendant les tournois, retour fatigue ----
        void TournamentAbsenceDay(Database db)
        {
            var n=Nat;
            foreach(var c in n.comps.Where(c=>!c.qualifying&&!c.absent&&!c.finished).ToArray()){
                int first=n.fixtures.Where(f=>f.comp==c.id).Select(f=>f.day).DefaultIfEmpty(int.MaxValue).Min();if(life.day<first-1)continue;
                c.absent=true;int until=FinalDay(c)+1,own=0;var pools=NationPools(db);var injured=new HashSet<string>(AiDepth().injuries.Select(i=>i.player));
                foreach(var nation in c.field){
                    List<string> ids;if(nation==n.managed)ids=NationalSquadIds(db);
                    else ids=NationPool(db,nation).Where(p=>p.unavailableDays<=0&&!injured.Contains(p.id)&&!OnInternationalDuty(p.id)).Take(NationalSquadSize).Select(p=>p.id).ToList();
                    n.absences.Add(new NationalAbsence{nation=nation,comp=c.id,ids=string.Join(",",ids),start=life.day,until=until});
                    foreach(var id in ids){var p=db.Find(id);var person=p?.team==club?life.players.FirstOrDefault(x=>x.id==id):null;if(person!=null){person.dutyUntil=until;own++;}}
                }
                AddNationalNews(TournamentLabel(c.kind)+" "+c.year+" : coup d’envoi, les sélections rejoignent leur camp de base.");
                if(own>0)Mail("Secrétariat sportif",TournamentLabel(c.kind)+" "+c.year+" : "+own+" joueur"+(own>1?"s":"")+" absent"+(own>1?"s":""),"Vos internationaux disputent le tournoi. Ils reviendront fatigués et auront droit à du repos avant la reprise : prévoyez la préparation d’été sans eux.",null,"calendar");
            }
            foreach(var a in n.absences.ToArray()){
                int left=a.until-life.day;
                if(left<=0){if(a.resting)EndRest(db,a);else ReturnFromTournament(db,a);continue;}
                foreach(var id in a.ids.Split(new[]{','},StringSplitOptions.RemoveEmptyEntries)){var p=db.Find(id);if(p!=null&&p.team!=club&&p.unavailableDays<left)p.unavailableDays=left;}
            }
        }
        void ReturnFromTournament(Database db,NationalAbsence a)
        {
            var n=Nat;int matches=n.fixtures.Count(f=>f.comp==a.comp&&f.played&&(f.home==a.nation||f.away==a.nation));
            float fatigue=TournamentFatigueBase+TournamentFatiguePerMatch*matches;int rest=TournamentRestBase+TournamentRestPerMatch*matches;
            bool champion=n.comps.FirstOrDefault(c=>c.id==a.comp)?.champion==a.nation;var injured=new HashSet<string>(AiDepth().injuries.Select(i=>i.player));var back=new List<string>();
            foreach(var id in a.ids.Split(new[]{','},StringSplitOptions.RemoveEmptyEntries)){
                var p=db.Find(id);if(p==null)continue;
                bool hurt=MixedIdentity("tinj/"+id+"/"+a.comp)%1000<TournamentReturnInjuryChance*InjuryProneness.Factor(p)*1000;
                var person=p.team==club?life.players.FirstOrDefault(x=>x.id==id):null;
                if(person!=null){
                    person.dutyUntil=0;person.fitness=Mathx.Clamp(person.fitness-fatigue,15,100);person.restUntil=Math.Max(person.restUntil,life.day+rest);person.morale=Mathx.Clamp(person.morale+(champion?6:matches>=4?3:0),10,100);
                    p.caps+=Math.Max(1,matches);SavePlayer(p);if(hurt&&Injury(id)==null){OpenInjury(db,id,"muscle");back.Add(p.name+" (blessé)");}else back.Add(p.name);
                }else{
                    p.fitness=Mathx.Clamp(p.fitness-fatigue,15,100);p.unavailableDays=Math.Max(p.unavailableDays,rest);
                    if(hurt&&!injured.Contains(id)){int days=DutyInjuryDaysMin+(int)(MixedIdentity("tinjd/"+id+"/"+a.comp)%DutyInjuryDaysSpread);p.unavailableDays=Math.Max(rest,days);AiDepth().injuries.Add(new AiInjury{player=id,until=life.day+days});SavePlayer(p);}
                }
            }
            a.matches=matches;a.fatigue=fatigue;a.resting=true;a.until=life.day+rest;
            if(back.Count>0)Mail("Staff médical","Retour de "+TournamentLabel(n.comps.FirstOrDefault(c=>c.id==a.comp)?.kind)+" : repos prescrit",string.Join(", ",back)+" : "+rest+" jours de repos et "+fatigue.ToString("0")+" points de condition en moins. Ils reprendront la préparation d’été en retard.",null,"medical");
        }
        void EndRest(Database db,NationalAbsence a)
        {
            var injured=new HashSet<string>(AiDepth().injuries.Select(i=>i.player));
            foreach(var id in a.ids.Split(new[]{','},StringSplitOptions.RemoveEmptyEntries)){var p=db.Find(id);if(p!=null&&p.team!=club&&!injured.Contains(id))p.unavailableDays=0;}
            Nat.absences.Remove(a);
        }
    }
}
