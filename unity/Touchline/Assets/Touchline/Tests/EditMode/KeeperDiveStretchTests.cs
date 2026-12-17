using NUnit.Framework;

namespace Touchline.Tests
{
    public sealed class KeeperDiveStretchTests
    {
        [Test] public void StretchPeaksBeforeTheCatchAndEndsAtZero()
        {
            Assert.That(KeeperDiveStretch.Degrees(KeeperDiveStretch.StretchPeak).x,Is.EqualTo(KeeperDiveStretch.StretchDegrees).Within(1e-4));
            Assert.That(KeeperDiveStretch.Degrees(0).x,Is.EqualTo(0));
            Assert.That(KeeperDiveStretch.Degrees(1).x,Is.EqualTo(0));
            Assert.That(KeeperDiveStretch.Degrees(.99f).x,Is.LessThan(.5f));
        }
        [Test] public void CatchCushionsForwardOnlyAfterItStarts()
        {
            Assert.That(KeeperDiveStretch.Degrees(.4f).y,Is.EqualTo(0));
            Assert.That(KeeperDiveStretch.Degrees(.78f).y,Is.LessThan(-1));
        }
        [Test] public void IsContinuousThroughTheDive()
        {
            var previous=KeeperDiveStretch.Degrees(.001f);
            for(float p=.01f;p<.999f;p+=.01f){var v=KeeperDiveStretch.Degrees(p);Assert.That((v-previous).magnitude,Is.LessThan(.9f));previous=v;}
        }
    }
}
