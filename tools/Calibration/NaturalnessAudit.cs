using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Touchline.Core;

namespace Touchline.Analysis
{
    // Mesure du « robotique » du match. Observateur passif : lit l'état toutes les 0,1 s, ne tire aucun hasard, ne modifie rien.
    // Les cibles (NaturalnessTargets) sont des hypothèses de conception posées AVANT la première mesure ; ce ne sont pas des données de suivi réelles.
    public sealed class NaturalnessObserver
    {
        public const float Dt=.1f;
        // Bandes de vitesse (m/s) : marche/arrêt, trot, course, course rapide, sprint.
        public static readonly float[] SpeedEdges={2f,4f,5.5f,7f};
        public readonly long[] speedTicks=new long[5];
        public long moveTicks,turnTicks,instantTurnTicks,reversalBase,reversalTicks,openTicks;
        public readonly long[] accHist=new long[41]; // |a| par pas de 0,5 m/s², dernier = 20+
        public readonly long[] decHist=new long[41]; // décélération (a le long de v) par pas de 0,5
        public double distance;public int distPlayers;
        // lignes
        public long lineTicks,linePerfect,gapTicks;public double gapCv,lineSum,lineSq;
        public long syncTicks,lockstepTicks;public double alignSum;public long alignCount;
        public double blockDepthSum,blockDepthSq,blockWidthSum,blockWidthSq;public long blockTicks;
        // réaction aux pertes de balle
        public readonly List<float> latencyStd=new List<float>();public long sameTick,latencySamples;public readonly List<float> latencies=new List<float>();
        // temps de conservation
        public readonly List<float> holds=new List<float>();
        // erreurs
        public readonly long[] passN=new long[4],passOk=new long[4];            // pression : <2, 2-4, 4-8, >8 m
        public readonly long[] skillN=new long[3],skillOk=new long[3];          // tiers de passe (bas, milieu, haut)
        public readonly long[] fitN=new long[2],fitOk=new long[2];              // fatigue : <75, >=75
        public int miscontrols;public long receptionN;
        // variété
        public readonly Dictionary<string,int> kinds=new Dictionary<string,int>();public readonly Dictionary<string,int> pairs=new Dictionary<string,int>();
        public readonly Dictionary<string,int> grams=new Dictionary<string,int>();public int gramTotal;public readonly int[] windowPasses=new int[9];
        // placement hors ballon / orientation
        public long facingN;public double facingErr;public long offBallN,offBallStill;public long optionTicks,optionOk;public int runsStarted;
        public readonly Dictionary<string,int> sprintLock=new Dictionary<string,int>();

        readonly Func<int,int> direction;readonly Database db;readonly MatchSimulation sim;
        readonly Point[] pv=new Point[22],pp=new Point[22];readonly float[] ps=new float[22];readonly float[] pa=new float[22];readonly bool[] pinit=new bool[22];
        readonly float[] lastHeading=new float[22];readonly float[] prevTurn=new float[22];readonly bool[] sprinting=new bool[22];readonly float[] slowAt=new float[22],slowSince=new float[22],extV=new float[22],extT=new float[22],lastExtT=new float[22];readonly bool[] extUp=new bool[22];public long pumpHalf;public readonly Dictionary<string,int> pumpBy=new Dictionary<string,int>();readonly string[] extIntent=new string[22];
        int seen;bool standard;string passer;int passSide;bool pendingPass;bool pendingOk;float pressureAt,fitAt,skillAt;
        string holder;float holdSince;
        // perte de balle en cours : suivi des réactions
        int turnSide=-1;float turnClock=-100;readonly Point[] v0=new Point[22];readonly float[] react=new float[22];
        readonly List<string> chain=new List<string>();string lastOwnerSide;
        public NaturalnessObserver(MatchSimulation sim,Database db){this.sim=sim;direction=sim.Direction;this.db=db;}

        static float Ang(Point a,Point b){float la=a.Length,lb=b.Length;if(la<.01f||lb<.01f)return 0;float c=Mathx.Clamp(Point.Dot(a,b)/(la*lb),-1,1);return (float)Math.Acos(c)*57.29578f;}
        static int Zone(Point p,int dir){int zx=(int)Mathx.Clamp((p.x*dir+52.5f)/35f,0,2.99f);int zz=(int)Mathx.Clamp((p.z+34f)/22.7f,0,2.99f);return zx*3+zz;}

