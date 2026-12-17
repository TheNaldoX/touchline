using NUnit.Framework;

namespace Touchline.Tests
{
    public sealed class BenchWarmupTests
    {
        [Test] public void SubstitutesStayOutsideThePitchAndWithinTheirRun()
        {
            for(int i=0;i<3;i++)for(float t=0;t<60;t+=.1f){var p=BenchWarmup.Position(t,i);
                Assert.That(p.z,Is.GreaterThan(35));Assert.That(System.Math.Abs(p.x-BenchWarmup.CentreX),Is.LessThanOrEqualTo(BenchWarmup.Amplitude+1e-3));}
        }
        [Test] public void SpeedStaysABriskJog()
        {
            for(int i=0;i<3;i++)for(float t=0;t<30;t+=.05f){var a=BenchWarmup.Position(t,i);var b=BenchWarmup.Position(t+.05f,i);Assert.That((b-a).Length/.05f,Is.LessThan(5.4f));}
        }
        [Test] public void SubstitutesAreOutOfPhase()
        {
            Assert.That(BenchWarmup.Position(2,0).x,Is.Not.EqualTo(BenchWarmup.Position(2,1).x).Within(.5f));
        }
    }
}
