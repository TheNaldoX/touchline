using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using QualityGovernor=Touchline.Core.QualityGovernor;
using QualitySteps=Touchline.Core.QualitySteps;
using QualityStep=Touchline.Core.QualityStep;

namespace Touchline
{
    public sealed class RenderBudget : MonoBehaviour
    {
        UniversalRenderPipelineAsset pipeline;
        float frame=.0167f,next;RenderTexture lastTarget;
        readonly MatchFrameHistory matchFrames=new MatchFrameHistory();
        public int MatchWidth {get;private set;}public int MatchHeight {get;private set;}public int MatchSpeed {get;private set;}
        public MatchFrameSummary MatchFrames=>matchFrames.Read();
        public void ResetMatchSample(){matchFrames.Reset();MatchWidth=MatchHeight=0;}
        public void RecordMatchFrame(float seconds,RenderTexture texture,int speed){lastMatchFrameAt=Time.unscaledTime;if(MatchSpeed!=0&&MatchSpeed!=speed)matchFrames.Reset();matchFrames.Add(seconds);MatchSpeed=speed;if(texture!=null){MatchWidth=Mathf.RoundToInt(texture.width*Scale);MatchHeight=Mathf.RoundToInt(texture.height*Scale);}}
        public float FrameMilliseconds=>frame*1000;
        public float Scale=>pipeline==null?1:pipeline.renderScale;
        // Profil choisi par le joueur : 0 Auto, 1 Performance, 2 Equilibre, 3 Qualite. render-quality garde le niveau effectif (0 Performance, 1 Equilibre, 2 Qualite).
        public const string AutoKey="quality-auto",StepKey="perf-step";
        public static bool AutoEnabled=>PlayerPrefs.GetInt(AutoKey,1)==1;
        public static int ProfileIndex=>AutoEnabled?0:PlayerPrefs.GetInt("render-quality",1)+1;
        public static int MsaaCap=4;          // plafond de MSAA impose par le gouverneur (lu par MatchViewport)
        // Niveau automatique selon le materiel : jamais « Qualite » d'office ; « Performance » sur les appareils modestes.
        public static int AutoTier(int systemMemoryMb,int cores)=>systemMemoryMb<3500||cores<6?0:1;
        public static int EffectiveMsaa(int mode)=>Mathf.Max(1,Mathf.Min(MsaaSamples(mode),MsaaCap));
        readonly QualityGovernor governor=new QualityGovernor();
        bool lockLogged;float lastMatchFrameAt;int mode=1;QualityStep step=QualitySteps.At(0,60);
        public int GovernorStep=>governor.Step;
        public void SetProfile(int index)
        {
            bool auto=index==0;PlayerPrefs.SetInt(AutoKey,auto?1:0);
            int level=auto?AutoTier(SystemInfo.systemMemorySize,SystemInfo.processorCount):Mathf.Clamp(index-1,0,2);
            PlayerPrefs.SetInt("render-quality",level);PlayerPrefs.Save();SetQuality(level,auto?Mathf.Clamp(PlayerPrefs.GetInt(StepKey,0),0,3):0);
        }
        public void SetQuality(int mode)=>SetQuality(mode,0);
        void SetQuality(int mode,int startStep)
        {
            this.mode=mode;governor.Reset(startStep);lockLogged=false;ApplyStep(true);PlayerView.EconomyLod=mode==0;next=0;ResetMatchSample();
        }
        // Applique le profil de base puis le cran du gouverneur. fromReset : cran change par le joueur, pas par la mesure.
        void ApplyStep(bool fromReset)
        {
            int baseFps=mode==0?30:60;step=QualitySteps.At(governor.Step,baseFps);
            Application.targetFrameRate=step.fps;PlayerView.FarStride=step.farPlayerStride;BroadcastGrade.ForceOff=step.postProcessOff;MsaaCap=step.msaaMax;
            if(pipeline==null)return;
            int baseRes=mode==0?512:mode==2?4096:2048,baseCascades=mode==0?1:2;float baseDistance=mode==0?40:mode==2?85:65;
            pipeline.renderScale=Cap();pipeline.msaaSampleCount=Mathf.Min(MsaaSamples(mode),step.msaaMax);
            pipeline.mainLightShadowmapResolution=step.shadowResolutionMax>0?Mathf.Min(baseRes,step.shadowResolutionMax):baseRes;
            pipeline.shadowCascadeCount=step.shadowCascades>0?Mathf.Min(baseCascades,step.shadowCascades):baseCascades;
            pipeline.shadowDistance=baseDistance*step.shadowDistanceFactor;
        }
        public string Describe()=>(AutoEnabled?"Auto":"Manuel")+" niveau "+mode+" cran "+governor.Step+" | echelle "+Scale.ToString("0.00")+" | MSAA "+(pipeline==null?0:pipeline.msaaSampleCount)+" | ombres "+(pipeline==null?0:pipeline.shadowCascadeCount)+"x"+(pipeline==null?0:pipeline.mainLightShadowmapResolution)+" "+(pipeline==null?0:pipeline.shadowDistance).ToString("0")+" m | post "+(step.postProcessOff||!BroadcastGrade.Enabled(mode)?"non":"oui")+" | "+step.fps+" i/s cible | "+MatchWidth+"x"+MatchHeight+(governor.Locked?" | degradation inutile : qualite entiere":governor.Probing?" | comparaison":"");
        void Awake()
        {
            var original=GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;if(original==null)return;pipeline=Instantiate(original);GraphicsSettings.defaultRenderPipeline=pipeline;QualitySettings.renderPipeline=pipeline;
            // Migration : un joueur qui avait deja choisi un niveau le garde (manuel) ; sinon Auto.
            if(!PlayerPrefs.HasKey(AutoKey))PlayerPrefs.SetInt(AutoKey,PlayerPrefs.HasKey("render-quality")?0:1);
            bool saving=PlayerPrefs.GetInt(BatterySaver.SavedQualityKey,-1)>=0; // economie de batterie en cours : ne pas ecraser
            if(AutoEnabled&&!saving)PlayerPrefs.SetInt("render-quality",AutoTier(SystemInfo.systemMemorySize,SystemInfo.processorCount));
            SetQuality(PlayerPrefs.GetInt("render-quality",1),AutoEnabled&&!saving?Mathf.Clamp(PlayerPrefs.GetInt(StepKey,0),0,3):0);
        }
        public static float ResolutionCap(int mode,int width,int height)=>Mathf.Clamp(Mathf.Sqrt(PixelBudget(mode)/Mathf.Max(1,(float)width*height)),.55f,1);
        // Pixel budgets and maximum texture dimensions, not UI logical units.
        static float PixelBudget(int mode)=>mode==2?2600000f:mode==0?1000000f:1600000f;
        public static int MsaaSamples(int mode)=>mode==2?4:2;
        public static Vector2Int ViewportSize(int mode,float width,float height,float density)
        {
            if(width<=0||height<=0||density<=0||float.IsNaN(width+height+density)||float.IsInfinity(width+height+density))return new Vector2Int(16,16);
            float maxWidth=mode==2?2160:1600,maxHeight=mode==2?2160:1000;
            float ratio=Mathf.Min(density,Mathf.Min(maxWidth/width,maxHeight/height));
            ratio=Mathf.Min(ratio,Mathf.Sqrt(PixelBudget(mode)/(width*height)));
            return new Vector2Int(Mathf.Max(16,Mathf.FloorToInt(width*ratio)),Mathf.Max(16,Mathf.FloorToInt(height*ratio)));
        }
        float Cap(){var camera=Camera.main;var texture=camera==null?null:camera.targetTexture;return Mathf.Max(MinimumScale,ResolutionCap(PlayerPrefs.GetInt("render-quality",1),texture==null?Screen.width:texture.width,texture==null?Screen.height:texture.height)*step.scaleFactor);}
        void Update(){if(pipeline==null)return;var camera=Camera.main;var output=camera==null?null:camera.targetTexture;if(output!=lastTarget){lastTarget=output;pipeline.renderScale=Cap();next=Time.unscaledTime+2;}frame=Mathf.Lerp(frame,Mathf.Min(Time.unscaledDeltaTime,.1f),.04f);
            if(AutoEnabled&&Time.unscaledTime-lastMatchFrameAt<.25f&&governor.Observe(Time.unscaledDeltaTime*1000f,1000f/step.fps,Time.unscaledDeltaTime)){ApplyStep(false);PlayerPrefs.SetInt(StepKey,Mathf.Min(governor.Step,3));Debug.Log("TL_PERF step="+governor.Step+" "+Describe());}
            if(governor.Locked&&!lockLogged){lockLogged=true;Debug.Log("TL_PERF verdict=degradation-inutile "+Describe());}
            if(Time.unscaledTime<next)return;next=Time.unscaledTime+2;var cap=Cap();float target=Application.targetFrameRate==30?1f/30:1f/60;
            // Degradation jugee inutile (ou comparaison en cours) : la resolution reste au plafond, la baisser n'accelere rien.
            if(AutoEnabled&&(governor.Locked||governor.Probing)){if(!Mathf.Approximately(cap,pipeline.renderScale))pipeline.renderScale=cap;return;}
            if(frame>=target*FastFrameRatio)fastSince=Time.unscaledTime;
            // Changer l'échelle réalloue les cibles de rendu (petit gel) : on ne la change que si c'est utile.
            float scale=NextScale(pipeline.renderScale,frame,target,cap,Time.unscaledTime-fastSince>=RaiseAfterSeconds);
            if(!Mathf.Approximately(scale,pipeline.renderScale)){pipeline.renderScale=scale;fastSince=Time.unscaledTime;}}
        const float SlowFrameRatio=1.3f,FastFrameRatio=1.08f; // durée d'image / cible : trop lent, assez rapide
        const float LowerStep=.05f,RaiseStep=.05f,MinimumScale=.55f;
        const float RaiseAfterSeconds=12f; // s d'images rapides sans interruption avant de remonter la résolution
        float fastSince;
        // Échelle de rendu suivante : baisse dès que les images sont trop lentes, remonte
        // seulement après une longue période rapide (pas d'oscillation, donc pas de gels répétés).
        public static float NextScale(float current,float frame,float target,float cap,bool fastLongEnough)
        {
            if(current>cap)return cap;
            if(frame>target*SlowFrameRatio)return Mathf.Max(MinimumScale,current-LowerStep);
            if(fastLongEnough&&frame<target*FastFrameRatio)return Mathf.Min(cap,current+RaiseStep);
            return current;
        }
        void OnDestroy(){if(pipeline!=null)Destroy(pipeline);}
    }
}