        public void Sample(MatchState m)
        {
            if(m.halfTime||m.finished)return;
            // événements (passes) : suivi de l'issue
            for(;seen<m.events.Count;seen++)
            {
                var e=m.events[seen];
                if(e.kind=="pass"||e.kind=="through"||e.kind=="cross"||e.kind=="switch"||e.kind=="cutback")
                {
                    var from=Array.Find(m.actors,a=>a.id==e.player);if(from==null)continue;int dir=direction(from.side);
                    float near=99;foreach(var o in m.actors)if(!o.sentOff&&o.side!=from.side&&o.slot>0)near=Math.Min(near,Point.Distance(o.position,from.position));
                    var rcv=Array.Find(m.actors,a=>a.id==e.receiver);float pd=rcv==null?0:Point.Distance(rcv.position,from.position);standard=pd>=8&&pd<=25&&near>=3;pendingPass=true;passer=e.player;passSide=from.side;pressureAt=near;fitAt=from.fitness;skillAt=db.Find(e.player)?.Attribute("shortPassing")??60;
                    kinds[e.kind]=kinds.GetValueOrDefault(e.kind)+1;var key=e.player+">"+e.receiver;pairs[key]=pairs.GetValueOrDefault(key)+1;
                    int w=Math.Min(8,(int)(m.clock/Math.Max(1,m.HalfDuration*2)*9));windowPasses[w]++;
                    chain.Add(Zone(e.position,dir)+e.kind[0].ToString());if(chain.Count>=4){var g=string.Concat(chain.Skip(chain.Count-4));grams[g]=grams.GetValueOrDefault(g)+1;gramTotal++;}
                }
                else if(e.kind=="shot"||e.kind=="interception"||e.kind=="tackle"||e.kind=="offside"||e.kind=="foul"||e.kind=="clearance")chain.Clear();
            }
            var b=m.ball;var owner=string.IsNullOrEmpty(b.owner)?null:Array.Find(m.actors,a=>a.id==b.owner);
            if(pendingPass){
                if(owner!=null&&owner.id!=passer){Close(owner.side==passSide);}
                else if(m.restart>0||m.phase!="play"&&m.phase!=null&&m.restart>0)Close(false);
            }
            if(m.restart>0||b.fixedStart){holder=null;for(int i=0;i<22;i++)pinit[i]=false;return;}
            openTicks++;
            // temps de conservation
            string cur=owner?.id;
            if(cur!=holder){if(holder!=null&&cur==null&&false){}holder=cur;holdSince=m.clock;}
            // perte de balle : démarrage du suivi des réactions
            int side=owner==null?-1:owner.side;
            if(side>=0&&lastOwnerSide!=null&&side.ToString()!=lastOwnerSide){turnSide=side;turnClock=m.clock;for(int i=0;i<22;i++){v0[i]=m.actors[i].velocity;react[i]=-1;}}
            if(side>=0)lastOwnerSide=side.ToString();
            if(turnSide>=0){
                float el=m.clock-turnClock;
                if(el>3.05f){FinishReaction();turnSide=-1;}
                else for(int i=0;i<22;i++){var a=m.actors[i];if(a.slot==0||a.sentOff||react[i]>=0||a.id==owner?.id)continue;
                    if(Point.Distance(a.velocity,v0[i])>1.3f)react[i]=el;}
            }
            // trajectoires
            double[] sp=new double[22];int movers=0;
            for(int i=0;i<22;i++)
            {
                var a=m.actors[i];if(a.slot==0||a.sentOff)continue;
                float s=a.velocity.Length;
                int band=0;for(int q=0;q<SpeedEdges.Length;q++)if(s>=SpeedEdges[q])band=q+1;speedTicks[band]++;
                distance+=s*Dt;
                if(pinit[i]){
                    var acc=(a.velocity-pv[i])*(1/Dt);float am=acc.Length;accHist[Math.Min(40,(int)(am*2))]++;
                    float along=s>.5f?Point.Dot(acc,a.velocity.Normalized):0;if(along<0)decHist[Math.Min(40,(int)(-along*2))]++;
                    if(s>2.5f&&ps[i]>2.5f){float turn=Ang(a.velocity,pv[i])/Dt;turnTicks++;if(turn>360)instantTurnTicks++;
                        float signed=a.velocity.x*pv[i].z-a.velocity.z*pv[i].x;float st=Math.Sign(signed)*Ang(a.velocity,pv[i]);
                        if(Math.Abs(st)>3&&Math.Abs(prevTurn[i])>3){reversalBase++;if(Math.Sign(st)!=Math.Sign(prevTurn[i]))reversalTicks++;}
                        prevTurn[i]=st;}else prevTurn[i]=0;
                    // départ d'un appel : passage au-dessus de 5,5 m/s depuis moins de 3 m/s
                    if(s>=2f)slowAt[i]=m.clock;if(s>5f&&!sprinting[i]&&m.clock-slowAt[i]>=0f&&slowSince[i]>=.5f){runsStarted++;sprinting[i]=true;}
                    if(s<4f)sprinting[i]=false;slowSince[i]=s<2f?slowSince[i]+Dt:0;
                    // pompage : alternance accélération/freinage d'amplitude >= 2 m/s en moins de 2,5 s
                    if(s>extV[i]&&extUp[i]){extV[i]=s;extT[i]=m.clock;}else if(s<extV[i]&&!extUp[i]){extV[i]=s;extT[i]=m.clock;}
                    else if(extUp[i]&&extV[i]-s>=3f||!extUp[i]&&s-extV[i]>=3f){if(m.clock-lastExtT[i]<2.5f&&a.intent==extIntent[i]){pumpHalf++;pumpBy[a.intent]=pumpBy.GetValueOrDefault(a.intent)+1;}lastExtT[i]=extT[i];extUp[i]=!extUp[i];extV[i]=s;extT[i]=m.clock;extIntent[i]=a.intent;}
                }
                sp[i]=s;pv[i]=a.velocity;ps[i]=s;pinit[i]=true;
                if(s>1f)movers++;
                // orientation : un joueur lent regarde-t-il le jeu ?
                if(s<2f&&!a.action.Equals("kick")&&Point.Distance(a.position,b.position)<35&&a!=owner){var toBall=b.position-a.position;if(toBall.Length>2){var face=new Point((float)Math.Sin(a.angle),(float)Math.Cos(a.angle));facingN++;facingErr+=Ang(face,toBall);}}
            }
            distPlayers=0;
            // joueurs sans ballon de l'équipe en possession : immobilité
            if(owner!=null){for(int i=0;i<22;i++){var a=m.actors[i];if(a.slot==0||a.sentOff||a.side!=owner.side||a==owner)continue;offBallN++;if(a.velocity.Length<.6f)offBallStill++;}
                // options de passe : coéquipiers à 8-30 m avec un couloir libre et un adversaire à plus de 3 m
                int opts=0;foreach(var t in m.actors){if(t.sentOff||t.side!=owner.side||t==owner||t.slot==0)continue;float d=Point.Distance(t.position,owner.position);if(d<8||d>30)continue;
                    bool blocked=false;foreach(var o in m.actors){if(o.sentOff||o.side==owner.side||o.slot==0)continue;float u=MatchSimulation.Projection(owner.position,t.position,o.position);if(u<.05f||u>.95f)continue;if(Point.Distance(o.position,Point.Lerp(owner.position,t.position,u))<1.8f){blocked=true;break;}}
                    if(!blocked)opts++;}
                optionTicks++;if(opts>=3)optionOk++;}
            // lignes : défenseurs (profondeur < 38) quand l'équipe défend avec le ballon dans sa moitié ou le milieu
            if(owner!=null)for(int sd=0;sd<2;sd++){
                if(owner.side==sd)continue;int dir=direction(sd);var t=sim.Tactic(sd);
                if(b.position.x*dir>10)continue;
                var xs=new List<float>();var zs=new List<float>();
                foreach(var a in m.actors){if(a.sentOff||a.side!=sd||a.slot==0)continue;if(t.withoutBall[a.slot].y<38){xs.Add(a.position.x*dir);zs.Add(a.position.z);}}
                if(xs.Count>=3){float spread=xs.Max()-xs.Min();lineTicks++;lineSum+=spread;lineSq+=spread*spread;if(spread<1f)linePerfect++;
                    if(zs.Count>=4){zs.Sort();var gaps=new List<float>();for(int k=1;k<zs.Count;k++)gaps.Add(zs[k]-zs[k-1]);float mg=gaps.Average();if(mg>.5f){float sd2=(float)Math.Sqrt(gaps.Select(g=>(g-mg)*(g-mg)).Average());gapCv+=sd2/mg;gapTicks++;}}}
                // profondeur et largeur du bloc (10 joueurs de champ)
                float lo=999,hi=-999,zl=999,zh=-999;int n=0;foreach(var a in m.actors){if(a.sentOff||a.side!=sd||a.slot==0)continue;float x=a.position.x*dir;lo=Math.Min(lo,x);hi=Math.Max(hi,x);zl=Math.Min(zl,a.position.z);zh=Math.Max(zh,a.position.z);n++;}
                if(n>=8){float dpt=hi-lo,wid=zh-zl;blockTicks++;blockDepthSum+=dpt;blockDepthSq+=dpt*dpt;blockWidthSum+=wid;blockWidthSq+=wid*wid;}
            }
            // synchronisation : alignement des vitesses entre coéquipiers en mouvement, et marche au pas (écart de vitesse)
            for(int sd=0;sd<2;sd++){
                var list=new List<Actor>();foreach(var a in m.actors)if(!a.sentOff&&a.side==sd&&a.slot>0&&a.velocity.Length>1.5f)list.Add(a);
                if(list.Count>=6){syncTicks++;var sps=list.Select(a=>a.velocity.Length).OrderBy(x=>x).ToArray();float med=sps[sps.Length/2];int near=sps.Count(x=>Math.Abs(x-med)<.35f);if(near>=list.Count*.7f)lockstepTicks++;
                    float c=0;int cn=0;for(int i=0;i<list.Count;i++)for(int j=i+1;j<list.Count;j++){c+=Point.Dot(list[i].velocity.Normalized,list[j].velocity.Normalized);cn++;}alignSum+=c/cn;alignCount++;}
            }
        }
        void Close(bool ok)
        {
            pendingPass=false;int pb=pressureAt<2?0:pressureAt<4?1:pressureAt<8?2:3;passN[pb]++;if(ok)passOk[pb]++;
            if(standard){int sb=skillAt<62?0:skillAt<76?1:2;skillN[sb]++;if(ok)skillOk[sb]++;int fb=fitAt<90?0:1;fitN[fb]++;if(ok)fitOk[fb]++;}
        }
        void FinishReaction()
        {
            var ls=new List<float>();for(int i=0;i<22;i++)if(react[i]>=0)ls.Add(react[i]);
            foreach(var l in ls){latencies.Add(l);latencySamples++;if(l<=Dt+.001f)sameTick++;}
            if(ls.Count>=5){float mean=ls.Average();latencyStd.Add((float)Math.Sqrt(ls.Select(x=>(x-mean)*(x-mean)).Average()));}
        }
        // Appelé à la fin du match : temps de conservation par joueur, erreurs de contrôle.
        public void Finish(MatchState m)
        {
            miscontrols=m.metrics[0].miscontrols+m.metrics[1].miscontrols;
            string pid=null;float t0=0;
            foreach(var e in m.events){
                if(e.kind=="pass"||e.kind=="through"||e.kind=="cross"||e.kind=="switch"||e.kind=="cutback"||e.kind=="shot"){
                    if(pid==e.player&&e.time-t0>0&&e.time-t0<12)holds.Add(e.time-t0);pid=e.receiver;t0=e.time;}
            }
        }
    }

