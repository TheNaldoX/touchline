using NUnit.Framework;

namespace Touchline.Tests
{
    public sealed class KeeperShuffleTests
    {
        [Test] public void RollFollowsDirectionAndIsBounded()
        {
            Assert.That(KeeperShuffle.RollDegrees(1.1f),Is.EqualTo(KeeperShuffle.MaxRollDegrees/2).Within(1e-4));
            Assert.That(KeeperShuffle.RollDegrees(-9),Is.EqualTo(-KeeperShuffle.MaxRollDegrees));
            Assert.That(KeeperShuffle.RollDegrees(0),Is.EqualTo(0));
        }
        [Test] public void StanceWidensSymmetricallyAndNeverNegative()
        {
            Assert.That(KeeperShuffle.Widen(1.5f),Is.EqualTo(KeeperShuffle.Widen(-1.5f)));
            Assert.That(KeeperShuffle.Widen(0),Is.EqualTo(0));
            Assert.That(KeeperShuffle.Widen(10),Is.EqualTo(KeeperShuffle.MaxWiden).Within(1e-6));
        }
    }
}
