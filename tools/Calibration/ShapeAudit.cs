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
    // Cohérence tactique mesurée en simulation (observateur passif : lit l'état toutes les 0,1 s, aucun tirage, rien n'est modifié).
    // Postes : défense = profondeur de base < 38, milieu < 60, attaque au-delà (mêmes seuils que le moteur). Repère d'équipe : x en m depuis sa propre ligne de but.
    public sealed class ShapeObserver
    {
        public const float Dt=.1f;
        public const float OutOfPosition=20f;  // m : au-delà, un joueur est « hors position » par rapport à son poste de base
        // [0] avec ballon, [1] sans ballon
        public readonly double[][] lineSum=new double[2][]{new double[3],new double[3]};public readonly long[] ticks=new long[2];
        public readonly double[] depthSum=new double[2],widthSum=new double[2],gapDM=new double[2],gapMA=new double[2],fidelity=new double[2];public readonly long[] fidelityN=new long[2],outPos=new long[2];
        public readonly double[] depthSq=new double[2];
        // pressing
        public long pressTicks,dangerTicks,dangerZero;public double pressers,coverers;public long pressZero,pressThree,pressFarTicks;
        // repli après perte (3 s et 6 s)
        public double goalside3,goalside6,depth3,depth6;public int losses;
        readonly List<(float clock,int side,Point ball)> pendingLoss=new List<(float,int,Point)>();
        // coups de pied arrêtés
        public int wallKicks,corners,cornerAtt,cornerDef,freeKicks,wallPlayers,throwIns,throwOptions,throwFree;public int cornerAttBox,cornerDefBox;
        // adaptation au score (après 60 min) : [0] mène, [1] à égalité, [2] mené ; ligne défensive, ligne haute, position du ballon
        public readonly double[] adaptLine=new double[3],adaptBall=new double[3],adaptMentality=new double[3];public readonly long[] adaptTicks=new long[3];
        // même équipe avant 60 min (référence) et après, par état du score : neutralise l'écart de niveau entre meneurs et menés
        public readonly double[,] preSum=new double[2,2];public readonly long[] preN=new long[2];public readonly double[,,] postSum=new double[2,3,2];public readonly long[,] postN=new long[2,3];
        // choix
        public int shots,longShots,passes,backPasses,lossOwnThird,lossesTotal,lossFinalThird;
        readonly Func<int,int> direction;readonly MatchSimulation sim;int seen;int lastOwnerSide=-1;Point lastOwnerBall;
        string lastPhase;
        public ShapeObserver(MatchSimulation sim){this.sim=sim;direction=sim.Direction;}

        public void Sample(MatchState m)
        {
            if(m.halfTime||m.finished)return;
            // événements
            for(;seen<m.events.Count;seen++){
                var e=m.events[seen];int dir=direction(e.side);
                if(e.kind=="shot"){shots++;if(52.5f-e.position.x*dir>25)longShots++;}
                else if(e.kind=="pass"||e.kind=="through"||e.kind=="switch"){passes++;var rc=Array.Find(m.actors,a=>a.id==e.receiver);if(rc!=null&&(rc.position.x-e.position.x)*dir<-3)backPasses++;}
            }
            var b=m.ball;var owner=string.IsNullOrEmpty(b.owner)?null:Array.Find(m.actors,a=>a.id==b.owner);
            // coups de pied arrêtés : relevé au dernier tick avant la reprise
            if(m.restart>0&&m.restart<=Dt+.001f&&(m.phase=="corner"||m.phase=="free-kick"||m.phase=="throw-in")&&m.phase!=lastPhase){lastPhase=m.phase;SetPiece(m);}
            if(m.restart>Dt+.5f)lastPhase=null;
            if(m.restart>0||b.fixedStart){return;}
            // pertes de balle : suivi du repli
            int side=owner==null?-1:owner.side;
            if(side>=0){
                if(lastOwnerSide>=0&&side!=lastOwnerSide){losses++;lossesTotal++;int ld=direction(lastOwnerSide);float depthFromOwnGoal=lastOwnerBall.x*ld+52.5f;if(depthFromOwnGoal<35)lossOwnThird++;else if(depthFromOwnGoal>70)lossFinalThird++;pendingLoss.Add((m.clock,lastOwnerSide,lastOwnerBall));}
                lastOwnerSide=side;lastOwnerBall=b.position;
            }
            for(int k=pendingLoss.Count-1;k>=0;k--){var pl=pendingLoss[k];float el=m.clock-pl.clock;
                if(el>=3f&&el<3.05f)Recovery(m,pl.side,true);
                if(el>=6f){Recovery(m,pl.side,false);pendingLoss.RemoveAt(k);}}
            if(owner==null)return;
            // formes
            for(int sd=0;sd<2;sd++){
                int st=owner.side==sd?0:1;int dir=direction(sd);var t=sim.Tactic(sd);
                var sumL=new double[3];var cnt=new int[3];float minX=999,maxX=-999,minZ=999,maxZ=-999;int n=0;double fid=0;int fn=0,oop=0;
                float bx=b.position.x*dir;
                foreach(var a in m.actors){if(a.sentOff||a.side!=sd||a.slot==0)continue;
                    float x=a.position.x*dir+52.5f;float y=t.withoutBall[a.slot].y;int line=y<38?0:y<60?1:2;sumL[line]+=x;cnt[line]++;
                    minX=Math.Min(minX,x);maxX=Math.Max(maxX,x);minZ=Math.Min(minZ,a.position.z);maxZ=Math.Max(maxZ,a.position.z);n++;
                    var baseP=t.Position(a.slot,st==0,bx);var actual=a.position*dir;float d=Point.Distance(baseP,actual);fid+=d;fn++;if(d>OutOfPosition)oop++;}
                if(cnt[0]==0||cnt[1]==0||cnt[2]==0||n<8)continue;
                ticks[st]++;for(int l=0;l<3;l++)lineSum[st][l]+=sumL[l]/cnt[l];
                depthSum[st]+=maxX-minX;depthSq[st]+=(maxX-minX)*(maxX-minX);widthSum[st]+=maxZ-minZ;gapDM[st]+=sumL[1]/cnt[1]-sumL[0]/cnt[0];gapMA[st]+=sumL[2]/cnt[2]-sumL[1]/cnt[1];
                fidelity[st]+=fid;fidelityN[st]+=fn;outPos[st]+=oop;
                double line0=sumL[0]/cnt[0],ballX=bx+52.5f;
                if(m.Minute<60){preSum[sd,0]+=line0;preSum[sd,1]+=ballX;preN[sd]++;}else{int q=m.score[sd]>m.score[1-sd]?0:m.score[sd]==m.score[1-sd]?1:2;postSum[sd,q,0]+=line0;postSum[sd,q,1]+=ballX;postN[sd,q]++;}
                if(m.Minute>=60){int sc=m.score[sd]>m.score[1-sd]?0:m.score[sd]==m.score[1-sd]?1:2;adaptTicks[sc]++;adaptLine[sc]+=sumL[0]/cnt[0];adaptBall[sc]+=bx+52.5f;adaptMentality[sc]+=t.mentality;}
            }
            // pressing : adversaires du porteur
            var def=1-owner.side;int pr=0,cv=0;float nearest=99;
            foreach(var a in m.actors){if(a.sentOff||a.side!=def||a.slot==0)continue;float d=Point.Distance(a.position,owner.position);nearest=Math.Min(nearest,d);if(d>12)continue;if(a.intent=="press"||a.intent=="delay"||a.intent=="mark-carrier"||a.intent=="recover-chase")pr++;else if(a.intent=="cover")cv++;}
            pressTicks++;pressers+=pr;coverers+=cv;if(pr==0)pressZero++;if(owner.position.x*direction(owner.side)>17.5f){dangerTicks++;if(pr==0)dangerZero++;}if(pr>=3)pressThree++;
        }
        void Recovery(MatchState m,int side,bool at3)
        {
            int dir=direction(side);float bx=m.ball.position.x*dir;int gs=0,n=0;float minX=999,maxX=-999;
            foreach(var a in m.actors){if(a.sentOff||a.side!=side||a.slot==0)continue;n++;float x=a.position.x*dir;if(x<bx)gs++;minX=Math.Min(minX,x);maxX=Math.Max(maxX,x);}
            if(n==0)return;if(at3){goalside3+=gs/(double)n;depth3+=maxX-minX;}else{goalside6+=gs/(double)n;depth6+=maxX-minX;}
        }
        void SetPiece(MatchState m)
        {
            int side=m.restartSide;int dir=direction(side);var b=m.ball;
            if(m.phase=="corner"){corners++;foreach(var a in m.actors){if(a.sentOff||a.slot==0)continue;bool box=Math.Abs(a.position.x*dir)>36&&Math.Abs(a.position.z)<20.15f&&a.position.x*dir>0;if(!box)continue;if(a.side==side){cornerAttBox++;}else cornerDefBox++;}}
            else if(m.phase=="free-kick"){freeKicks++;int w=m.restartWall?.Count??0;wallPlayers+=w;if(w>0)wallKicks++;}
            else{throwIns++;foreach(var a in m.actors){if(a.sentOff||a.side!=side||a.slot==0||a.id==m.restartTaker)continue;if(Point.Distance(a.position,b.position)>25)continue;throwOptions++;float nd=99;foreach(var o in m.actors)if(!o.sentOff&&o.side!=side&&o.slot>0)nd=Math.Min(nd,Point.Distance(o.position,a.position));if(nd>3)throwFree++;}}
        }
    }

    public static class ShapeReport
    {
        static readonly CultureInfo F=CultureInfo.GetCultureInfo("fr-FR");
        public static string Format(ShapeObserver[] o,string title)
        {
            int n=o.Length;var sb=new StringBuilder();string f(double v)=>v.ToString("0.0",F);string f2(double v)=>v.ToString("0.00",F);
            sb.AppendLine($"Cohérence tactique : {title}, {n} matchs. Observateur passif. Positions en m depuis la ligne de but de l'équipe (0 à 105).");
            sb.AppendLine("| Indicateur | Avec ballon | Sans ballon |\n|---|---:|---:|");
            double T(int s)=>o.Sum(x=>x.ticks[s]);
            string[] names={"Ligne défensive (x moyen)","Ligne médiane (x moyen)","Ligne offensive (x moyen)"};
            for(int l=0;l<3;l++)sb.AppendLine($"| {names[l]} | {f(o.Sum(x=>x.lineSum[0][l])/T(0))} | {f(o.Sum(x=>x.lineSum[1][l])/T(1))} |");
            sb.AppendLine($"| Distance défense-milieu | {f(o.Sum(x=>x.gapDM[0])/T(0))} | {f(o.Sum(x=>x.gapDM[1])/T(1))} |");
            sb.AppendLine($"| Distance milieu-attaque | {f(o.Sum(x=>x.gapMA[0])/T(0))} | {f(o.Sum(x=>x.gapMA[1])/T(1))} |");
            sb.AppendLine($"| Profondeur de l'équipe (joueurs de champ) | {f(o.Sum(x=>x.depthSum[0])/T(0))} | {f(o.Sum(x=>x.depthSum[1])/T(1))} |");
            sb.AppendLine($"| Largeur de l'équipe | {f(o.Sum(x=>x.widthSum[0])/T(0))} | {f(o.Sum(x=>x.widthSum[1])/T(1))} |");
            sb.AppendLine($"| Écart moyen au poste de base (m) | {f(o.Sum(x=>x.fidelity[0])/Math.Max(1,o.Sum(x=>x.fidelityN[0])))} | {f(o.Sum(x=>x.fidelity[1])/Math.Max(1,o.Sum(x=>x.fidelityN[1])))} |");
            sb.AppendLine($"| Joueurs à plus de 20 m de leur poste (% des joueurs-ticks) | {f(100.0*o.Sum(x=>x.outPos[0])/Math.Max(1,o.Sum(x=>x.fidelityN[0])))} | {f(100.0*o.Sum(x=>x.outPos[1])/Math.Max(1,o.Sum(x=>x.fidelityN[1])))} |");
            double pt=o.Sum(x=>x.pressTicks);
            sb.AppendLine($"\nPressing (adversaires à moins de 12 m du porteur) : presseurs {f2(o.Sum(x=>x.pressers)/pt)}, couvreurs {f2(o.Sum(x=>x.coverers)/pt)}, aucun presseur {f(100*o.Sum(x=>x.pressZero)/pt)} % des ticks, trois presseurs ou plus {f2(100*o.Sum(x=>x.pressThree)/pt)} %.");
            sb.AppendLine($"Porteur dans le dernier tiers adverse : aucun presseur {f(100.0*o.Sum(x=>x.dangerZero)/Math.Max(1,o.Sum(x=>x.dangerTicks)))} % des ticks.");
            double L=Math.Max(1,o.Sum(x=>x.losses));
            sb.AppendLine($"Repli après perte ({f(L/n)} pertes par match) : part des joueurs de champ derrière le ballon à 3 s {f(100*o.Sum(x=>x.goalside3)/L)} %, à 6 s {f(100*o.Sum(x=>x.goalside6)/L)} % ; profondeur de l'équipe à 3 s {f(o.Sum(x=>x.depth3)/L)} m, à 6 s {f(o.Sum(x=>x.depth6)/L)} m.");
            sb.AppendLine($"Pertes de balle par match : {f(o.Sum(x=>x.lossesTotal)/(double)n)} dont dans son propre tiers {f(o.Sum(x=>x.lossOwnThird)/(double)n)} et dans le dernier tiers adverse {f(o.Sum(x=>x.lossFinalThird)/(double)n)}.");
            double C=Math.Max(1,o.Sum(x=>x.corners)),FK=Math.Max(1,o.Sum(x=>x.freeKicks)),TI=Math.Max(1,o.Sum(x=>x.throwIns));
            sb.AppendLine($"Corners ({f(C/n)} par match) : attaquants dans la surface {f2(o.Sum(x=>x.cornerAttBox)/C)}, défenseurs {f2(o.Sum(x=>x.cornerDefBox)/C)}. Coups francs ({f(FK/n)}) : coups francs avec mur {f(100*o.Sum(x=>x.wallKicks)/FK)} %, mur moyen {f2(o.Sum(x=>x.wallPlayers)/Math.Max(1.0,o.Sum(x=>x.wallKicks)))} joueurs. Touches ({f(TI/n)}) : partenaires à moins de 25 m {f2(o.Sum(x=>x.throwOptions)/TI)}, dont démarqués {f2(o.Sum(x=>x.throwFree)/TI)}.");
            sb.AppendLine("Après 60 min, selon le score (ligne défensive, position moyenne du ballon, mentalité) :");
            string[] st={"mène","égalité","mené"};for(int s=0;s<3;s++){double tk=Math.Max(1,o.Sum(x=>x.adaptTicks[s]));sb.AppendLine($"  {st[s]} : ligne {f(o.Sum(x=>x.adaptLine[s])/tk)} m, ballon {f(o.Sum(x=>x.adaptBall[s])/tk)} m, mentalité {f2(o.Sum(x=>x.adaptMentality[s])/tk)} ({f(o.Sum(x=>x.adaptTicks[s])/10.0/n)} s par match)");}
            sb.AppendLine("Même équipe, écart après 60 min par rapport à ses 60 premières minutes :");
            for(int q=0;q<3;q++){double dl=0,db=0,w=0;foreach(var x in o)for(int sd=0;sd<2;sd++){if(x.preN[sd]==0||x.postN[sd,q]==0)continue;double k=x.postN[sd,q];dl+=k*(x.postSum[sd,q,0]/k-x.preSum[sd,0]/x.preN[sd]);db+=k*(x.postSum[sd,q,1]/k-x.preSum[sd,1]/x.preN[sd]);w+=k;}
                sb.AppendLine($"  {st[q]} : ligne défensive {f(dl/Math.Max(1,w))} m, ballon {f(db/Math.Max(1,w))} m");}
            double sh=Math.Max(1,o.Sum(x=>x.shots)),ps=Math.Max(1,o.Sum(x=>x.passes));
            sb.AppendLine($"Choix : tirs de plus de 25 m {f(100*o.Sum(x=>x.longShots)/sh)} % des tirs ; passes vers l'arrière (plus de 3 m) {f(100*o.Sum(x=>x.backPasses)/ps)} % des passes.");
            return sb.ToString();
        }
    }
}

