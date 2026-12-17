using NUnit.Framework;
using Touchline.Core;
namespace Touchline.Tests
{
    public sealed class KeeperLoadTests
    {
        static KeeperReadinessSample Shot(float elapsed,float duration,Point end)
        {
            var keeper=new Actor{id="keeper",slot=0,side=0,position=new Point(-48,0),previous=new Point(-48,0),fitness=100};
            var owner=new Actor{id="owner",slot=9,side=1,position=new Point(-36,0)};var start=owner.position;
            var state=new MatchState{clock=100,restart=0,phase="play",actors=new[]{keeper,owner},ball=new BallState{side=1,position=start,previous=start,start=start,end=end,kind="shot",elapsed=elapsed,duration=duration}};
            return KeeperReadiness.Evaluate(state,keeper,1);
        }
        [Test] public void LoadRampsContinuouslyFromZeroToOneBeforeArrival()
        {
            Assert.That(KeeperReadiness.LoadFor(KeeperReadiness.LoadWindowSeconds+.2f),Is.EqualTo(0));
            Assert.That(KeeperReadiness.LoadFor(0),Is.EqualTo(1).Within(1e-6));
            float previous=0;
            for(int i=0;i<=60;i++){float v=KeeperReadiness.LoadFor(KeeperReadiness.LoadWindowSeconds*(1-i/60f));Assert.That(v,Is.GreaterThanOrEqualTo(previous));Assert.That(v-previous,Is.LessThan(.06f));previous=v;}
        }
        [Test] public void ShotTowardKeeperLoadsAndCarriesAimWhileAwayShotDoesNot()
        {
            var near=Shot(.5f,.6f,new Point(-53,2));
            Assert.That(near.load,Is.GreaterThan(.9f));Assert.That(near.aim.z,Is.EqualTo(2));
            Assert.That(Shot(0,1.5f,new Point(-53,2)).load,Is.EqualTo(0));
            Assert.That(Shot(.5f,.6f,new Point(40,0)).load,Is.EqualTo(0));
        }
        [Test] public void SameComparesLoadAndAim()
        {
            var a=new KeeperReadinessSample{active=true,weight=.5f,load=.5f,aim=new Point(-53,1)};var b=a;
            Assert.That(a.Same(b),Is.True);b.load=.6f;Assert.That(a.Same(b),Is.False);b=a;b.aim=new Point(-53,2);Assert.That(a.Same(b),Is.False);
        }
    }
}
