using NUnit.Framework;
using UnityEngine;

namespace Touchline.Tests
{
    // Rendu « retransmission » (feat/rendu-tv) : shaders pelouse/tissus branchés sur les matières de Resources,
    // caméra principale plus basse et focale plus longue qu'avant.
    public sealed class BroadcastLookTests
    {
        [TestCase("Rendering/TurfDetail","Touchline/BroadcastTurf")]
        [TestCase("Rendering/PlayerClothMaterial","Touchline/BroadcastCloth")]
        public void MaterialsUseBroadcastShaders(string material,string shader)
        {
            var m=Resources.Load<Material>(material);Assert.IsNotNull(m,material);
            Assert.AreEqual(shader,m.shader.name);Assert.IsTrue(m.shader.isSupported,shader+" doit compiler (sinon rendu rose)");
            Assert.IsFalse(UnityEditor.ShaderUtil.ShaderHasError(m.shader),shader+" : erreur de compilation (variante de repli, pelouse terne)");
        }
        [TestCase(false)] [TestCase(true)] public void GradeKeepsCornersAndShadowsReadable(bool night)
        {
            var look=BroadcastGrade.Look(night);
            Assert.LessOrEqual(look.vignette,.2f,"Vignette legere : coins de l'image lisibles");Assert.LessOrEqual(look.contrast,4f,"ACES apporte deja le contraste");
        }
        [Test] public void CameraIsLowerAndLongerThanBefore()
        {
            Assert.Less(Mathf.Atan(BroadcastFraming.BroadcastPitch)*Mathf.Rad2Deg,30f,"Caméra de tribune plus basse que 30°");
            Assert.Less(MatchArena.BroadcastFieldOfView,46f,"Focale plus longue que l'ancienne (46°)");
            // Paysage : 34° ; ecran plie et vue tactique : 40°, inchanges.
            Assert.AreEqual(MatchArena.BroadcastFieldOfView,MatchArena.LiveFieldOfView(1.78f,false));Assert.AreEqual(MatchArena.PortraitFieldOfView,MatchArena.LiveFieldOfView(.43f,false));Assert.AreEqual(MatchArena.PortraitFieldOfView,MatchArena.LiveFieldOfView(1.78f,true));
            Assert.Less(MatchArena.BroadcastFieldOfView,40f);
            // Meme distance de camera qu'avant sur un ecran 16:9 et sur le Fold deplie : seule la focale grossit les joueurs.
            foreach(float aspect in new[]{1.2f,1.78f}){
                var go=new GameObject("Longer lens test");try{var c=go.AddComponent<Camera>();c.aspect=aspect;
                    float before=Before(c);c.fieldOfView=MatchArena.BroadcastFieldOfView;BroadcastFraming.Apply(c,new Vector3(8,.6f,5),new Vector3(8,.11f,5),false,false,1,1);
                    Assert.LessOrEqual(Vector3.Distance(c.transform.position,new Vector3(8,.6f,5)),before+.5f,"aspect "+aspect);
                }finally{Object.DestroyImmediate(go);}
            }
            // Distance qu'exigeait l'ancienne fenetre (±15 m) a 40°.
            float Before(Camera c){float h=Mathf.Tan(20*Mathf.Deg2Rad)*.76f*c.aspect;var forward=new Vector3(-.035f,-BroadcastFraming.BroadcastPitch,-1).normalized;var right=Vector3.Cross(Vector3.up,forward).normalized;float need=42;
                for(int x=-1;x<=1;x+=2)for(int z=-1;z<=1;z+=2){var r=new Vector3(x*15,0,z*10);need=Mathf.Max(need,Mathf.Abs(Vector3.Dot(r,right))/h-Vector3.Dot(r,forward));}return need;}
        }
    }
}
