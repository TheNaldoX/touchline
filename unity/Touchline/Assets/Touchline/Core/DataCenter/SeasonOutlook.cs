using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Lot saison du Centre des données : classement mérité, projections de fin de championnat, risque de blessure à venir.
    // Lecture seule : aucun tirage du générateur de carrière, aucun résultat modifié. Formules : docs/CENTRE_DONNEES.md (Lot saison).

    // Cumul des buts attendus d'un club sur les matchs de championnat suivis (division du club dirigé, saison en cours).
    [Serializable] public class DataClubSeason
    {
        public string club;public int season,matches,engine,points,gf,ga;   // engine : matchs joués par le moteur (xG mesuré sur les tirs)
        public float xgF,xgA,xPts;
    }
    public sealed class DeservedRow
    {
        public string club;public int rank,deservedRank,played,points,matches,engine,coveredPoints,gf,ga;
        public float xgF,xgA,xPts;
        public float Luck=>coveredPoints-xPts;            // points pris moins points mérités, sur les mêmes matchs
        public int RankGap=>deservedRank-rank;            // positif : mieux classé que ne le valent ses occasions
    }
    public sealed class DeservedTable { public List<DeservedRow> rows=new List<DeservedRow>();public int played,covered,engine;public bool Complete=>covered>=played; }

    public sealed class ProjectionRow
    {
        public string club;public int rank,points,played,bestRank,worstRank;
        public float title,europe,relegation,promotion,meanPoints,meanRank;   // probabilités entre 0 et 1
    }
    public sealed class LeagueProjection
    {
        public bool available;public string division;
        public List<ProjectionRow> rows=new List<ProjectionRow>();
        public int runs,remaining,europePlaces,relegationPlaces,promotionPlaces;
        public bool relegationPlayoff,promotionPlayoff;   // une place de barrage existe en plus des places directes
        public bool phased;                               // championnat à deux phases dont la seconde n'est pas encore programmée
    }
    public struct ProjectionFixture { public int home,away;public float homeGoals,awayGoals; }

    public sealed class InjuryOutlookRow
    {
        public string id,name,position,tone;
        public bool injured;public int injuryDays,apps;
        public float fitness,share=-1,minutesPerApp,usualPct=-1,fullPct,endFitnessFull;   // share : part des matchs récents du club où il a joué (-1 inconnue)
    }
    public sealed class InjuryOutlook
    {
        public List<InjuryOutlookRow> rows=new List<InjuryOutlookRow>();
        public int matches,days,sampleMatches;public bool sampleIsSeason;
        public float expectedInjuries;   // somme des risques au temps de jeu habituel
    }

    public static class SeasonOutlook
    {
        public const int MaxGoals=11;                 // le tirage des scores du jeu s'arrête à 11 buts par équipe
        public const int DefaultRuns=1000;            // saisons simulées pour les projections (erreur d'environ 1,5 point de pourcentage)
        public const int InjuryHorizonMatches=5;      // prochains matchs officiels couverts par le risque à venir
        public const float FullMatchMinutes=90f;
        public const float RiskHighPct=10f,RiskMidPct=8f;  // seuils de couleur du risque cumulé sur l'horizon ; repère : 6,4 % pour un titulaire frais sans fragilité qui joue cinq matchs entiers

        static double[] Cumulative(double lambda)
        {
            var c=new double[MaxGoals+1];double l=Math.Max(1e-6,lambda),p=Math.Exp(-l),sum=0;
            for(int k=0;k<=MaxGoals;k++){sum+=p;c[k]=sum;p*=l/(k+1);}
            return c;
        }
        // Points attendus d'une équipe dont les buts suivent deux lois de Poisson indépendantes de moyennes données (buts attendus, sans échelle).
        public static float ExpectedPoints(float goalsFor,float goalsAgainst)
        {
            var a=Cumulative(goalsFor);var b=Cumulative(goalsAgainst);double w=0,d=0,t=0;
            for(int i=0;i<=MaxGoals;i++){double pi=a[i]-(i>0?a[i-1]:0);for(int j=0;j<=MaxGoals;j++){double q=pi*(b[j]-(j>0?b[j-1]:0));t+=q;if(i>j)w+=q;else if(i==j)d+=q;}}
            return t<=0?1f:(float)((3*w+d)/t);
        }
        // Ajoute un match de championnat au cumul des deux clubs. homeGoals/awayGoals : buts attendus ; hg/ag : score réel.
        public static void Record(DataCenterState state,int season,string home,string away,float homeGoals,float awayGoals,int hg,int ag,bool engine)
        {
            if(state==null||home==null||away==null)return;
            Add(state,season,home,homeGoals,awayGoals,hg,ag,engine);Add(state,season,away,awayGoals,homeGoals,ag,hg,engine);
        }
        static void Add(DataCenterState state,int season,string club,float f,float a,int gf,int ga,bool engine)
        {
            var row=state.clubs.FirstOrDefault(x=>x.club==club&&x.season==season);
            if(row==null){state.clubs.RemoveAll(x=>x.season<season);row=new DataClubSeason{club=club,season=season};state.clubs.Add(row);}   // seule la saison en cours est gardée
            row.matches++;if(engine)row.engine++;row.xgF+=f;row.xgA+=a;row.xPts+=ExpectedPoints(f,a);row.gf+=gf;row.ga+=ga;row.points+=gf>ga?3:gf==ga?1:0;
        }
        // Classement mérité : clubs du classement réel triés par points attendus (puis différence de buts attendus, puis identifiant).
        public static DeservedTable Deserved(IList<Standing> table,IEnumerable<DataClubSeason> clubs,int season)
        {
            var t=new DeservedTable();if(table==null)return t;
            var by=(clubs??Enumerable.Empty<DataClubSeason>()).Where(c=>c!=null&&c.season==season).GroupBy(c=>c.club).ToDictionary(g=>g.Key,g=>g.First());
            for(int i=0;i<table.Count;i++){
                var s=table[i];by.TryGetValue(s.club,out var c);
                t.rows.Add(new DeservedRow{club=s.club,rank=i+1,played=s.played,points=s.points,gf=s.gf,ga=s.ga,matches=c?.matches??0,engine=c?.engine??0,coveredPoints=c?.points??0,xgF=c?.xgF??0,xgA=c?.xgA??0,xPts=c?.xPts??0});
                t.played+=s.played;t.covered+=Math.Min(s.played,c?.matches??0);t.engine+=c?.engine??0;
            }
            var order=t.rows.OrderByDescending(r=>r.xPts).ThenByDescending(r=>r.xgF-r.xgA).ThenBy(r=>r.club,StringComparer.Ordinal).ToList();
            for(int i=0;i<order.Count;i++)order[i].deservedRank=i+1;
            return t;
        }

        // Simule `runs` fins de championnat. table : classement actuel ; group : rang de groupe (championnats scindés), 0 sinon ;
        // promotable : clubs qui peuvent monter (les réserves ne montent pas). Ordre final : groupe, points, différence, buts, identifiant.
        public static LeagueProjection Simulate(IList<Standing> table,IList<ProjectionFixture> fixtures,int[] group,bool[] promotable,int europePlaces,int relegationPlaces,int promotionPlaces,uint seed,int runs=DefaultRuns)
        {
            int n=table?.Count??0;var result=new LeagueProjection{runs=runs,remaining=fixtures?.Count??0,europePlaces=Math.Min(europePlaces,n),relegationPlaces=Math.Min(relegationPlaces,n),promotionPlaces=Math.Min(promotionPlaces,n)};
            if(n<2||runs<=0)return result;
            result.available=true;
            var name=Enumerable.Range(0,n).OrderBy(i=>table[i].club,StringComparer.Ordinal).ToArray();var alpha=new int[n];for(int i=0;i<n;i++)alpha[name[i]]=i;
            int fx=fixtures?.Count??0;var ch=new double[fx][];var ca=new double[fx][];
            for(int i=0;i<fx;i++){ch[i]=Cumulative(fixtures[i].homeGoals);ca[i]=Cumulative(fixtures[i].awayGoals);}
            var title=new int[n];var europe=new int[n];var down=new int[n];var up=new int[n];var best=new int[n];var worst=new int[n];var sumPoints=new long[n];var sumRank=new long[n];
            for(int i=0;i<n;i++)best[i]=n;
            var pts=new int[n];var gd=new int[n];var gf=new int[n];var order=new int[n];var rng=new SocialFeed.Rng(seed);
            Comparison<int> compare=(x,y)=>{
                int gx=group==null?0:group[x],gy=group==null?0:group[y];if(gx!=gy)return gx.CompareTo(gy);
                if(pts[x]!=pts[y])return pts[y].CompareTo(pts[x]);if(gd[x]!=gd[y])return gd[y].CompareTo(gd[x]);if(gf[x]!=gf[y])return gf[y].CompareTo(gf[x]);
                return alpha[x].CompareTo(alpha[y]);};
            for(int run=0;run<runs;run++){
                for(int i=0;i<n;i++){pts[i]=table[i].points;gd[i]=table[i].gf-table[i].ga;gf[i]=table[i].gf;order[i]=i;}
                for(int i=0;i<fx;i++){
                    int h=fixtures[i].home,a=fixtures[i].away,hg=Draw(ch[i],rng.Float()),ag=Draw(ca[i],rng.Float());
                    gf[h]+=hg;gf[a]+=ag;gd[h]+=hg-ag;gd[a]+=ag-hg;if(hg>ag)pts[h]+=3;else if(hg<ag)pts[a]+=3;else{pts[h]++;pts[a]++;}
                }
                Array.Sort(order,compare);int promoted=0;
                for(int r=0;r<n;r++){
                    int c=order[r];if(r==0)title[c]++;if(r<result.europePlaces)europe[c]++;if(r>=n-result.relegationPlaces)down[c]++;
                    if((promotable==null||promotable[c])&&promoted<result.promotionPlaces){promoted++;up[c]++;}
                    if(r+1<best[c])best[c]=r+1;if(r+1>worst[c])worst[c]=r+1;sumPoints[c]+=pts[c];sumRank[c]+=r+1;
                }
            }
            for(int i=0;i<n;i++)result.rows.Add(new ProjectionRow{club=table[i].club,rank=i+1,points=table[i].points,played=table[i].played,title=title[i]/(float)runs,europe=europe[i]/(float)runs,relegation=down[i]/(float)runs,promotion=up[i]/(float)runs,
                meanPoints=sumPoints[i]/(float)runs,meanRank=sumRank[i]/(float)runs,bestRank=best[i],worstRank=worst[i]});
            return result;
        }
        static int Draw(double[] cumulative,float u){for(int k=0;k<cumulative.Length;k++)if(u<cumulative[k])return k;return cumulative.Length-1;}

        // Places européennes assurées par le rang seul : la partie qualifie les `slots` premiers d'une liste triée par rang puis par niveau,
        // tous championnats de première division confondus. Le rang g est assuré si tous les clubs classés g ou mieux tiennent dans `slots`.
        public static int GuaranteedPlaces(IEnumerable<int> divisionSizes,int slots)
        {
            var sizes=(divisionSizes??Enumerable.Empty<int>()).ToList();if(sizes.Count==0||slots<=0)return 0;
            int g=0;while(g<sizes.Max()&&sizes.Sum(s=>Math.Min(g+1,s))<=slots)g++;
            return g;
        }

        // Risque cumulé de blessure en match sur les prochains matchs, d'après les règles du jeu.
        // fitness : condition du jour ; recovery[i] : condition regagnée entre le match i-1 (ou aujourd'hui) et le match i ; factor[i] : fragilité x rechute le jour du match i ;
        // share : probabilité de jouer chaque match ; minutes : minutes jouées quand il joue. Le jeu tire la blessure après le match, sur la condition de fin de match.
        public static float InjuryRisk(float fitness,IList<float> recovery,IList<float> factor,float share,float minutes,out float endFitness)
        {
            double safe=1;float fit=fitness;share=Math.Max(0,Math.Min(1,share));
            for(int i=0;i<recovery.Count;i++){
                float before=Math.Max(20,Math.Min(100,fit+recovery[i]));
                float after=Math.Max(Career.EstimatedFitnessFloor,before-minutes*Career.EstimatedFitnessPerMinute);
                double risk=Career.MatchInjuryBase*(1+(100-after)/Career.MatchInjuryFitnessScale)*factor[i];
                safe*=1-share*Math.Min(1,risk);fit=before-share*(before-after);
            }
            endFitness=fit;return (float)(100*(1-safe));
        }
        // Probabilité affichée : une simulation ne prouve ni 0 ni 100 %, sauf si plus aucun match ne reste (settled).
        public static string Percent(float p,bool settled)
        {
            if(!settled&&p<.005f)return "<1 %";if(!settled&&p>.995f)return ">99 %";
            return ((int)Math.Round(p*100)).ToString(System.Globalization.CultureInfo.InvariantCulture)+" %";
        }
        public static string Ordinal(int rank)=>rank==1?"1er":rank.ToString(System.Globalization.CultureInfo.InvariantCulture)+"e";
        public static string RiskTone(float pct)=>pct>=RiskHighPct?"red":pct>=RiskMidPct?"orange":"blue";
    }

    public partial class Career
    {
        // Repères de AdvanceDay et RecordMatch relus ici pour les estimations (un test compare ces valeurs à une journée réellement avancée).
        public const float RestDayRecovery=5f,HeavyDayRecovery=.7f,NormalDayRecovery=2.6f,MedicalRecoveryPerLevel=.12f;   // condition regagnée par jour
        public const float EstimatedFitnessPerMinute=.18f,EstimatedFitnessFloor=25f;                                      // estimation du jeu quand la condition de sortie n'est pas mesurée

        Division ClubDivision()=>world?.divisions.FirstOrDefault(d=>d.clubs.Contains(club));
        bool TracksDeserved(Fixture f)=>f!=null&&!f.knockout&&world?.divisions.FirstOrDefault(d=>d.id==f.league)?.clubs.Contains(club)==true;
        // Match résolu par un score : les moyennes des deux lois de Poisson du tirage sont les buts attendus du match.
        void RecordDeservedSimulated(Fixture f,float homeGoals,float awayGoals)
        {
            if(TracksDeserved(f))SeasonOutlook.Record(DataState(),world.year,f.home,f.away,homeGoals,awayGoals,f.hg,f.ag,false);
        }
        // Match joué par le moteur : xG mesuré sur les tirs, ramené en buts par le rapport buts / xG du moteur.
        void RecordDeservedEngine(Fixture f)
        {
            if(!TracksDeserved(f)||match?.metrics==null||match.metrics.Length<2)return;
            bool home=f.home==club;float own=match.metrics[0].xg*TeamAnalytics.EngineXgScale,other=match.metrics[1].xg*TeamAnalytics.EngineXgScale;
            SeasonOutlook.Record(DataState(),world.year,f.home,f.away,home?own:other,home?other:own,f.hg,f.ag,true);
        }
        public DeservedTable BuildDeservedTable()
        {
            var division=ClubDivision();if(division==null)return new DeservedTable();
            return SeasonOutlook.Deserved(Table(division.id),DataState().clubs,world.year);
        }

        // Projection du championnat du club dirigé : chaque match restant est tiré avec la règle de score du jeu (niveau actuel des onze disponibles),
        // y compris vos matchs, que le moteur jouera en réalité. Générateur séparé de celui de la carrière : rien n'est modifié.
        public LeagueProjection BuildLeagueProjection(Database db,int runs=SeasonOutlook.DefaultRuns)
        {
            var division=ClubDivision();if(division==null||db==null)return new LeagueProjection();
            var table=Table(division.id);var index=new Dictionary<string,int>(StringComparer.Ordinal);for(int i=0;i<table.Count;i++)index[table[i].club]=i;
            var strength=table.Select(t=>Strength(db,t.club)).ToArray();var fixtures=new List<ProjectionFixture>();
            foreach(var f in world.fixtures.Where(f=>f.league==division.id&&!f.played&&!f.knockout).OrderBy(f=>f.day).ThenBy(f=>f.id,StringComparer.Ordinal)){
                if(!index.TryGetValue(f.home,out int h)||!index.TryGetValue(f.away,out int a))continue;
                float diff=(strength[h]-strength[a])/22;
                fixtures.Add(new ProjectionFixture{home=h,away=a,homeGoals=Mathx.Clamp(1.45f+diff,.25f,3.4f),awayGoals=Mathx.Clamp(1.1f-diff,.25f,3.1f)});
            }
            var split=world.splits?.FirstOrDefault(x=>x.league==division.id);
            var group=table.Select(t=>split==null||split.top.Contains(t.club)?0:split.middle==null||split.middle.Count==0||split.middle.Contains(t.club)?1:2).ToArray();
            var promotable=table.Select(t=>db.clubs.FirstOrDefault(c=>c.id==t.club)?.reserve!=true).ToArray();
            var zones=LeagueZones(db,division);
            var p=SeasonOutlook.Simulate(table,fixtures,group,zones.reserveRule?promotable:null,zones.europe,zones.down,zones.up,SocialFeed.Hash("projection/"+division.id+"/"+world.year+"/"+life.day),runs);
            p.division=division.id;p.relegationPlayoff=zones.downPlayoff;p.promotionPlayoff=zones.upPlayoff;
            p.phased=db.leagues?.FirstOrDefault(l=>l.id==division.id)?.format?.StartsWith("split")==true&&split==null;
            return p;
        }
        // Places en jeu d'après les règles de la partie : Europe (ScheduleEurope), descentes et montées (ProgressPyramid ou échange direct de NewSeason).
        (int europe,int down,int up,bool downPlayoff,bool upPlayoff,bool reserveRule) LeagueZones(Database db,Division division)
        {
            int europe=0,down=0,up=0;bool downPlayoff=false,upPlayoff=false,reserveRule=false;
            bool InEurope(Division d)=>db.leagues?.FirstOrDefault(l=>l.id==d.id)?.outsideEurope!=true;
            if(world.enableEurope&&world.divisions.Sum(d=>d.clubs.Count)>=108&&IsTopDivision(division.id)&&InEurope(division)){
                int slots=36*Math.Min(3,world.divisions.Where(InEurope).Sum(d=>d.clubs.Count)/36);
                europe=SeasonOutlook.GuaranteedPlaces(world.divisions.Where(d=>IsTopDivision(d.id)&&InEurope(d)).Select(d=>d.clubs.Count),slots);
            }
            int Eligible(string id)=>world.divisions.FirstOrDefault(d=>d.id==id)?.clubs.Count(c=>db.clubs.FirstOrDefault(x=>x.id==c)?.reserve!=true)??0;
            if(db.pyramidRules?.Length>0){
                var below=db.pyramidRules.FirstOrDefault(r=>r.upper==division.id);
                if(below!=null&&division.clubs.Count>=8&&Eligible(below.lower)>=8){down=below.down>0?below.down:below.direct;downPlayoff=below.down<=0&&below.mode!="direct";}
                var above=db.pyramidRules.FirstOrDefault(r=>r.lower==division.id);
                if(above!=null&&Eligible(division.id)>=8&&(world.divisions.FirstOrDefault(d=>d.id==above.upper)?.clubs.Count??0)>=8){up=above.direct;upPlayoff=above.mode!="direct";reserveRule=true;}
            }else{
                var bits=division.id.Split('.');
                if(bits.Length>=2&&int.TryParse(bits[1],out int tier)){
                    var lower=world.divisions.FirstOrDefault(d=>d.id==bits[0]+"."+(tier+1));if(lower!=null)down=Math.Min(3,Math.Min(division.clubs.Count,lower.clubs.Count)/4);
                    var upper=world.divisions.FirstOrDefault(d=>d.id==bits[0]+"."+(tier-1));if(upper!=null)up=Math.Min(3,Math.Min(upper.clubs.Count,division.clubs.Count)/4);
                }
            }
            return (europe,down,up,downPlayoff,upPlayoff,reserveRule);
        }

        // Condition regagnée un jour donné, comme dans AdvanceDay : jour protégé (veille ou jour de match, lendemain de match) ou repos convenu.
        float RecoveryOn(int day,int previousMatch,int nextMatch,bool agreedRest)
        {
            bool rest=life.training=="rest"||agreedRest||nextMatch-day<=1||day-previousMatch==1;
            return (rest?RestDayRecovery:life.training=="heavy"?HeavyDayRecovery:NormalDayRecovery)+FocusRecoveryBonus()+Level("medical")*MedicalRecoveryPerLevel;
        }
        // Risque de blessure en match sur les prochains matchs officiels, au temps de jeu habituel du joueur et s'il joue tout.
        public InjuryOutlook BuildInjuryOutlook(Database db)
        {
            var o=new InjuryOutlook();if(world==null||db==null||life==null)return o;
            var next=world.fixtures.Where(f=>!f.played&&f.league!="friendly"&&f.day>=life.day&&(f.home==club||f.away==club)).OrderBy(f=>f.day).ThenBy(f=>f.id,StringComparer.Ordinal).Take(SeasonOutlook.InjuryHorizonMatches).Select(f=>f.day).ToList();
            o.matches=next.Count;o.days=next.Count==0?0:next[next.Count-1]-life.day;
            var played=world.fixtures.Where(f=>f.played&&f.league!="friendly"&&(f.home==club||f.away==club)).Select(f=>f.day).ToList();
            var recent=played.Where(d=>life.day-d<HealthAnalytics.ChronicDays).ToList();
            var sample=recent.Count>0?recent:played;o.sampleIsSeason=recent.Count==0&&played.Count>0;o.sampleMatches=sample.Count;
            int lastPlayed=played.Count>0?played.Max():int.MinValue/2;var days=new HashSet<int>(sample);
            foreach(var p in db.Squad(club)){
                var row=new InjuryOutlookRow{id=p.id,name=p.name,position=p.position,fitness=p.fitness,tone="blue"};
                var injury=Injury(p.id);row.injured=injury!=null;row.injuryDays=injury?.remaining??0;
                var notes=PlayerMatchNotes(p.id).Where(n=>n.season==world.year&&n.minutes>0&&days.Contains(n.day)).ToList();
                row.apps=notes.Select(n=>n.day).Distinct().Count();
                if(sample.Count>0){row.share=Math.Min(1f,row.apps/(float)sample.Count);row.minutesPerApp=row.apps>0?Math.Min(SeasonOutlook.FullMatchMinutes,notes.Sum(n=>n.minutes)/(float)row.apps):0;}
                if(!row.injured&&next.Count>0){
                    var person=life.players.FirstOrDefault(x=>x.id==p.id);var closed=LastClosedInjury(p.id);
                    var recovery=new List<float>();var factor=new List<float>();int from=life.day;
                    for(int i=0;i<next.Count;i++){
                        float gain=0;for(int d=from+1;d<=next[i];d++)gain+=RecoveryOn(d,i==0?lastPlayed:next[i-1],next[i],person!=null&&person.restUntil>d);
                        recovery.Add(gain);from=next[i];
                        factor.Add(InjuryProneness.Factor(p)*(closed==null?1f:RelapseMultiplier(closed.type,next[i]-closed.closed)));
                    }
                    row.fullPct=SeasonOutlook.InjuryRisk(p.fitness,recovery,factor,1f,SeasonOutlook.FullMatchMinutes,out row.endFitnessFull);
                    if(row.share>=0){row.usualPct=SeasonOutlook.InjuryRisk(p.fitness,recovery,factor,row.share,row.minutesPerApp,out _);o.expectedInjuries+=row.usualPct/100f;}
                    row.tone=SeasonOutlook.RiskTone(row.share>=0?row.usualPct:row.fullPct);
                }else if(row.injured)row.tone="red";
                o.rows.Add(row);
            }
            o.rows=o.rows.OrderBy(r=>r.injured?1:0).ThenByDescending(r=>r.usualPct>=0?r.usualPct:r.fullPct).ThenBy(r=>r.id,StringComparer.Ordinal).ToList();
            return o;
        }
    }
}
