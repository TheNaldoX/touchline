using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Touchline.Tests
{
    // Rendu réaliste (feat/graphismes) : variation du public, détail de pelouse, étalonnage ACES.
    public sealed class RealisticLookTests
    {
        [Test] public void SupportersReadVariedJitterTexelsWithoutExtraMaterials()
        {
            var mesh=StadiumAtmosphere.CrowdWithBenches("176","160",1,out var rig);
            try{
                Assert.AreEqual(StadiumAtmosphere.MaterialCount,mesh.subMeshCount);
                var uv=mesh.uv;Assert.AreEqual(mesh.vertexCount,uv.Length);
                var texels=uv.Select(u=>Mathf.FloorToInt(u.x*StadiumAtmosphere.JitterTexels)).Distinct().ToList();
                Assert.Greater(texels.Count,StadiumAtmosphere.JitterTexels/2,"assez de teintes différentes");
                Assert.IsFalse(texels.Contains(0),"le texel neutre reste aux drapeaux");
            }finally{Object.DestroyImmediate(mesh);}
        }
        [Test] public void JitterKeepsAverageBrightnessAndNeutralTexel()
        {
            foreach(bool hue in new[]{false,true}){
                float mean=StadiumAtmosphere.JitterMean(hue);Assert.That(mean,Is.InRange(.4f,1f));
                var neutral=StadiumAtmosphere.Jitter(0,hue);Assert.AreEqual(mean,neutral.r,1e-4f);Assert.AreEqual(neutral.r,neutral.b,1e-4f);
                for(int i=1;i<StadiumAtmosphere.JitterTexels;i++){var c=StadiumAtmosphere.Jitter(i,hue);Assert.LessOrEqual(c.maxColorComponent,1f);if(!hue)Assert.AreEqual(c.r,c.g,1e-5f);}
            }
        }
        [Test] public void TurfDetailIsNeutralOnAverageAndSeamless()
        {
            float sum=0;int n=0;
            for(int y=0;y<PitchTurf.Size;y+=4)for(int x=0;x<PitchTurf.Size;x+=4){sum+=Mathf.Lerp(PitchTurf.DetailMin,PitchTurf.DetailMax,PitchTurf.DetailHeight(x,y));n++;}
            Assert.AreEqual(1f,sum/n,.06f,"l'albédo de détail ne doit ni assombrir ni éclaircir la pelouse");
            Assert.AreEqual(PitchTurf.DetailHeight(0,5),PitchTurf.DetailHeight(PitchTurf.Size,5),1e-5f);
            var mesh=PitchTurf.Surface(false);
            try{Assert.AreEqual(mesh.vertexCount,mesh.tangents.Length);foreach(var t in mesh.tangents)Assert.Greater(new Vector3(t.x,t.y,t.z).sqrMagnitude,.9f);}
            finally{Object.DestroyImmediate(mesh);}
        }
        [Test] public void GradeUsesAcesAndKeepsDepthOfFieldForHighQuality()
        {
            foreach(bool night in new[]{false,true}){
                var profile=BroadcastGrade.Profile(night);
                try{
                    Assert.IsTrue(profile.TryGet<Tonemapping>(out var tone));Assert.AreEqual(TonemappingMode.ACES,tone.mode.value);
                    Assert.IsTrue(profile.TryGet<DepthOfField>(out var dof));Assert.IsFalse(dof.active,"profondeur de champ seulement en qualité haute");
                    Assert.AreEqual(night,profile.TryGet<Bloom>(out _));
                }finally{Object.DestroyImmediate(profile);}
            }
        }
    }
}
