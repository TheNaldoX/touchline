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
        // Duree d'image qui depend du cran (rendu limitant) : perStep[cran] ms.
        static int Run(QualityGovernor g,float[] perStep,float seconds,int baseFps=60)
        {
            int changes=0;
            for(float t=0;t<seconds;){float ms=perStep[g.Step],dt=ms/1000f;t+=dt;var step=QualitySteps.At(g.Step,baseFps);if(g.Observe(ms,1000f/step.fps,dt))changes++;}
            return changes;
        }
        [Test] public void SlowFramesClimbOneStepAtATimeUntilThirtyFps()
        {
            // Le rendu limite : chaque cran accelere, sans atteindre 60 i/s. Montee cran par cran, une comparaison a pleine qualite, puis 30 i/s.
            var g=new QualityGovernor();int changes=Run(g,new[]{60f,56f,50f,44f,38f,36f},180);
            Assert.AreEqual(QualitySteps.Max,g.Step);Assert.AreEqual(QualitySteps.Max+2,changes);Assert.IsFalse(g.Locked);
            Assert.AreEqual(30,QualitySteps.At(g.Step,60).fps);
        }
        [Test] public void UselessDegradationIsRolledBack()
        {
            // Le rendu ne limite pas (100 ms quel que soit le cran) : la qualite revient entiere et n'est plus degradee.
            var g=new QualityGovernor();Run(g,100f,180);
            Assert.AreEqual(0,g.Step);Assert.IsTrue(g.Locked);Assert.IsFalse(g.Probing);
            int before=g.Changes;Run(g,100f,120);Assert.AreEqual(0,g.Step);Assert.AreEqual(before,g.Changes);
            g.Reset();Assert.IsFalse(g.Locked);
        }
        [Test] public void SavedStepIsJudgedToo()
        {
            // Cran 3 garde d'une session precedente, images toujours a 10 i/s : meme verdict.
            var g=new QualityGovernor();g.Reset(3);Run(g,100f,120);
            Assert.AreEqual(0,g.Step);Assert.IsTrue(g.Locked);
        }
        [Test] public void GainJustUnderThresholdIsUseless()
        {
            var g=new QualityGovernor();Run(g,new[]{100f,98f,95f,92f,85f,85f},180); // 15 % gagnes : sous MinimumGain
            Assert.AreEqual(0,g.Step);Assert.IsTrue(g.Locked);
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
