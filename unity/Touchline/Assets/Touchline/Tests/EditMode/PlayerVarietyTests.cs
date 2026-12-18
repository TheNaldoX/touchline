using NUnit.Framework;

namespace Touchline.Tests
{
    public sealed class PlayerVarietyTests
    {
        [Test] public void IsDeterministicAndBounded()
        {
            for(int i=1;i<2000;i++){
                Assert.That(PlayerVariety.PostureDegrees(i),Is.EqualTo(PlayerVariety.PostureDegrees(i)));
                Assert.That(System.Math.Abs(PlayerVariety.PostureDegrees(i)),Is.LessThanOrEqualTo(PlayerVariety.PostureRangeDegrees+1e-4f));
                Assert.That(System.Math.Abs(PlayerVariety.SideDegrees(i)),Is.LessThanOrEqualTo(PlayerVariety.SideRangeDegrees+1e-4f));
            }
        }
        [Test] public void DifferentPlayersLookDifferent()
        {
            var seen=new System.Collections.Generic.HashSet<int>();for(int i=1;i<=22;i++)seen.Add((int)(PlayerVariety.PostureDegrees(i)*100));
            Assert.That(seen.Count,Is.GreaterThan(15));
        }
        [Test] public void AveragesNearZero()
        {
            float sum=0;for(int i=1;i<=5000;i++)sum+=PlayerVariety.PostureDegrees(i);Assert.That(System.Math.Abs(sum/5000),Is.LessThan(.15f));
        }
    }
}
