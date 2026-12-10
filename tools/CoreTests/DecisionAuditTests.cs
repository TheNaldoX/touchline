using NUnit.Framework;
using Touchline.Core;
using Touchline.Analysis;

namespace Touchline.Tests
{
    public class DecisionAuditTests
    {
        static Actor A(string id,int side,int slot,float x,float z)=>new Actor{id=id,side=side,slot=slot,position=new Point(x,z)};
        static int Dir(int side)=>side==0?1:-1;
        [Test] public void FreeBackwardPassIsCounted()
        {
            // Le passeur à (0,0) sans pression joue en arrière vers un coéquipier marqué alors qu'un autre est libre à 15 m devant.
            var m=new MatchState{phase="play",actors=new[]{A("p",0,5,0,0),A("back",0,3,-12,0),A("free",0,9,15,5),A("opp",1,4,-12,1)},
                ball=new BallState{kind="pass",from="p",start=new Point(0,0),end=new Point(-12,0),duration=1,elapsed=.1f,side=0}};
            var o=new DecisionAuditObserver(Dir);o.Sample(m);
            Assert.AreEqual(1,o.Counts[0]);
        }
        [Test] public void BackwardPassWithoutFreeForwardOptionIsNotCounted()
        {
            var m=new MatchState{phase="play",actors=new[]{A("p",0,5,0,0),A("back",0,3,-12,0),A("opp",1,4,-12,1)},
                ball=new BallState{kind="pass",from="p",start=new Point(0,0),end=new Point(-12,0),duration=1,elapsed=.1f,side=0}};
            var o=new DecisionAuditObserver(Dir);o.Sample(m);
            Assert.AreEqual(0,o.Counts[0]);
        }
        [Test] public void RunnerIsAnAttackerMovingTowardTheDefendersGoal()
        {
            var runner=new Actor{velocity=new Point(-6,0)};var still=new Actor{velocity=new Point(-1,0)};var away=new Actor{velocity=new Point(6,0)};
            Assert.IsTrue(MatchSimulation.IsRunner(runner,1));
            Assert.IsFalse(MatchSimulation.IsRunner(still,1));
            Assert.IsFalse(MatchSimulation.IsRunner(away,1));
        }
        [Test] public void MentalityShiftsTheBlockWithTheBallByTheDeclaredDepth()
        {
            var calm=new Tactic{mentality=.2f};var bold=new Tactic{mentality=.8f};
            float gap=bold.Position(5,true,0).x-calm.Position(5,true,0).x;
            Assert.AreEqual(.6f*Tactic.MentalityDepthShift,gap,.001f);
            Assert.LessOrEqual(Tactic.MentalityDepthShift,4f,"cost proportionate : l'avancée du bloc reste modeste");
        }
        [Test] public void ConstantsKeepTheCorrectionsBounded()
        {
            Assert.Greater(MatchSimulation.BackwardPassCost,0);
            Assert.GreaterOrEqual(MatchSimulation.CarryCrowdReactCount,2);
            Assert.LessOrEqual(MatchSimulation.RunnerPullExtra,.5f);
        }
    }
}
