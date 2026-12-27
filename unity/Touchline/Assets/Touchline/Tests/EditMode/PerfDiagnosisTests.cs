using NUnit.Framework;
using Touchline.Core;

namespace Touchline.Tests
{
    public class PerfDiagnosisTests
    {
        static readonly string[] Names={"simulation","poses","camera","atmosphere","noms+ui"};
        [Test] public void AFrameNearTheTargetIsSmooth()=>Assert.AreEqual("fluide",PerfDiagnosis.Verdict(18,12,3,9,new float[]{1,4,1,1,1},Names,60,0,false));
        [Test] public void GpuBoundFramesNameTheGpu()=>StringAssert.StartsWith("GPU limitant",PerfDiagnosis.Verdict(100,20,10,85,new float[]{1,6,1,1,1},Names,60,0,false));
        [Test] public void MainThreadBoundFramesNameTheHeaviestSection()=>StringAssert.Contains("« poses »",PerfDiagnosis.Verdict(100,90,10,20,new float[]{2,60,3,2,4},Names,60,0,false));
        [Test] public void MainThreadTimeOutsideTheMatchSectionsIsSaidSo()=>StringAssert.Contains("hors des postes",PerfDiagnosis.Verdict(100,90,10,20,new float[]{2,8,3,2,4},Names,60,0,false));
        [Test] public void RenderThreadBoundFramesNameIt()=>StringAssert.StartsWith("fil de rendu",PerfDiagnosis.Verdict(100,20,80,20,new float[]{1,6,1,1,1},Names,60,0,false));
        [Test] public void IdleProcessorsPointToThePacing()=>StringAssert.Contains("cadence imposee",PerfDiagnosis.Verdict(100,12,6,9,new float[]{1,6,1,1,1},Names,60,0,false));
        [Test] public void ThermalThrottlingAndPowerSavingAreReported()
        {
            StringAssert.Contains("surchauffe",PerfDiagnosis.Verdict(100,12,6,9,new float[]{1,6,1,1,1},Names,60,PerfDiagnosis.ThermalSevere,false));
            StringAssert.Contains("economie d'energie",PerfDiagnosis.Verdict(100,12,6,9,new float[]{1,6,1,1,1},Names,60,0,true));
        }
        [Test] public void MissingTimingsAreNotGuessed()=>StringAssert.StartsWith("cause non lisible",PerfDiagnosis.Verdict(100,0,0,0,null,Names,60,-1,false));
    }
}
