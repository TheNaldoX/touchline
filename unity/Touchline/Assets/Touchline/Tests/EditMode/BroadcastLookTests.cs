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
        }
    }
}
