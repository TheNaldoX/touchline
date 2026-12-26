using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Touchline.Core;

namespace Touchline.Analysis
{
    // Anomalies de trajectoire sur des matchs entiers (observateur passif, 0,1 s, aucun tirage) : téléportations, pivots, gardien, reprises de jeu.
    // Orientation : celle qui est affichée (RestartLookPoint pendant un arrêt). Voir docs/QA_MATCH_COMPLET.md. Chaque anomalie est comptée par type et garde quelques exemples (graine, horloge, joueur) pour la filmer.
    public sealed class TrajectoryObserver
    {
        const float Dt=.1f;
        public const float MaxPlayerSpeed=10.5f;   // m/s : au-delà, un joueur se téléporte
        public const float MaxAcceleration=16f;    // m/s² : au-delà, la vitesse saute
        public const float MaxBallSpeed=45f;       // m/s
        public const float SnapTurn=60f;           // ° en un pas (le moteur tourne à 286 °/s au plus, soit 29 ° par pas)
        public const float OverlapDistance=.45f,OverlapSeconds=.5f; // m, s : deux corps au même endroit
        public const float KeeperRoam=25f;         // m : gardien loin de son but en jeu ouvert
        public const float StuckRestart=75f;       // s : reprise qui n'arrive pas
        public readonly Dictionary<string,int> count=new Dictionary<string,int>();public readonly Dictionary<string,List<string>> examples=new Dictionary<string,List<string>>();
        public readonly Dictionary<string,List<float>> values=new Dictionary<string,List<float>>();
        readonly MatchSimulation sim;readonly uint seed;readonly string fixture;
        readonly Point[] last=new Point[22],lastV=new Point[22];readonly float[] lastA=new float[22],lastRaw=new float[22];readonly string[] lastAction=new string[22],lastId=new string[22];readonly float[,] overlap=new float[22,22];
        readonly float[] spin=new float[22],spinStart=new float[22];
        readonly Pump[] raw=new Pump[22];
        public long rawPump,nearPump;
        // Même définition que NaturalnessObserver : demi-cycles de 3 m/s ou plus en moins de 2,5 s, à intention constante, en jeu ouvert.
        sealed class Pump{float ext,extAt,lastAt;bool up;string intent;
            public bool Sample(float s,float clock,string now){
                if(s>ext&&up||s<ext&&!up){ext=s;extAt=clock;return false;}
                if(up&&ext-s>=3f||!up&&s-ext>=3f){bool hit=clock-lastAt<2.5f&&now==intent;lastAt=extAt;up=!up;ext=s;extAt=clock;intent=now;return hit;}
                return false;}}
        public const float FrozenPlay=12f;         // s
        Point frozenAt;float frozenSince;bool frozenHit,stuck;
        Point lastBall;bool have;int period=0,seen;string phase="",lastPhase="";float phaseStart,minutesLast;bool afterGoal;int keeperStill;
        public TrajectoryObserver(MatchSimulation sim,uint seed,string fixture){this.sim=sim;this.seed=seed;this.fixture=fixture;}
        void Hit(string kind,string detail,MatchState m){count[kind]=count.GetValueOrDefault(kind)+1;if(!examples.TryGetValue(kind,out var l))examples[kind]=l=new List<string>();if(l.Count<4)l.Add(FormattableString.Invariant($"{fixture} graine {seed} t={m.clock:0.0} : {detail}"));}
        void Value(string kind,float v){if(!values.TryGetValue(kind,out var l))values[kind]=l=new List<float>();l.Add(v);}
        // Saut de vitesse au contact d'un autre corps : paire d'intentions, loin ou près du ballon (2 m).
        public long shocks,shocksOffBall;public readonly Dictionary<string,int> shockPairs=new Dictionary<string,int>();
        void Shock(MatchState m,int i){var a=m.actors[i];int best=-1;float d=ShockDistance;for(int j=0;j<22;j++){var o=m.actors[j];if(j==i||o.sentOff)continue;float x=Point.Distance(a.position,o.position);if(x<d){d=x;best=j;}}
            if(best<0)return;var q=m.actors[best];shocks++;bool off=Point.Distance(a.position,m.ball.position)>2&&Point.Distance(q.position,m.ball.position)>2;if(off)shocksOffBall++;
            string k=(off?"loin":"près")+" du ballon, "+(a.side==q.side?"coéquipiers":"adversaires")+", "+a.action+"/"+a.intent+" contre "+q.action+"/"+q.intent;shockPairs[k]=shockPairs.GetValueOrDefault(k)+1;}
        public const float ShockDistance=.75f;     // m : un saut de vitesse à moins de cette distance d'un autre corps est un choc
        static float Deg(float a){a*=180/(float)Math.PI;while(a>180)a-=360;while(a<-180)a+=360;return a;}
        public void Sample(MatchState m)
        {
            if(m.halfTime||m.finished){have=false;return;}
            if(m.period!=period){period=m.period;have=false;phase="";}
            var b=m.ball;bool open=m.restart<=0;
            if(m.phase!=phase){
                if(phase!=""&&phase!="play"&&m.phase=="play"){Value("durée reprise "+phase+" (s)",m.clock-phaseStart);if(m.clock-phaseStart>StuckRestart)Hit("reprise bloquée ("+phase+")",$"{m.clock-phaseStart:0.0} s",m);}
                if(m.phase=="goal")afterGoal=true;lastPhase=phase;phase=m.phase;phaseStart=m.clock;stuck=false;
            }
            // Reprise qui ne part jamais : signalée pendant l'arrêt, sans attendre un retour au jeu qui peut ne pas venir.
            if(!stuck&&phase!="play"&&phase!=""&&m.clock-phaseStart>StuckRestart){stuck=true;Hit("reprise bloquée en cours ("+phase+")",$"depuis {phaseStart:0.0}, tireur {Array.FindIndex(m.actors,x=>x.id==m.restartTaker)}",m);}
            for(;seen<m.events.Count;seen++){
                var e=m.events[seen];if(e.kind!="kickoff"||!have)continue;
                int k=Array.FindIndex(m.actors,a=>a.id==e.player);if(k<0)continue;
                var aim=b.end-b.start;string when=afterGoal?"après un but":"début de période";afterGoal=false;
                Value("coup d'envoi "+when+" : angle entre le regard du tireur et sa passe (°)",Math.Abs(Deg((float)Math.Atan2(aim.x,aim.z)-lastA[k])));
            }
            if(have){
                for(int i=0;i<22;i++){var a=m.actors[i];if(a.sentOff||a.id!=lastId[i])continue;
                    var d=a.position-last[i];float speed=d.Length/Dt;
                    if(speed>MaxPlayerSpeed)Hit("joueur téléporté","slot "+i+" "+a.action+"/"+a.intent+$" {speed:0.0} m/s, phase {m.phase}",m);
                    if(Point.Distance(a.previous,last[i])>.001f)Hit("position précédente discontinue","slot "+i+" phase "+m.phase,m);
                    var acc=(a.velocity-lastV[i]).Length/Dt;if(acc>MaxAcceleration)Shock(m,i);if(acc>MaxAcceleration)Hit("vitesse qui saute ("+a.action+(a.action=="run"?"/"+a.intent+(open?"":"/"+m.phase):"")+")",$"slot {i} {lastV[i].Length:0.0} -> {a.velocity.Length:0.0} m/s, avant {lastAction[i]}",m);
                    if(Math.Abs(d.Length/Dt-a.velocity.Length)>2.5f)Hit("déplacement sans vitesse ("+a.action+")",$"slot {i} déplacé à {speed:0.0} m/s, vitesse {a.velocity.Length:0.0}",m);
                    float turn=Deg(a.angle-(a.action=="run"||a.action=="idle"?lastRaw[i]:lastA[i]));if(Math.Abs(turn)>SnapTurn)Hit("pivot instantané ("+(a.action=="kick"?"kick "+a.actionKind+(lastAction[i]=="control"?" en une touche":""):a.action)+(m.clock-phaseStart<1&&lastPhase!="play"&&lastPhase!=""?", reprise "+lastPhase:", en jeu")+")",$"slot {i} {turn:0} ° avant {lastAction[i]}",m);
                    if(open&&Math.Abs(a.position.x)>52.6f)Hit("joueur hors terrain","slot "+i,m);
                    // toupie : plus d'un tour complet dans le même sens sous 2 m/s
                    if(a.velocity.Length<2&&Math.Abs(turn)>2&&(spin[i]==0||Math.Sign(turn)==Math.Sign(spin[i]))){if(spin[i]==0)spinStart[i]=m.clock;spin[i]+=turn;if(Math.Abs(spin[i])>330){Hit("toupie ("+(open?"en jeu":m.phase)+", "+a.intent+")",$"slot {i} {spin[i]:0} ° en {m.clock-spinStart[i]:0.0} s, {a.action}/{a.intent}",m);spin[i]=0;}}else spin[i]=0;
                }
                for(int i=0;i<22;i++)for(int j=i+1;j<22;j++){var p=m.actors[i];var q=m.actors[j];
                    if(p.sentOff||q.sentOff||Point.Distance(p.position,q.position)>OverlapDistance){overlap[i,j]=0;continue;}
                    overlap[i,j]+=Dt;if(overlap[i,j]>=OverlapSeconds&&overlap[i,j]<OverlapSeconds+Dt*.99f)Hit("corps superposés "+(open?"en jeu":"sur "+m.phase),$"slots {i} et {j} ({p.action}/{p.intent}, {q.action}/{q.intent}) vitesses {p.velocity.Length:0.0} et {q.velocity.Length:0.0}, reste {m.restart:0.0} s, tireur {Array.FindIndex(m.actors,x=>x.id==m.restartTaker)}, mur {m.restartWall?.Count}",m);}
                if(open&&lastPhase!="goal"){
                    if(Point.Distance(b.position,b.previous)/Dt>MaxBallSpeed)Hit("ballon téléporté","type "+b.kind+$" {Point.Distance(b.position,b.previous)/Dt:0} m/s, durée {b.duration:0.00} écoulé {b.elapsed:0.00} départ-arrivée {Point.Distance(b.start,b.end):0.0} m, départ-précédent {Point.Distance(b.start,b.previous):0.0} m, phase {m.phase}",m);
                    if(Point.Distance(b.previous,lastBall)>.05f&&m.clock-phaseStart>.15f)Hit("ballon : départ de pas discontinu","type "+b.kind+$" {Point.Distance(b.previous,lastBall):0.00} m",m);
                }
                for(int s=0;s<2;s++){var k=m.actors[s*11];if(k.sentOff)continue;int dir=sim.Direction(s);
                    float out_=k.position.x*dir+52.5f;var goal=new Point(-52.5f*dir,0);float ballGoal=Point.Distance(b.position,goal);
                    if(open&&out_>KeeperRoam)Hit("gardien très loin de son but",$"{out_:0} m, ballon à {ballGoal:0} m, {k.action}/{k.intent}",m);
                    if(open&&b.side!=s&&ballGoal<25&&k.action!="dive"&&k.action!="claim"){
                        // distance du gardien à la bissectrice ballon-centre du but
                        var axis=(goal-b.position).Normalized;var rel=k.position-b.position;Value("gardien : écart à l'axe ballon-but, ballon à moins de 25 m (m)",Math.Abs(rel.x*axis.z-rel.z*axis.x));
                        var look=b.position-k.position;Value("gardien : écart du regard au ballon, ballon à moins de 25 m (°)",Math.Abs(Deg((float)Math.Atan2(look.x,look.z)-k.angle)));
                    }
                    if(k.action=="dive"&&lastAction[s*11]!="dive"){Value("plongeon : distance gardien-ballon au départ (m)",Point.Distance(k.position,b.position));if(!open)Hit("plongeon pendant un arrêt","",m);
                        if(b.kind!="shot"&&!b.goalAttempt)Hit("plongeon sans tir","type "+b.kind,m);}
                    if(b.held&&b.owner==k.id){keeperStill++;if(keeperStill==120)Hit("gardien garde le ballon plus de 12 s",k.action,m);}else if(b.held==false&&s==1)keeperStill=0;
                }
            }
            // jeu figé : ballon en jeu qui ne quitte pas un cercle de 3 m pendant FrozenPlay secondes
            if(!open||Point.Distance(b.position,frozenAt)>3){frozenAt=b.position;frozenSince=m.clock;frozenHit=false;}
            else if(!frozenHit&&m.clock-frozenSince>FrozenPlay){frozenHit=true;var o=Array.Find(m.actors,x=>x.id==b.owner);var near=m.actors.Where(x=>!x.sentOff).OrderBy(x=>Point.Distance(x.position,b.position)).Take(3);
                Hit("jeu figé",$"ballon {b.kind} tenu={b.held} porteur {(o==null?"aucun":o.action+"/"+o.intent+" slot "+o.slot)} décision {m.decision:0.0} ; proches : {string.Join(", ",near.Select(x=>x.action+"/"+x.intent+" "+Point.Distance(x.position,b.position).ToString("0.0")+" m v "+x.velocity.Length.ToString("0.0")))}",m);}
            if(open)for(int i=0;i<22;i++){var a=m.actors[i];if(a.slot==0||a.sentOff)continue;raw[i]??=new Pump();if(raw[i].Sample(a.velocity.Length,m.clock,a.intent)){rawPump++;if(Point.Distance(a.position,b.position)<14)nearPump++;}}
            for(int i=0;i<22;i++){var a=m.actors[i];last[i]=a.position;lastV[i]=a.velocity;lastRaw[i]=a.angle;lastA[i]=sim.RestartLookPoint(a,out var look)?(float)Math.Atan2(look.x-a.position.x,look.z-a.position.z):a.angle;lastAction[i]=a.action;lastId[i]=a.id;}
            lastBall=b.position;have=true;
        }
    }
}
static partial class P
{
    static void AuditTrajectory(string[] a)
    {
        int n=a.Length>0?int.Parse(a[0]):100;uint seed0=a.Length>1?uint.Parse(a[1]):1;
        var db=JsonSerializer.Deserialize<Database>(File.ReadAllText(FindDatabase()),new JsonSerializerOptions{IncludeFields=true});db.Find(db.players[0].id);
        var leagues=db.leagues.Where(l=>!l.scoutingOnly&&l.tier==1).Select(l=>l.id).ToHashSet();
        var clubs=db.clubs.Where(c=>c.playable&&!c.reserve&&leagues.Contains(c.league)).ToArray();
        var rng=new Random((int)seed0);var pairs=new List<(string,string,uint)>();
        while(pairs.Count<n){var h=clubs[rng.Next(clubs.Length)];var cands=clubs.Where(c=>c.league==h.league&&c.id!=h.id).ToArray();if(cands.Length==0)continue;var w=cands[rng.Next(cands.Length)];pairs.Add((h.id,w.id,(uint)rng.Next()));}
        var obs=new Touchline.Analysis.TrajectoryObserver[n];var stats=new MatchStats[n];
        Parallel.For(0,n,new ParallelOptions{MaxDegreeOfParallelism=Environment.ProcessorCount},i=>{var (h,w,s)=pairs[i];
            stats[i]=Play(db,h,w,s,prepare:x=>obs[i]=new Touchline.Analysis.TrajectoryObserver(x,s,h+"-"+w),sample:m=>obs[i].Sample(m));});
        foreach(var e in stats.Where(x=>x.error))Console.WriteLine("Erreur : "+e.err);
        var ok=Enumerable.Range(0,n).Where(i=>!stats[i].error).Select(i=>obs[i]).ToArray();var fr=CultureInfo.GetCultureInfo("fr-FR");
        Console.WriteLine($"# Trajectoires : {ok.Length} matchs\n\n| Anomalie | par match | exemples |\n|---|---:|---|");
        foreach(var k in ok.SelectMany(o=>o.count.Keys).Distinct().OrderByDescending(k=>ok.Sum(o=>o.count.GetValueOrDefault(k))))
            Console.WriteLine($"| {k} | {(ok.Sum(o=>o.count.GetValueOrDefault(k))/(double)ok.Length).ToString("0.00",fr)} | {string.Join(" ; ",ok.Where(o=>o.examples.ContainsKey(k)).Take(3).Select(o=>o.examples[k][0]))} |");
        Console.WriteLine($"\nVariations de vitesse par joueur et match : {(ok.Sum(o=>o.rawPump)/20.0/ok.Length).ToString("0",fr)}, dont {(ok.Sum(o=>o.nearPump)/20.0/ok.Length).ToString("0",fr)} à moins de 14 m du ballon");
        Console.WriteLine($"Chocs entre joueurs (saut de vitesse au contact) par match : {(ok.Sum(o=>o.shocks)/(double)ok.Length).ToString("0",fr)}, dont {(ok.Sum(o=>o.shocksOffBall)/(double)ok.Length).ToString("0",fr)} à plus de 2 m du ballon");
        if(Environment.GetEnvironmentVariable("TRAJ_SHOCKS")=="1")foreach(var g in ok.SelectMany(o=>o.shockPairs).GroupBy(x=>x.Key).OrderByDescending(g=>g.Sum(x=>x.Value)).Take(25))Console.WriteLine($"  {(g.Sum(x=>x.Value)/(double)ok.Length).ToString("0.0",fr)} : {g.Key}");
        Console.WriteLine("\n| Mesure | n | médiane | p95 | max |\n|---|---:|---:|---:|---:|");
        foreach(var k in ok.SelectMany(o=>o.values.Keys).Distinct().OrderBy(k=>k)){var v=ok.Where(o=>o.values.ContainsKey(k)).SelectMany(o=>o.values[k]).OrderBy(x=>x).ToArray();
            Console.WriteLine($"| {k} | {v.Length} | {v[v.Length/2].ToString("0.0",fr)} | {v[(int)(v.Length*.95)].ToString("0.0",fr)} | {v[^1].ToString("0.0",fr)} |");}
    }
}