    public static class NaturalnessReport
    {
        static readonly CultureInfo F=CultureInfo.GetCultureInfo("fr-FR");
        // Score 0..1 : 1 dans [lo;hi], décroît linéairement jusqu'à 0 à une distance tol en dehors.
        public static double Band(double x,double lo,double hi,double tol)=>x<lo?Math.Max(0,1-(lo-x)/tol):x>hi?Math.Max(0,1-(x-hi)/tol):1;
        public static double Percentile(long[] hist,double q,double step){long tot=hist.Sum();if(tot==0)return 0;long acc=0;for(int i=0;i<hist.Length;i++){acc+=hist[i];if(acc>=tot*q)return (i+1)*step;}return hist.Length*step;}
        static double Entropy(IEnumerable<int> counts){var c=counts.ToArray();double tot=c.Sum();if(tot==0)return 0;return -c.Where(x=>x>0).Sum(x=>x/tot*Math.Log(x/tot,2));}
        static double Cv(IEnumerable<double> v){var a=v.ToArray();if(a.Length<2)return 0;double m=a.Average();if(m<1e-9)return 0;return Math.Sqrt(a.Select(x=>(x-m)*(x-m)).Average())/m;}
        public sealed class Row{public string Family,Name,Unit,Target;public double Value,Score;}
        public static List<Row> Compute(NaturalnessObserver[] o,int audit,double[] auditPerMatch)
        {
            var rows=new List<Row>();int n=o.Length;
            void Add(string fam,string name,string unit,double value,string target,double score)=>rows.Add(new Row{Family=fam,Name=name,Unit=unit,Value=value,Target=target,Score=Math.Max(0,Math.Min(1,score))});
            long S(Func<NaturalnessObserver,long> f)=>o.Sum(f);
            double Sd(Func<NaturalnessObserver,double> f)=>o.Sum(f);
            // a) trajectoires
            long turnT=S(x=>x.turnTicks);double inst=100.0*S(x=>x.instantTurnTicks)/Math.Max(1,turnT);
            Add("a trajectoires","virages instantanés (>360°/s à >2,5 m/s)","% des ticks",inst,"<= 0,5",Band(inst,0,.5,2));
            var dec=new long[41];var acc=new long[41];foreach(var x in o)for(int i=0;i<41;i++){dec[i]+=x.decHist[i];acc[i]+=x.accHist[i];}
            double d99=Percentile(dec,.999,.5);Add("a trajectoires","décélération p99,9","m/s²",d99,"<= 8",Band(d99,0,8,6));
            long[] sp=new long[5];foreach(var x in o)for(int i=0;i<5;i++)sp[i]+=x.speedTicks[i];double tt=sp.Sum();
            double[] refShare={.50,.32,.11,.05,.02};double tvd=0;for(int i=0;i<5;i++)tvd+=Math.Abs(sp[i]/tt-refShare[i]);tvd/=2;
            Add("a trajectoires","profil de vitesses (distance à la référence : "+string.Join("/",sp.Select(s=>(100*s/tt).ToString("0",F)))+" %)","écart",tvd,"<= 0,10",Band(tvd,0,.10,.30));
            double km=Sd(x=>x.distance)/Math.Max(1,n)/20/1000*(1.0);
            Add("a trajectoires","distance par joueur de champ et match (km)","km",km,"9 à 12",Band(km,9,12,6));
            double rev=100.0*S(x=>x.reversalTicks)/Math.Max(1,S(x=>x.reversalBase));
            Add("a trajectoires","inversions de cap consécutives (tremblement)","% des ticks tournants",rev,"<= 10",Band(rev,0,10,25));
            // b) synchronisation
            double perfect=100.0*S(x=>x.linePerfect)/Math.Max(1,S(x=>x.lineTicks));
            Add("b synchronisation","ligne défensive parfaitement plate (écart < 1 m)","% des ticks",perfect,"<= 10",Band(perfect,0,10,40));
            double lm=Sd(x=>x.lineSum)/Math.Max(1,S(x=>x.lineTicks));double lsd=Math.Sqrt(Math.Max(0,Sd(x=>x.lineSq)/Math.Max(1,S(x=>x.lineTicks))-lm*lm));
            Add("b synchronisation","respiration de la ligne (écart-type de son écart)","m",lsd,">= 1,2 (moyenne "+lm.ToString("0.0",F)+" m)",Band(lsd,1.2,99,1.2));
            double gcv=Sd(x=>x.gapCv)/Math.Max(1,S(x=>x.gapTicks));
            Add("b synchronisation","irrégularité des intervalles latéraux de la ligne (CV)","CV",gcv,">= 0,25",Band(gcv,.25,99,.25));
            double lk=100.0*S(x=>x.lockstepTicks)/Math.Max(1,S(x=>x.syncTicks));
            Add("b synchronisation","équipe au pas (70 % des mobiles à ±0,35 m/s de la médiane)","% des ticks",lk,"<= 15",Band(lk,0,15,40));
            double al=Sd(x=>x.alignSum)/Math.Max(1,S(x=>x.alignCount));
            Add("b synchronisation","alignement moyen des vitesses entre coéquipiers (cosinus)","cos",al,"<= 0,45",Band(al,-1,.45,.4));
            // c) réaction
            var lat=o.SelectMany(x=>x.latencyStd).ToArray();double ls=lat.Length>0?lat.Average():0;
            Add("c réaction","dispersion du délai de réaction après une perte (écart-type par événement)","s",ls,">= 0,35",Band(ls,.35,99,.35));
            double same=100.0*S(x=>x.sameTick)/Math.Max(1,S(x=>x.latencySamples));
            Add("c réaction","joueurs réagissant dès le premier tick (<= 0,1 s)","%",same,"<= 25",Band(same,0,25,50));
            var holds=o.SelectMany(x=>x.holds).Select(h=>(double)h).ToArray();double hcv=Cv(holds);
            Add("c réaction","variation du temps de conservation du ballon (CV)","CV",hcv,">= 0,70 (moyenne "+(holds.Length>0?holds.Average():0).ToString("0.0",F)+" s)",Band(hcv,.7,99,.5));
            // d) erreurs
            double[] pr=new double[4];for(int i=0;i<4;i++)pr[i]=100.0*S(x=>x.passOk[i])/Math.Max(1,S(x=>x.passN[i]));
            double gradP=pr[3]-pr[0];Add("d erreurs humaines","écart de réussite des passes libre (>8 m) / pressé (<2 m) ("+string.Join(" / ",pr.Select(v=>v.ToString("0",F)))+" %)","points",gradP,">= 12",Band(gradP,12,99,12));
            double[] sr=new double[3];for(int i=0;i<3;i++)sr[i]=100.0*S(x=>x.skillOk[i])/Math.Max(1,S(x=>x.skillN[i]));
            double gradS=sr[2]-sr[0];Add("d erreurs humaines","écart de réussite selon la qualité de passe (passes de 8 à 25 m, adversaire à >= 3 m ; tiers bas / milieu / haut : "+string.Join(" / ",sr.Select(v=>v.ToString("0",F)))+" %)","points",gradS,">= 6",Band(gradS,6,99,6));
            double[] fr=new double[2];for(int i=0;i<2;i++)fr[i]=100.0*S(x=>x.fitOk[i])/Math.Max(1,S(x=>x.fitN[i]));
            double gradF=fr[1]-fr[0];if(S(x=>x.fitN[0])>=200&&S(x=>x.fitN[1])>=200)Add("d erreurs humaines","écart de réussite selon la fatigue (fitness >= 90 moins < 90 : "+string.Join(" / ",fr.Select(v=>v.ToString("0",F)))+" %)","points",gradF,">= 3",Band(gradF,3,99,4));
            double mis=Sd(x=>x.miscontrols)/Math.Max(1,n);Add("d erreurs humaines","mauvais contrôles par match","par match",mis,"15 à 45",Band(mis,15,45,20));
            // e) décisions
            double au=audit/(double)Math.Max(1,n);Add("e décisions","décisions peu logiques (DecisionAuditObserver)","par match",au,"<= 4",Band(au,0,4,6));
            double top=auditPerMatch.Length>0?auditPerMatch.Max()/Math.Max(.0001,auditPerMatch.Sum())*100:0;
            Add("e décisions","part du critère le plus répétitif","%",top,"<= 40",Band(top,0,40,50));
            // f) variété
            var pairCounts=new Dictionary<string,int>();foreach(var x in o)foreach(var kv in x.pairs)pairCounts[kv.Key]=pairCounts.GetValueOrDefault(kv.Key)+kv.Value;
            double herf=0;{double tot=pairCounts.Values.Sum();if(tot>0)herf=pairCounts.Values.Sum(v=>(v/tot)*(v/tot));}
            // diversité de séquences : 4-grammes distincts / total, moyenne par match
            double dist=o.Where(x=>x.gramTotal>30).Select(x=>(double)x.grams.Count/x.gramTotal).DefaultIfEmpty(0).Average();
            Add("f variété","diversité des séquences de 4 passes (distincts / total, par match)","ratio",dist,">= 0,85",Band(dist,.85,1,.3));
            var kindMix=new Dictionary<string,int>();foreach(var x in o)foreach(var kv in x.kinds)kindMix[kv.Key]=kindMix.GetValueOrDefault(kv.Key)+kv.Value;
            double kEnt=Entropy(kindMix.Values);Add("f variété","entropie des types de passes","bits",kEnt,">= 0,9",Band(kEnt,.9,9,.5));
            var rhythm=o.Select(x=>Cv(x.windowPasses.Take(9).Select(v=>(double)v))).ToArray();double rcv=rhythm.Average();
            Add("f variété","variation du rythme (CV des passes par neuvième de match, par match)","CV",rcv,">= 0,08",Band(rcv,.08,99,.08));
            // g) placement
            double face=Sd(x=>x.facingErr)/Math.Max(1,S(x=>x.facingN));
            Add("g hors ballon","orientation des joueurs lents vers le ballon (écart moyen)","degrés",face,"<= 55",Band(face,0,55,50));
            double still=100.0*S(x=>x.offBallStill)/Math.Max(1,S(x=>x.offBallN));
            Add("g hors ballon","coéquipiers du porteur immobiles (< 0,6 m/s)","%",still,"<= 25",Band(still,0,25,35));
            double opt=100.0*S(x=>x.optionOk)/Math.Max(1,S(x=>x.optionTicks));
            Add("g hors ballon","porteur avec >= 3 options de passe dégagées","% des ticks",opt,">= 55",Band(opt,55,100,40));
            double runs=Sd(x=>x.runsStarted)/Math.Max(1,n);
            Add("a trajectoires","pompage de vitesse (demi-cycles >= 3 m/s en < 2,5 s sans changement d'intention) par joueur de champ et match","par joueur",Sd(x=>x.pumpHalf)/Math.Max(1,n)/20,"<= 60",Band(Sd(x=>x.pumpHalf)/Math.Max(1,n)/20,0,60,200));
            Add("g hors ballon","départs en course (> 5 m/s après >= 0,5 s sous 2 m/s)","par match",runs,"150 à 450",Band(runs,150,450,200));
            return rows;
        }
        public static string Format(List<Row> rows,int matches,string title)
        {
            var sb=new StringBuilder();
            sb.AppendLine($"Naturel du match : {title}, {matches} matchs. Observateur passif (aucun tirage). Cibles = hypothèses de conception posées avant la mesure, pas des données de suivi réelles.");
            sb.AppendLine("| Famille | Mesure | Valeur | Cible | Score |\n|---|---|---:|---|---:|");
            foreach(var r in rows)sb.AppendLine($"| {r.Family} | {r.Name} | {r.Value.ToString("0.00",F)} {r.Unit} | {r.Target} | {(100*r.Score).ToString("0",F)} |");
            var fam=rows.GroupBy(r=>r.Family).Select(g=>(g.Key,g.Average(r=>r.Score))).ToArray();
            sb.AppendLine();foreach(var (k,v) in fam)sb.AppendLine($"Famille {k} : {(100*v).ToString("0.0",F)}");
            sb.AppendLine($"SCORE NATUREL composite (moyenne des familles) : {(100*fam.Average(f=>f.Item2)).ToString("0.0",F)} / 100");
            return sb.ToString();
        }
    }
}

