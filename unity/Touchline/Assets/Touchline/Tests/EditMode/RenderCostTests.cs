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
            // Rayons : halo sous les lampes, jamais dans le champ de la camera de diffusion (au-dessus de 15 m, hors de l'aplomb du terrain).
            for(int x=-1;x<=1;x+=2)for(int z=-1;z<=1;z+=2){var end=NightLightShafts.ShaftEnd(x,z);Assert.Greater(end.y-NightLightShafts.EndRadius,15f);Assert.Greater(Mathf.Abs(end.x)-NightLightShafts.EndRadius,52.5f);}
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
        [Test] public void CloudLayerIsDaytimeAndCheapAndVaried()
        {
            Assert.IsFalse(CloudLayer.Wanted(true,2,0),"Pas de nuages peints la nuit");Assert.IsFalse(CloudLayer.Wanted(false,0,0),"Aucune couche en qualité basse");Assert.IsFalse(CloudLayer.Wanted(false,2,.95f),"Ciel déjà couvert");Assert.IsTrue(CloudLayer.Wanted(false,1,0));
            float min=1,max=0;for(int y=0;y<CloudLayer.TextureSize;y+=8)for(int x=0;x<CloudLayer.TextureSize;x+=8){float d=CloudLayer.Density(x,y);min=Mathf.Min(min,d);max=Mathf.Max(max,d);}
            Assert.Less(min,.05f,"Ciel dégagé entre les nuages");Assert.Greater(max,.9f,"Cœurs de nuage opaques");
            Assert.AreEqual(CloudLayer.Density(0,17),CloudLayer.Density(CloudLayer.TextureSize,17),1e-4f,"Texture périodique");
        }
    }
}
