using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Touchline
{
    // Étalonnage « télé » réaliste : tonemapping ACES (filmique, hautes lumières douces) et
    // exposition compensée, couleurs naturelles peu saturées, vignettage léger. Tout tient dans la
    // table de couleurs 32³ et la passe finale d'URP (aucune passe en plus). Le soir : bloom discret
    // sur les lampes et panneaux LED (pyramide au quart). Qualité haute seulement : profondeur de
    // champ gaussienne sur le fond (tribunes lointaines ; copie de profondeur + 3 passes à
    // demi-résolution). Désactivé en qualité basse (RenderBudget mode 0) : rendu sans post-traitement.
    public sealed class BroadcastGrade : MonoBehaviour
    {
        public const int LowQuality=0;           // mode « économie » de RenderBudget
        const string QualityKey="render-quality"; // même préférence que RenderBudget
        const int CheckEveryFrames=30;           // relecture de la préférence (≈ 0,5 s)
        public const int HighQuality=2;          // seul niveau avec profondeur de champ
        // Exposition (IL) qui compense l'assombrissement des tons moyens par ACES ; contraste et saturation en échelles URP (−100…100).
        // Réglé hors ligne sur une image de film (ACES appliqué à l'image d'avant) : même éclat des blancs et
        // des tribunes, ombre du toit non écrasée (contraste négatif = pied de courbe relevé).
        const float DayExposure=1.7f,DayContrast=0,DaySaturation=8,DayTemperature=4; // pelouse vert franc et lumineuse, sans fluo
        const float NightExposure=1.75f,NightContrast=2,NightSaturation=6; // soir : contraste « projecteurs » (tribunes sombres, pelouse éclairée), verts moins vifs
        const float BloomThreshold=.95f,BloomIntensity=.55f,BloomScatter=.65f;
        // Jour, qualité haute seulement : halo très léger des blancs au soleil (maillots, ballon, lignes), comme un objectif de diffusion.
        const float DayBloomThreshold=1.0f,DayBloomIntensity=.3f,DayBloomScatter=.6f;
        // Défauts d'objectif et de capteur (qualité haute seulement, très légers) : aberration chromatique sur les bords, grain fin.
        const float AberrationIntensity=.05f,GrainIntensity=.14f,GrainResponse=.8f;
        const float NightVignetteIntensity=.2f; // soir : lumière des projecteurs concentrée au centre, bords un peu plus sombres que de jour
        const float VignetteIntensity=.16f,VignetteSmoothness=.5f; // bords de l'image légèrement assombris (objectif de caméra)
        // Avant : vignette 0,30 (0,32 le soir) et contraste +8 par-dessus la courbe ACES, deja contrastee : coins de l'image sombres,
        // bandes de tonte et ombres bouchees sur les films. Valeurs lisibles par les tests.
        public static (float vignette,float contrast) Look(bool night)=>(night?NightVignetteIntensity:VignetteIntensity,night?NightContrast:DayContrast);
        // Profondeur de champ : net jusqu'à DofStart m de la caméra, flou maximal à DofEnd m (tribunes d'en face, ciel).
        const float DofStart=85f,DofEnd=190f,DofMaxRadius=.8f;
        // Ton partagé « cinéma » (virage colorimétrique, même LUT que le reste) : ombres fraîches, hautes lumières chaudes ;
        // le soir, ombres bleu-vert (nuit sous les projecteurs) et hautes lumières neutres un peu chaudes.
        static readonly Color DayShadowTone=new Color(.42f,.54f,.74f),DayHighlightTone=new Color(.92f,.76f,.55f);
        static readonly Color NightShadowTone=new Color(.44f,.50f,.62f),NightHighlightTone=new Color(.80f,.76f,.66f);
        const float DayToneBalance=-8,NightToneBalance=-14; // −100…100 : négatif = plus d'ombres teintées
        // Ralenti de but (qualité haute) : fond flou dès 30 m, plan net sur l'action ; ResetFocus au retour au direct.
        public const float ReplayFocusStart=30f,ReplayFocusEnd=95f;
        // Flou de mouvement de la caméra (qualité haute seulement) : léger, rotation bornée ; coupé quelques images à chaque coupure
        // de caméra (changement de plan, début et fin de ralenti) pour ne jamais traîner entre deux plans.
        public const float MotionBlurIntensity=.22f,MotionBlurClamp=.03f;
        public const int CutHoldFrames=4;
        int cutFrames;bool loggedSsao;
        public void Cut(){cutFrames=CutHoldFrames;if(profile!=null&&profile.TryGet<MotionBlur>(out var blur)&&blur.intensity.value!=0)blur.intensity.Override(0);}
        public static bool MotionBlurWanted(int quality)=>quality>=HighQuality;

        Camera target;VolumeProfile profile;Volume volume;int frames;
        public bool Night{get;private set;}

        public static BroadcastGrade Attach(Transform parent,Camera camera,bool night)
        {
            var go=new GameObject("Broadcast grade");go.transform.SetParent(parent,false);
            var grade=go.AddComponent<BroadcastGrade>();grade.target=camera;grade.Night=night;
            grade.profile=Profile(night);grade.volume=go.AddComponent<Volume>();grade.volume.isGlobal=true;grade.volume.sharedProfile=grade.profile;
            grade.Apply();return grade;
        }
        public static bool ForceOff; // gouverneur de qualite (RenderBudget) : plus de post-traitement
        public static bool Enabled(int quality)=>quality>LowQuality;
        // Résumé du profil (tests sans référence à URP) : tonemapping ACES, profondeur de champ active, bloom actif hors qualité haute (soir seulement).
        public static (bool aces,bool depthOfField,bool bloom) Describe(bool night)
        {
            var p=Profile(night);
            try{return (p.TryGet<Tonemapping>(out var t)&&t.mode.value==TonemappingMode.ACES,p.TryGet<DepthOfField>(out var d)&&d.active,p.TryGet<Bloom>(out var b)&&b.intensity.value>0);}
            finally{if(Application.isPlaying)Destroy(p);else DestroyImmediate(p);}
        }

        public static VolumeProfile Profile(bool night)
        {
            var profile=ScriptableObject.CreateInstance<VolumeProfile>();profile.name=night?"Broadcast grade · night":"Broadcast grade · day";
            var colour=profile.Add<ColorAdjustments>(true);
            colour.contrast.Override(night?NightContrast:DayContrast);colour.saturation.Override(night?NightSaturation:DaySaturation);
            colour.postExposure.Override(night?NightExposure:DayExposure);
            profile.Add<Tonemapping>(true).mode.Override(TonemappingMode.ACES);
            var vignette=profile.Add<Vignette>(true);vignette.intensity.Override(night?NightVignetteIntensity:VignetteIntensity);vignette.smoothness.Override(VignetteSmoothness);
            var bloom=profile.Add<Bloom>(true);bloom.threshold.Override(night?BloomThreshold:DayBloomThreshold);bloom.intensity.Override(night?BloomIntensity:0);bloom.scatter.Override(night?BloomScatter:DayBloomScatter);
            bloom.highQualityFiltering.Override(false);bloom.downscale.Override(BloomDownscaleMode.Quarter); // pyramide réduite : coût mobile limité
            if(!night)profile.Add<WhiteBalance>(true).temperature.Override(DayTemperature); // jour : intensité nulle (passe sautée par URP), DayBloomIntensity mise par Apply en qualité haute
            var tone=profile.Add<SplitToning>(true);
            tone.shadows.Override(night?NightShadowTone:DayShadowTone);tone.highlights.Override(night?NightHighlightTone:DayHighlightTone);tone.balance.Override(night?NightToneBalance:DayToneBalance);
            profile.Add<ChromaticAberration>(true).intensity.Override(0); // activée par Apply en qualité haute
            var grain=profile.Add<FilmGrain>(true);grain.type.Override(FilmGrainLookup.Thin2);grain.intensity.Override(0);grain.response.Override(GrainResponse);
            var blur=profile.Add<MotionBlur>(true);blur.mode.Override(MotionBlurMode.CameraOnly);blur.quality.Override(MotionBlurQuality.Low);blur.intensity.Override(0);blur.clamp.Override(MotionBlurClamp);
            var dof=profile.Add<DepthOfField>(true);dof.mode.Override(DepthOfFieldMode.Gaussian);dof.gaussianStart.Override(DofStart);dof.gaussianEnd.Override(DofEnd);
            dof.gaussianMaxRadius.Override(DofMaxRadius);dof.highQualitySampling.Override(false);dof.active=false; // activée par Apply en qualité haute
            return profile;
        }

        // Temps couvert (0–1) : couleurs ternes et contraste réduit, dans la même passe (aucun coût en plus).
        const float OvercastSaturation=-14,OvercastContrast=3; // échelles URP (−100…100) à ciel entièrement couvert
        public void Overcast(float amount)
        {
            if(amount<=0||profile==null||!profile.TryGet<ColorAdjustments>(out var colour))return;
            colour.saturation.Override(Mathf.Lerp(colour.saturation.value,OvercastSaturation,amount));colour.contrast.Override(Mathf.Lerp(colour.contrast.value,OvercastContrast,amount));
        }
        // Plan rapproché (interview) : net jusqu'à start m de la caméra, flou maximal à end m ; ResetFocus rend les valeurs du match.
        public void Focus(float start,float end){if(profile!=null&&profile.TryGet<DepthOfField>(out var dof)){dof.gaussianStart.Override(start);dof.gaussianEnd.Override(end);}}
        public void ResetFocus()=>Focus(DofStart,DofEnd);
        // Ralenti : profondeur de champ resserrée sur l'action (sans effet hors qualité haute, la passe est inactive).
        public void ReplayFocus()=>Focus(ReplayFocusStart,ReplayFocusEnd);
        void Apply()
        {
            int quality=PlayerPrefs.GetInt(QualityKey,1);bool on=Enabled(quality)&&!ForceOff;
            RendererFeatureSwitch.SetSsao(RendererFeatureSwitch.SsaoWanted(quality)&&Enabled(quality));
            if(!loggedSsao){loggedSsao=true;Debug.Log("TL_SSAO quality="+quality+" available="+RendererFeatureSwitch.Available+" active="+RendererFeatureSwitch.SsaoActive);}
            if(profile!=null&&profile.TryGet<MotionBlur>(out var motion)){float want=MotionBlurWanted(quality)&&cutFrames<=0?MotionBlurIntensity:0;if(motion.intensity.value!=want)motion.intensity.Override(want);}
            if(profile!=null&&profile.TryGet<DepthOfField>(out var dof)&&dof.active!=(quality>=HighQuality))dof.active=quality>=HighQuality;
            if(!Night&&profile!=null&&profile.TryGet<Bloom>(out var bloom)){float day=quality>=HighQuality?DayBloomIntensity:0;if(bloom.intensity.value!=day)bloom.intensity.Override(day);}
            if(profile!=null&&profile.TryGet<ChromaticAberration>(out var aberration)){float want=quality>=HighQuality?AberrationIntensity:0;if(aberration.intensity.value!=want)aberration.intensity.Override(want);}
            if(profile!=null&&profile.TryGet<FilmGrain>(out var grain)){float want=quality>=HighQuality?GrainIntensity:0;if(grain.intensity.value!=want)grain.intensity.Override(want);}
            if(volume!=null&&volume.enabled!=on)volume.enabled=on;
            if(target!=null){var data=target.GetUniversalAdditionalCameraData();if(data.renderPostProcessing!=on)data.renderPostProcessing=on;}
        }
        void LateUpdate(){if(cutFrames>0&&--cutFrames==0)Apply();if(++frames%CheckEveryFrames==0)Apply();}
        void OnDestroy(){RendererFeatureSwitch.SetSsao(false);if(profile==null)return;if(Application.isPlaying)Destroy(profile);else DestroyImmediate(profile);}
    }
}
