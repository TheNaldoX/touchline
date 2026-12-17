using NUnit.Framework;

namespace Touchline.Tests
{
    public sealed class KeeperDistributionLeanTests
    {
        [Test] public void LoadsBackBeforeReleaseAndFollowsThroughAfter()
        {
            Assert.That(KeeperDistributionLean.Degrees(30,.4f,.44f),Is.LessThan(-2));
            Assert.That(KeeperDistributionLean.Degrees(30,.62f,.44f),Is.GreaterThan(-KeeperDistributionLean.MaxDegrees));
        }
        [Test] public void LongerThrowsLoadMore()
        {
            Assert.That(KeeperDistributionLean.Degrees(40,.3f,.44f),Is.LessThan(KeeperDistributionLean.Degrees(10,.3f,.44f)));
        }
        [Test] public void StartsAndEndsAtZeroAndIsContinuous()
        {
            Assert.That(KeeperDistributionLean.Degrees(20,0,.44f),Is.EqualTo(0).Within(1e-5));
            Assert.That(KeeperDistributionLean.Degrees(20,1,.44f),Is.EqualTo(0).Within(1e-4));
            float previous=0;for(float p=0;p<=1;p+=.01f){float v=KeeperDistributionLean.Degrees(20,p,.44f);Assert.That(System.Math.Abs(v-previous),Is.LessThan(.9f));previous=v;}
        }
    }
}