static partial class P
{
    static void AuditShape(string[] a)
    {
        ApplyTune();
        int n=a.Length>0?int.Parse(a[0]):100;uint seed0=a.Length>1?uint.Parse(a[1]):1;string title=a.Length>2?a[2]:"mesure";string formation=a.Length>3?a[3]:null;
        var db=JsonSerializer.Deserialize<Database>(File.ReadAllText(FindDatabase()),new JsonSerializerOptions{IncludeFields=true});db.Find(db.players[0].id);
        var leagues=db.leagues.Where(l=>!l.scoutingOnly&&l.tier==1).Select(l=>l.id).ToHashSet();
        var clubs=db.clubs.Where(c=>c.playable&&!c.reserve&&leagues.Contains(c.league)).ToArray();
        var rng=new Random((int)seed0);var pairs=new List<(string,string,uint)>();
        while(pairs.Count<n){var h=clubs[rng.Next(clubs.Length)];var cands=clubs.Where(c=>c.league==h.league&&c.id!=h.id).ToArray();if(cands.Length==0)continue;var w=cands[rng.Next(cands.Length)];pairs.Add((h.id,w.id,(uint)rng.Next()));}
        var obs=new Touchline.Analysis.ShapeObserver[n];var stats=new MatchStats[n];
        Parallel.For(0,n,new ParallelOptions{MaxDegreeOfParallelism=Environment.ProcessorCount},i=>{
            stats[i]=Play(db,pairs[i].Item1,pairs[i].Item2,pairs[i].Item3,configure:t=>{if(formation!=null)t.SetFormation(formation);},prepare:x=>obs[i]=new Touchline.Analysis.ShapeObserver(x),sample:m=>obs[i].Sample(m));
        });
        var ok=Enumerable.Range(0,n).Where(i=>!stats[i].error).Select(i=>obs[i]).ToArray();
        Console.Write(Touchline.Analysis.ShapeReport.Format(ok,title+(formation!=null?" (domicile "+formation+")":"")));
    }
}
