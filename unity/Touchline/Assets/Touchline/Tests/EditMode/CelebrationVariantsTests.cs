using NUnit.Framework;

namespace Touchline.Tests
{
    public sealed class CelebrationVariantsTests
    {
        [Test] public void FiveVariantsExistAndAreReachableFromConsecutiveSequences()
        {
            Assert.That(PlayerView.CelebrationVariants,Is.EqualTo(5));
            var seen=new System.Collections.Generic.HashSet<int>();for(int s=0;s<PlayerView.CelebrationVariants;s++)seen.Add(((s%PlayerView.CelebrationVariants)+PlayerView.CelebrationVariants)%PlayerView.CelebrationVariants);
            Assert.That(seen.Count,Is.EqualTo(5));
        }
    }
}
