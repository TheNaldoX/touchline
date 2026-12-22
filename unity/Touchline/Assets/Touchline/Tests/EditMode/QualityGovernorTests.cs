using NUnit.Framework;
using Touchline.Core;

namespace Touchline.Tests
{
    // Logique pure du gouverneur de qualite et des statistiques de fluidite (sans Unity).
    public sealed class QualityGovernorTests
    {
        static int Run(QualityGovernor g,float frameMs,float seconds,int baseFps=60)
        {
            int changes=0;float dt=frameMs/1000f;
            for(float t=0;t<seconds;t+=dt){var step=QualitySteps.At(g.Step,baseFps);if(g.Observe(frameMs,1000f/step.fps,dt))changes++;}
            return changes;
        }
        [Test] public void FastFramesNeverDegrade(){var g=new QualityGovernor();Assert.AreEqual(0,Run(g,16.7f,60));Assert.AreEqual(0,g.Step);}
        [Test] public void SlowFramesClimbOneStepAtATimeUntilThirtyFps()
        {
            var g=new QualityGovernor();int changes=Run(g,40f,120);
            Assert.AreEqual(QualitySteps.Max,g.Step);Assert.AreEqual(QualitySteps.Max,changes);
            Assert.AreEqual(30,QualitySteps.At(g.Step,60).fps);
        }
        [Test] public void ThirtyFpsStepHoldsWhenFramesAreStableAtThirty(){var g=new QualityGovernor();g.Reset(QualitySteps.Max);Assert.AreEqual(0,Run(g,33.3f,120));Assert.AreEqual(QualitySteps.Max,g.Step);}
        [Test] public void LongHeadroomRestoresQuality(){var g=new QualityGovernor();g.Reset(2);Assert.AreEqual(2,Run(g,8f,120));Assert.AreEqual(0,g.Step);}
        [Test] public void IsolatedHitchDoesNotChangeStep(){var g=new QualityGovernor();Run(g,16.7f,10);g.Observe(100,16.7f,.1f);Run(g,16.7f,20);Assert.AreEqual(0,g.Step);}
        [Test] public void StepsAreMonotonicallyCheaper()
        {
            var prev=QualitySteps.At(0,60);
            for(int i=1;i<=QualitySteps.Max;i++){var s=QualitySteps.At(i,60);
                Assert.LessOrEqual(s.scaleFactor,prev.scaleFactor);Assert.LessOrEqual(s.msaaMax,prev.msaaMax);Assert.LessOrEqual(s.shadowDistanceFactor,prev.shadowDistanceFactor);Assert.GreaterOrEqual(s.farPlayerStride,prev.farPlayerStride);Assert.LessOrEqual(s.fps,prev.fps);prev=s;}
        }
        [Test] public void FrameStatisticsReportLowOnePercent()
        {
            var ms=new float[200];for(int i=0;i<200;i++)ms[i]=10;ms[7]=100;ms[90]=100;
            var r=FrameStatistics.Of(ms,200);
            Assert.AreEqual(200,r.count);Assert.AreEqual(100,r.worstMs,1e-3f);Assert.AreEqual(10,r.lowOnePercentFps,.5f);Assert.AreEqual(1000f/((10*198f+200f)/200f),r.fps,.01f);
            Assert.AreEqual(0,FrameStatistics.Of(null,0).count);
        }
    }
}
