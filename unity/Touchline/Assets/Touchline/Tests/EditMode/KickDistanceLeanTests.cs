using NUnit.Framework;

namespace Touchline.Tests
{
    public sealed class KickDistanceLeanTests
    {
        [Test] public void ShortPassLeansForwardAndLongBallLeansBack()
        {
            Assert.That(KickDistanceLean.Degrees(5,.25f),Is.GreaterThan(3));
            Assert.That(KickDistanceLean.Degrees(35,.25f),Is.LessThan(-5));
        }
        [Test] public void EnvelopeStartsAndEndsAtZero()
        {
            Assert.That(KickDistanceLean.Degrees(20,0),Is.EqualTo(0).Within(1e-5));
            Assert.That(KickDistanceLean.Degrees(20,KickDistanceLean.GestureSeconds),Is.EqualTo(0).Within(1e-4));
            Assert.That(KickDistanceLean.Degrees(20,2),Is.EqualTo(0));
        }
        [Test] public void LeanChangesContinuouslyWithDistance()
        {
            float previous=KickDistanceLean.Degrees(0,.25f);
            for(float d=0;d<=40;d+=.5f){float v=KickDistanceLean.Degrees(d,.25f);Assert.That(System.Math.Abs(v-previous),Is.LessThan(.6f));previous=v;}
        }
    }
}
