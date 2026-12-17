using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Touchline
{
    // Interrupteur des effets d'écran du moteur de rendu du match (Resources/Rendering/MatchRenderer) :
    // occlusion ambiante écran (SSAO, URP ScreenSpaceAmbientOcclusion), demi-résolution, 6 échantillons,
    // flou de qualité moyenne. Allumée seulement en qualité haute : une pré-passe profondeur + normales,
    // une passe AO à demi-résolution et deux passes de flou en plus (≈ 2 cibles de rendu temporaires) ;
    // en qualité moyenne et basse la fonction est inactive et ne coûte rien (aucune passe, aucune cible).
    public static class RendererFeatureSwitch
    {
        public const string RendererPath="Rendering/MatchRenderer";
        // Qualité 2 (haute) seulement.
        public static bool SsaoWanted(int quality)=>quality>=BroadcastGrade.HighQuality;
        static ScreenSpaceAmbientOcclusion ssao;static bool searched;
        public static bool Available{get{Find();return ssao!=null;}}
        public static bool SsaoActive{get{Find();return ssao!=null&&ssao.isActive;}}
        static void Find()
        {
            if(searched&&(ssao!=null||!Application.isPlaying))return;searched=true;
            var data=Resources.Load<ScriptableRendererData>(RendererPath);if(data==null)return;
            foreach(var feature in data.rendererFeatures)if(feature is ScreenSpaceAmbientOcclusion found){ssao=found;return;}
        }
        public static void SetSsao(bool on){Find();if(ssao!=null&&ssao.isActive!=on)ssao.SetActive(on);}
    }
}
