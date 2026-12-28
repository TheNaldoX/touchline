using System.Linq;
using NUnit.Framework;
using Touchline.Core;

namespace Touchline.Tests
{
    // Chorégraphies de présentation (Core/Original/MatchCeremonies) : sortie du tunnel, célébration, fin de match.
    public sealed class MatchCeremoniesTests
    {
        [TestCase(1)][TestCase(-1)]
        public void WalkoutLeavesTheTunnelInFileAndLinesUpWithoutOverlap(int homeSign)
        {
            float last=TunnelWalkout.LastArrival(homeSign);Assert.Less(last,60,"marche raisonnable");
            for(int side=0;side<2;side++)for(int k=0;k<TunnelWalkout.Players;k++){
                var first=TunnelWalkout.Pose(side,k,homeSign,0);
                Assert.GreaterOrEqual(first.position.z,TunnelWalkout.TunnelMouthZ-.01f,"départ dans le tunnel");
                Assert.Less(System.Math.Abs(first.position.x),1f,"dans la largeur du tunnel");
                var end=TunnelWalkout.Pose(side,k,homeSign,last+1);
                Assert.IsFalse(end.moving);Assert.AreEqual(0,end.angle,1e-4f,"face à la tribune principale");
                Assert.AreEqual(side==0?homeSign:-homeSign,System.Math.Sign(end.position.x),"recevants du côté de leur moitié");
            }
            // À chaque instant, deux joueurs visibles ne se chevauchent pas (épaules : 0,5 m).
            for(float t=0;t<=last+1;t+=.25f){
                var poses=Enumerable.Range(0,22).Select(i=>TunnelWalkout.Pose(i/11,i%11,homeSign,t)).Where(p=>!p.hidden).ToArray();
                for(int a=0;a<poses.Length;a++)for(int b=a+1;b<poses.Length;b++)
                    Assert.Greater(Point.Distance(poses[a].position,poses[b].position),.5f,"chevauchement à t="+t);
            }
        }
        [Test] public void WalkoutMovesContinuously()
        {
            for(int k=0;k<TunnelWalkout.Players;k++)for(float t=0;t<50;t+=.1f){
                float step=Point.Distance(TunnelWalkout.Pose(0,k,1,t).position,TunnelWalkout.Pose(0,k,1,t+.1f).position);
                Assert.LessOrEqual(step,TunnelWalkout.WalkSpeed*.1f+1e-3f,"pas de saut");
            }
        }
        static (Point[] p,float[] a,int[] s,bool[] k) Match()
        {
            var p=new Point[22];var a=new float[22];var s=new int[22];var k=new bool[22];
            for(int i=0;i<22;i++){s[i]=i/11;k[i]=i%11==0;p[i]=new Point((s[i]==0?1:-1)*(5+(i%11)*4),((i*7)%11-5)*4);}
            p[0]=new Point(-50,0);p[11]=new Point(50,0);p[10]=new Point(40,6);p[9]=new Point(38,-4);
            return (p,a,s,k);
        }
        [Test] public void ScorerRunsToTheCornerAndTeammatesSurroundHim()
        {
            var m=Match();var c=new GoalCelebration(m.p,m.a,m.s,m.k,10,1);
            Assert.AreEqual(new Point(52.5f-GoalCelebration.CornerInset,34-GoalCelebration.CornerInset).x,c.Corner.x,1e-4f);
            var end=c.Pose(10,c.Length);Assert.Less(Point.Distance(end.position,c.Corner),.01f,"buteur au poteau de corner");
            Assert.AreEqual(CeremonyGesture.Celebrate,end.gesture);
            int joined=0;for(int i=0;i<11;i++){
                var pose=c.Pose(i,c.Length);
                if(c.Joins(i)){joined++;Assert.AreEqual(GoalCelebration.Ring,Point.Distance(pose.position,c.Corner),.05f,"autour du buteur");Assert.IsFalse(pose.moving,"arrivé avant la fin");
                    Assert.Less(pose.position.z,34f,"jamais dans les panneaux");}
                if(i==0)Assert.Less(Point.Distance(pose.position,m.p[0]),.01f,"gardien immobile");
            }
            Assert.AreEqual(GoalCelebration.Joiners,joined);
            for(int i=11;i<22;i++)Assert.Less(Point.Distance(c.Pose(i,c.Length).position,m.p[i]),.01f,"adversaires immobiles");
            Assert.LessOrEqual(c.Length,c.RunEnd+GoalCelebration.MaxAfterRun+1e-4f);
        }
        [Test] public void OwnGoalIsCelebratedByNearestAttackerNotByCulprit()
        {
            var actors=new Actor[22];
            for(int i=0;i<22;i++)actors[i]=new Actor{id="p"+i,side=i/11,slot=i%11,position=new Point(-30+i,-20+i)};
            actors[0].position=new Point(52,.5f);            // gardien de goal.side, le plus proche : exclu
            actors[3].position=new Point(50,1);              // joueur de goal.side le plus proche hors gardien
            actors[13].position=new Point(51,0);             // fautif (camp 1) : ne fête pas
            var goal=new MatchEvent{kind="goal",side=0,player="p13",position=new Point(52,0),text="BUT ! Le ballon est dévié dans son propre but."};
            Assert.AreEqual(3,GoalCelebration.CelebrantFor(actors,goal));
        }
        [Test] public void OrdinaryGoalIsCelebratedByItsScorerAndSentOffScorerGetsNoCeremony()
        {
            var actors=new Actor[22];
            for(int i=0;i<22;i++)actors[i]=new Actor{id="p"+i,side=i/11,slot=i%11,position=new Point(i,i)};
            var goal=new MatchEvent{kind="goal",side=1,player="p14",position=new Point(0,0)};
            Assert.AreEqual(14,GoalCelebration.CelebrantFor(actors,goal));
            actors[14].sentOff=true;
            Assert.AreEqual(-1,GoalCelebration.CelebrantFor(actors,goal));
        }
        [Test] public void DisplayedCelebrationPlayersNeitherOverlapNorStandAgainstTheCamera()
        {
            var m=Match();var c=new GoalCelebration(m.p,m.a,m.s,m.k,10,1);
            for(float t=0;t<=c.Length;t+=.1f){
                var p=c.Positions(t);var camera=c.CameraGround(t);
                for(int i=0;i<p.Length;i++){
                    if(i!=10)Assert.GreaterOrEqual(Point.Distance(p[i],camera),GoalCelebration.CameraClear-.8f,"joueur "+i+" collé à la caméra à "+t);
                    if(t<c.RunEnd+2)continue;
                    for(int j=i+1;j<p.Length;j++)Assert.GreaterOrEqual(Point.Distance(p[i],p[j]),GoalCelebration.MinSpacing-.2f,i+"/"+j+" à "+t);
                }
            }
        }
        [Test] public void EveryPlayerShakesAnOpponentsHandThenApplauds()
        {
            var m=Match();var present=Enumerable.Repeat(true,22).ToArray();var f=new FinalWhistle(m.p,m.a,m.s,present);
            Assert.GreaterOrEqual(f.Featured,0);
            for(int i=0;i<22;i++){
                int j=f.Partner(i);Assert.GreaterOrEqual(j,0);Assert.AreEqual(i,f.Partner(j));Assert.AreNotEqual(m.s[i],m.s[j],"adversaire");
                var shake=f.Pose(i,f.Arrival(i)+.5f);Assert.AreEqual(CeremonyGesture.Handshake,shake.gesture);
                Assert.AreEqual(2*FinalWhistle.HandGap,Point.Distance(shake.position,f.Pose(j,f.Arrival(i)+.5f).position),.01f,"face à face");
                var after=f.Pose(i,f.LastHandshakeEnd+FinalWhistle.TurnToCrowd+.1f);Assert.AreEqual(CeremonyGesture.Applause,after.gesture);Assert.AreEqual(0,after.angle,1e-3f,"vers la tribune");
            }
        }
    }
}