static partial class P
{
    static void ApplyTune()
    {
        // Réglages d'essai (outil de mesure seulement) : TUNE=Nom=valeur,Nom=valeur sur les champs statiques publics de MatchSimulation.
        foreach(var kv in (Environment.GetEnvironmentVariable("TUNE")??"").Split(',',StringSplitOptions.RemoveEmptyEntries)){var parts=kv.Split('=');var f=typeof(MatchSimulation).GetField(parts[0])??typeof(DisplayPace).GetField(parts[0]);if(f==null)throw new ArgumentException("TUNE inconnu : "+parts[0]);f.SetValue(null,f.FieldType==typeof(bool)?(object)(parts[1]=="1"):Convert.ChangeType(float.Parse(parts[1],CultureInfo.InvariantCulture),f.FieldType));}
    }
    static void AuditNatural(string[] a)
    {
        int n=a.Length>0?int.Parse(a[0]):100;uint seed0=a.Length>1?uint.Parse(a[1]):1;string title=a.Length>2?a[2]:"mesure";
        ApplyTune();
        var db=JsonSerializer.Deserialize<Database>(File.ReadAllText(FindDatabase()),new JsonSerializerOptions{IncludeFields=true});db.Find(db.players[0].id);
        var leagues=db.leagues.Where(l=>!l.scoutingOnly&&l.tier==1).Select(l=>l.id).ToHashSet();
        var clubs=db.clubs.Where(c=>c.playable&&!c.reserve&&leagues.Contains(c.league)).ToArray();
        var rng=new Random((int)seed0);var pairs=new List<(string,string,uint)>();
        while(pairs.Count<n){var h=clubs[rng.Next(clubs.Length)];var cands=clubs.Where(c=>c.league==h.league&&c.id!=h.id).ToArray();if(cands.Length==0)continue;var w=cands[rng.Next(cands.Length)];pairs.Add((h.id,w.id,(uint)rng.Next()));}
        var obs=new Touchline.Analysis.NaturalnessObserver[n];var aud=new Touchline.Analysis.DecisionAuditObserver[n];var stats=new MatchStats[n];
        Parallel.For(0,n,new ParallelOptions{MaxDegreeOfParallelism=Environment.ProcessorCount},i=>{
            MatchSimulation sim=null;
            stats[i]=Play(db,pairs[i].Item1,pairs[i].Item2,pairs[i].Item3,prepare:x=>{sim=x;obs[i]=new Touchline.Analysis.NaturalnessObserver(x,db);aud[i]=new Touchline.Analysis.DecisionAuditObserver(x.Direction);},
                sample:m=>{obs[i].Sample(m);aud[i].Sample(m);},observe:m=>obs[i].Finish(m));
        });
        var ok=Enumerable.Range(0,n).Where(i=>!stats[i].error).ToArray();
        var o=ok.Select(i=>obs[i]).ToArray();int na=Touchline.Analysis.DecisionAuditObserver.Labels.Length;var per=new double[na];foreach(var i in ok)for(int q=0;q<na;q++)per[q]+=aud[i].Counts[q];
        var rows=Touchline.Analysis.NaturalnessReport.Compute(o,(int)per.Sum(),per);
        Console.Write(Touchline.Analysis.NaturalnessReport.Format(rows,ok.Length,title));
        {var pb=new Dictionary<string,int>();foreach(var x in o)foreach(var kv in x.pumpBy)pb[kv.Key]=pb.GetValueOrDefault(kv.Key)+kv.Value;Console.WriteLine("Pompage par intention : "+string.Join("; ",pb.OrderByDescending(k=>k.Value).Select(k=>k.Key+" "+(k.Value/(double)o.Length/20).ToString("0.0"))));}
        Console.WriteLine("Audit par critère et match : "+string.Join("; ",Enumerable.Range(0,na).Select(q=>(per[q]/ok.Length).ToString("0.00",System.Globalization.CultureInfo.InvariantCulture)+" "+Touchline.Analysis.DecisionAuditObserver.Labels[q])));
        if(Touchline.Analysis.DecisionAuditObserver.Dbg!=null)foreach(var kv in Touchline.Analysis.DecisionAuditObserver.Dbg.OrderByDescending(x=>x.Value).Take(400))Console.WriteLine("  audit-dbg "+kv.Key+" "+kv.Value);
        Console.WriteLine($"Buts {ok.Average(i=>stats[i].goals):0.00}, tirs {ok.Average(i=>stats[i].shots):0.0}, passes {ok.Average(i=>stats[i].passes):0}, réussite {100.0*ok.Sum(i=>stats[i].completed)/Math.Max(1,ok.Sum(i=>stats[i].passes)):0.0} %");
    }
}
