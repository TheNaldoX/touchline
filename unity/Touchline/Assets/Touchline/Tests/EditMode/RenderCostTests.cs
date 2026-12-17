using NUnit.Framework;
using UnityEngine;

namespace Touchline.Tests
{
    // Budget de rendu par qualité : les effets d'écran (SSAO, flou de mouvement, profondeur de champ, rayons de projecteurs)
    // n'existent qu'en qualité haute ; la moyenne et la basse gardent leurs passes d'avant (aucune passe ni cible en plus).
    public class RenderCostTests
    {
        [Test] public void ScreenEffectsAreHighQualityOnly()
        {
            foreach(int quality in new[]{0,1}){
                Assert.IsFalse(RendererFeatureSwitch.SsaoWanted(quality),"SSAO qualité "+quality);Assert.IsFalse(BroadcastGrade.MotionBlurWanted(quality),"Flou de mouvement qualité "+quality);
                Assert.IsFalse(NightLightShafts.Wanted(true,quality),"Rayons qualité "+quality);
            }
            Assert.IsFalse(RendererFeatureSwitch.SsaoWanted(2),"SSAO désactivée : aucun gain visible en diffusion");Assert.IsTrue(BroadcastGrade.MotionBlurWanted(2));Assert.IsTrue(NightLightShafts.Wanted(true,2));
            Assert.IsFalse(NightLightShafts.Wanted(false,2),"Rayons : le soir seulement");
        }
        [Test] public void SsaoFeatureExistsInTheRendererButStartsInactive()
        {
            Assert.IsTrue(RendererFeatureSwitch.Available,"La fonction SSAO doit figurer dans Resources/Rendering/MatchRenderer");
            Assert.IsFalse(RendererFeatureSwitch.SsaoActive,"Inactive par défaut : aucun coût hors qualité haute");
        }
        [Test] public void MotionBlurStaysLightAndCutsAreHeldLongEnough()
        {
            Assert.LessOrEqual(BroadcastGrade.MotionBlurIntensity,.3f);Assert.LessOrEqual(BroadcastGrade.MotionBlurClamp,.05f);Assert.GreaterOrEqual(BroadcastGrade.CutHoldFrames,3);
        }
        [Test] public void NightFlashesFlashBrieflyAndStayInBudget()
        {
            Assert.AreEqual(0,NightFlashes.Pulse(-1));Assert.AreEqual(0,NightFlashes.Pulse(NightFlashes.FlashSeconds+.01f));Assert.Greater(NightFlashes.Pulse(NightFlashes.FlashSeconds*.5f),.9f);
            Assert.LessOrEqual(NightFlashes.Count,64,"Un seul maillage de quadrilatères, un appel de rendu");
            Assert.IsFalse(NightFlashes.Wanted(true,0));Assert.IsTrue(NightFlashes.Wanted(true,1));Assert.IsFalse(NightFlashes.Wanted(false,2));
        }
    }
}
