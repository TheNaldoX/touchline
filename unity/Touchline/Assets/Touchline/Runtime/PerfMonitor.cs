using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;
using UnityEngine;

namespace Touchline
{
    // Temps passe par poste pendant une image (Stopwatch : disponible en APK de release, contrairement aux marqueurs du profileur).
    // Aucun cout quand la mesure est coupee (Begin renvoie 0, End ne fait rien).
    public static class PerfSections
    {
        public const int Sim=0,Poses=1,Camera=2,Atmosphere=3,Labels=4,Graph=5,Count=7; // Graph : evaluation des graphes Mecanim, deja comptee dans Poses
        public static readonly string[] Names={"simulation","poses","camera","atmosphere","noms+ui","graphe","?"};
        public static bool Active;
        public static readonly long[] Ticks=new long[Count];
        public static int PlayersVisible,PoseUpdates,Lod0,Lod1,Lod2;
        public static long Begin()=>Active?Stopwatch.GetTimestamp():0;
        public static void End(int id,long start){if(start!=0)Ticks[id]+=Stopwatch.GetTimestamp()-start;}
        public static double Milliseconds(int id)=>Ticks[id]*1000.0/Stopwatch.Frequency;
    }

    // Mesure reelle sur l'appareil : FPS moyen et 1 % bas, ms CPU/GPU (FrameTimingManager), appels de rendu, triangles, allocations,
    // temps par poste, resolution 3D. Affichage superpose (Reglages, Fluidite) et journal CSV exportable dans persistentDataPath.
    // Inactif par defaut : aucune allocation ni mesure tant que le joueur ne l'active pas (ou en mode QA).
    [DefaultExecutionOrder(32000)]
    public sealed class PerfMonitor : MonoBehaviour
    {
        public const string PreferenceKey="perf-overlay";
        public static PerfMonitor Instance{get;private set;}
        public static bool Wanted=>PlayerPrefs.GetInt(PreferenceKey,0)==1||QaProbe.Requested;
        public static string JournalPath=>Path.Combine(Application.persistentDataPath,"perf-journal.csv");
        public bool Running{get;private set;}
        public bool OverlayVisible{get;private set;}
        const int Ring=1200;const float RefreshSeconds=.5f,JournalSeconds=2f;const long MaxJournalBytes=2000000;
        readonly float[] frames=new float[Ring];int count,next;
        ProfilerRecorder mainThread,draws,triangles,setPass,batches,gcAlloc,usedMemory;
        readonly FrameTiming[] timing=new FrameTiming[1];
        double winMain,winRender,winGpu,winCpuTotal;int winTimings;
        double sumMain,sumDraws,sumTris,sumSetPass,sumGc;int sumFrames;
        readonly double[] sumSection=new double[PerfSections.Count];
        float refreshAt,journalAt,lastMatchFrame;int lastPlayersVisible;
        int longFrames,gcBefore,thermal=-1;bool powerSave;string verdict="";
        const float LongFrameMs=50f; // ms : image comptee comme a-coup
        string text="";GUIStyle style;Texture2D background;
        RenderBudget budget;
        // Resume du match pour le benchmark (fenetres en contexte match seulement).
        readonly List<float> matchFrames=new List<float>();double mDraws,mTris,mGc,mMain;int mSamples;readonly double[] mSection=new double[PerfSections.Count];

        void Awake(){Instance=this;budget=GetComponent<RenderBudget>();}
        void Start(){if(Wanted)SetRunning(true,PlayerPrefs.GetInt(PreferenceKey,0)==1);}
        void OnDestroy(){Stop();if(Instance==this)Instance=null;}
        // Active ou coupe la mesure ; overlay = affichage a l'ecran.
        public void SetRunning(bool run,bool overlay)
        {
            OverlayVisible=run&&overlay;
            if(run==Running)return;
            if(run)Begin();else Stop();
        }
        public static void SetPreference(bool on)
        {
            PlayerPrefs.SetInt(PreferenceKey,on?1:0);PlayerPrefs.Save();
            if(Instance!=null)Instance.SetRunning(on||QaProbe.Requested,on);
        }
        void Begin()
        {
            Running=true;PerfSections.Active=true;
            mainThread=ProfilerRecorder.StartNew(ProfilerCategory.Internal,"Main Thread",1);
            draws=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Draw Calls Count");
            triangles=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Triangles Count");
            setPass=ProfilerRecorder.StartNew(ProfilerCategory.Render,"SetPass Calls Count");
            batches=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Batches Count");
            gcAlloc=ProfilerRecorder.StartNew(ProfilerCategory.Memory,"GC Allocated In Frame");
            usedMemory=ProfilerRecorder.StartNew(ProfilerCategory.Memory,"Total Used Memory");
            count=next=0;ResetWindow();refreshAt=Time.unscaledTime+RefreshSeconds;journalAt=Time.unscaledTime+JournalSeconds;
            WriteHeader();
        }
        void Stop()
        {
            if(!Running)return;Running=false;OverlayVisible=false;PerfSections.Active=false;
            mainThread.Dispose();draws.Dispose();triangles.Dispose();setPass.Dispose();batches.Dispose();gcAlloc.Dispose();usedMemory.Dispose();
        }
        void ResetWindow(){winMain=winRender=winGpu=winCpuTotal=0;winTimings=0;sumMain=sumDraws=sumTris=sumSetPass=sumGc=0;sumFrames=0;Array.Clear(sumSection,0,sumSection.Length);}
        static double Value(ProfilerRecorder r)=>r.Valid?r.LastValue:-1;

        void LateUpdate()
        {
            if(!Running)return;
            float ms=Time.unscaledDeltaTime*1000f;
            frames[next]=ms;next=(next+1)%Ring;count=Math.Min(count+1,Ring);if(ms>LongFrameMs)longFrames++;
            // Les valeurs des compteurs et de FrameTimingManager concernent l'image precedente (resultats retardes de quelques images).
            FrameTimingManager.CaptureFrameTimings();
            if(FrameTimingManager.GetLatestTimings(1,timing)>0){winMain+=timing[0].cpuMainThreadFrameTime;winRender+=timing[0].cpuRenderThreadFrameTime;winGpu+=timing[0].gpuFrameTime;winCpuTotal+=timing[0].cpuFrameTime;winTimings++;}
            sumFrames++;sumMain+=mainThread.Valid?mainThread.LastValue/1e6:0;sumDraws+=Math.Max(0,Value(draws));sumTris+=Math.Max(0,Value(triangles));sumSetPass+=Math.Max(0,Value(setPass));sumGc+=Math.Max(0,Value(gcAlloc));
            bool inMatch=PerfSections.Ticks[PerfSections.Poses]>0;
            for(int i=0;i<PerfSections.Count;i++){double s=PerfSections.Milliseconds(i);sumSection[i]+=s;PerfSections.Ticks[i]=0;}
            if(inMatch){lastMatchFrame=Time.unscaledTime;lastPlayersVisible=PerfSections.PlayersVisible;}
            if(Time.unscaledTime<refreshAt)return;
            refreshAt=Time.unscaledTime+RefreshSeconds;Refresh();
        }
        bool InMatch=>Time.unscaledTime-lastMatchFrame<1f;

        void Refresh()
        {
            int window=Math.Min(count,120);var recent=new float[window];for(int i=0;i<window;i++)recent[i]=frames[(next-1-i+Ring*2)%Ring];
            var shortStats=Core.FrameStatistics.Of(recent,window);
            int longWindow=Math.Min(count,600);var longer=new float[longWindow];for(int i=0;i<longWindow;i++)longer[i]=frames[(next-1-i+Ring*2)%Ring];
            var longStats=Core.FrameStatistics.Of(longer,longWindow);
            double n=Math.Max(1,sumFrames),t=Math.Max(1,winTimings);
            var sb=new StringBuilder(512);
            sb.Append(shortStats.fps.ToString("0")).Append(" fps  moy ").Append(longStats.fps.ToString("0")).Append("  1% bas ").Append(longStats.lowOnePercentFps.ToString("0")).Append("\n");
            sb.Append("image ").Append(shortStats.averageMs.ToString("0.0")).Append(" ms  p99 ").Append(longStats.p99Ms.ToString("0")).Append(" ms  max ").Append(longStats.worstMs.ToString("0")).Append("\n");
            sb.Append("CPU fil principal ").Append(winTimings>0?(winMain/t).ToString("0.0"):"n/d").Append(" ms  rendu ").Append(winTimings>0?(winRender/t).ToString("0.0"):"n/d").Append(" ms  GPU ").Append(winTimings>0&&winGpu>0?(winGpu/t).ToString("0.0"):"n/d").Append(" ms\n");
            sb.Append("appels ").Append((sumDraws/n).ToString("0")).Append("  triangles ").Append((sumTris/n/1000).ToString("0")).Append(" k  setpass ").Append((sumSetPass/n).ToString("0")).Append("  GC ").Append((sumGc/n/1024).ToString("0.0")).Append(" Ko/image\n");
            double sections=0;for(int i=0;i<PerfSections.Graph;i++)sections+=sumSection[i];
            if(InMatch){
                sb.Append("poste ms : ");for(int i=0;i<PerfSections.Count-1;i++)sb.Append(PerfSections.Names[i]).Append(' ').Append((sumSection[i]/n).ToString("0.0")).Append("  ");
                sb.Append("\njoueurs ").Append(lastPlayersVisible).Append(" (LOD ").Append(PerfSections.Lod0).Append('/').Append(PerfSections.Lod1).Append('/').Append(PerfSections.Lod2).Append(")  poses ").Append(PerfSections.PoseUpdates).Append("/image\n");
            }
            sb.Append("memoire ").Append((Math.Max(0,Value(usedMemory))/1048576).ToString("0")).Append(" Mo");
            if(InMatch){
                var parts=new float[PerfSections.Graph];for(int i=0;i<parts.Length;i++)parts[i]=(float)(sumSection[i]/n);
                verdict=Core.PerfDiagnosis.Verdict(shortStats.averageMs,winTimings>0?(float)(winMain/t):(float)(sumMain/n),winTimings>0?(float)(winRender/t):0,winTimings>0?(float)(winGpu/t):0,parts,PerfSections.Names,Application.targetFrameRate>0?Application.targetFrameRate:60,thermal,powerSave);
                sb.Append("\ndiagnostic : ").Append(verdict);
            }
            if(budget!=null)sb.Append("\n").Append(budget.Describe());
            text=sb.ToString();
            bool match=InMatch;
            if(match){mSamples++;mDraws+=sumDraws/n;mTris+=sumTris/n;mGc+=sumGc/n;mMain+=sumMain/n;for(int i=0;i<PerfSections.Count;i++)mSection[i]+=sumSection[i]/n;for(int i=0;i<window&&matchFrames.Count<20000;i++)matchFrames.Add(recent[i]);}
            if(Time.unscaledTime>=journalAt){
                journalAt=Time.unscaledTime+JournalSeconds;
                ReadDeviceState();string line=JournalLine(match,shortStats,longStats,n,t);Append(line);
                if(match&&verdict!="fluide"&&verdict!="")UnityEngine.Debug.Log("TL_PERF diagnostic="+verdict);
                longFrames=0;gcBefore=GC.CollectionCount(0);
                if(QaProbe.Requested&&match)QaProbe.Mark("PERF",line.Replace(',',' '));
            }
            ResetWindow();
        }
        string JournalLine(bool match,Core.FrameStatistics.Result s,Core.FrameStatistics.Result l,double n,double t)
        {
            var c=System.Globalization.CultureInfo.InvariantCulture;var sb=new StringBuilder(220);
            sb.Append(DateTime.Now.ToString("HH:mm:ss",c)).Append(',').Append(match?"match":"menu").Append(',').Append(s.fps.ToString("0.0",c)).Append(',').Append(l.lowOnePercentFps.ToString("0.0",c)).Append(',').Append(l.p99Ms.ToString("0.0",c)).Append(',').Append(l.worstMs.ToString("0",c)).Append(',');
            sb.Append((sumMain/n).ToString("0.0",c)).Append(',').Append(winTimings>0?(winMain/t).ToString("0.0",c):"").Append(',').Append(winTimings>0?(winRender/t).ToString("0.0",c):"").Append(',').Append(winTimings>0&&winGpu>0?(winGpu/t).ToString("0.0",c):"").Append(',');
            sb.Append((sumDraws/n).ToString("0",c)).Append(',').Append((sumTris/n).ToString("0",c)).Append(',').Append((sumSetPass/n).ToString("0",c)).Append(',').Append((sumGc/n/1024).ToString("0.0",c)).Append(',').Append((Math.Max(0,Value(usedMemory))/1048576).ToString("0",c)).Append(',');
            for(int i=0;i<PerfSections.Count-1;i++)sb.Append((sumSection[i]/n).ToString("0.00",c)).Append(',');
            sb.Append(PerfSections.PlayersVisible).Append(',').Append(PerfSections.Lod0).Append('/').Append(PerfSections.Lod1).Append('/').Append(PerfSections.Lod2).Append(',').Append(PerfSections.PoseUpdates).Append(',');
            sb.Append(budget!=null?budget.Describe().Replace(',',' ').Replace('\n',' '):"").Append(',');
            // Ajouts : temps du fil principal hors des postes du match, a-coups, ramasse-miettes, etat de l'appareil, lecture en une phrase.
            double posts=0;for(int i=0;i<PerfSections.Graph;i++)posts+=sumSection[i]/n;double main=winTimings>0?winMain/t:sumMain/n;
            sb.Append(Math.Max(0,main-posts).ToString("0.0",c)).Append(',').Append(longFrames).Append(',').Append(GC.CollectionCount(0)-gcBefore).Append(',').Append(thermal).Append(',').Append(powerSave?1:0).Append(',');
            sb.Append(SystemInfo.batteryLevel>=0?(SystemInfo.batteryLevel*100).ToString("0",c):"").Append(',').Append(SystemInfo.batteryStatus).Append(',').Append(Application.targetFrameRate).Append(',').Append(match?verdict.Replace(',',' '):"");
            return sb.ToString();
        }
        static readonly string[] Keywords={"Skin","Animat","Camera.Render","Shadow","UIR","UIElements","Culling","Draw"};
        void WriteHeader()
        {
            try{
                var path=JournalPath;bool fresh=!File.Exists(path)||new FileInfo(path).Length>MaxJournalBytes;
                var sb=new StringBuilder();
                if(fresh)File.WriteAllText(path,"");
                sb.Append("# Touchline ").Append(Application.version).Append(' ').Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")).Append("\n# ").Append(SystemInfo.deviceModel).Append(" | ").Append(SystemInfo.operatingSystem).Append(" | ").Append(SystemInfo.graphicsDeviceName).Append(' ').Append(SystemInfo.graphicsDeviceType).Append(" | CPU ").Append(SystemInfo.processorCount).Append(" coeurs | RAM ").Append(SystemInfo.systemMemorySize).Append(" Mo | ecran ").Append(Screen.width).Append('x').Append(Screen.height).Append(" a ").Append(Screen.currentResolution.refreshRateRatio.value.ToString("0")).Append(" Hz | cible ").Append(Application.targetFrameRate).Append(" fps | skinning ").Append(SystemInfo.supportsComputeShaders?"compute possible":"sans compute").Append("\n");
                sb.Append("# thermique : etat Android 0 (aucun) a 6 (arret), 3 et plus = appareil bride ; -1 = inconnu. hors_postes_ms : fil principal moins les postes du match. graphe_ms est inclus dans poses_ms.\n");
                sb.Append("# FrameTimingManager : ").Append(FrameTimingManager.IsFeatureEnabled()?"actif":"inactif (ms CPU/GPU indisponibles)").Append("\n");
                sb.Append("# Compteurs : appels de rendu, triangles, setpass, allocations par image, memoire : ProfilerRecorder (verifie valide : ").Append(draws.Valid?"oui":"non").Append(")\n");
                try{
                    var handles=new List<ProfilerRecorderHandle>();ProfilerRecorderHandle.GetAvailable(handles);int found=0;sb.Append("# Marqueurs lisibles (filtre) : ");
                    foreach(var h in handles){var d=ProfilerRecorderHandle.GetDescription(h);foreach(var k in Keywords)if(d.Name.IndexOf(k,StringComparison.Ordinal)>=0){if(found++<40)sb.Append(d.Name).Append(" ; ");break;}}
                    sb.Append("(").Append(found).Append(" au total)\n");
                }catch(Exception){}
                sb.Append("heure,contexte,fps,fps_1pct_bas,p99_ms,max_ms,cpu_fil_ms,cpu_fil_timing_ms,cpu_rendu_ms,gpu_ms,appels,triangles,setpass,gc_ko_image,memoire_mo,sim_ms,poses_ms,camera_ms,atmosphere_ms,ui_ms,graphe_ms,joueurs,lod,poses_image,reglages,hors_postes_ms,images_plus_50ms,collectes_gc,thermique,eco_energie,batterie_pct,charge,cible_fps,diagnostic\n");
                File.AppendAllText(path,sb.ToString());
            }catch(Exception e){UnityEngine.Debug.LogWarning("TL_PERF journal : "+e.Message);}
        }
        // Etat thermique et economie d'energie du systeme (Android 10+, PowerManager) : un appareil bride explique des images lentes sans CPU ni GPU occupes.
        void ReadDeviceState()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try{
                using(var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer"))using(var activity=player.GetStatic<AndroidJavaObject>("currentActivity"))using(var power=activity.Call<AndroidJavaObject>("getSystemService","power")){
                    powerSave=power.Call<bool>("isPowerSaveMode");thermal=power.Call<int>("getCurrentThermalStatus");}
            }catch(Exception){thermal=-1;}
#endif
        }
        static void Append(string line){try{File.AppendAllText(JournalPath,line+"\n");}catch(Exception){}}

        // Contenu du journal pour copie ou partage.
        public static string ReadJournal(int maxLines=400)
        {
            try{if(!File.Exists(JournalPath))return "Aucun journal. Activez la mesure dans Reglages puis jouez un match.";var lines=File.ReadAllLines(JournalPath);int from=Math.Max(0,lines.Length-maxLines);var sb=new StringBuilder();for(int i=0;i<Math.Min(lines.Length,12)&&i<from;i++)if(lines[i].StartsWith("#"))sb.AppendLine(lines[i]);for(int i=from;i<lines.Length;i++)sb.AppendLine(lines[i]);return sb.ToString();}
            catch(Exception e){return "Journal illisible : "+e.Message;}
        }
        // Benchmark de match (mode QA : emulateur logiciel, donc relatif, jamais le GPU du Fold) : moyennes par poste dans un fichier et dans logcat.
        public void WriteBenchmark(string pass)
        {
            if(mSamples==0){QaProbe.Mark("BENCH","pass="+pass+" aucune fenetre de match");return;}
            var stats=Core.FrameStatistics.Of(matchFrames.ToArray(),matchFrames.Count);var c=System.Globalization.CultureInfo.InvariantCulture;
            var sb=new StringBuilder();
            sb.Append("pass=").Append(pass).Append(" images=").Append(stats.count).Append(" fps=").Append(stats.fps.ToString("0.0",c)).Append(" fps_1pct_bas=").Append(stats.lowOnePercentFps.ToString("0.0",c)).Append(" p99_ms=").Append(stats.p99Ms.ToString("0.0",c)).Append(" max_ms=").Append(stats.worstMs.ToString("0",c));
            sb.Append(" cpu_fil_ms=").Append((mMain/mSamples).ToString("0.0",c)).Append(" appels=").Append((mDraws/mSamples).ToString("0",c)).Append(" triangles=").Append((mTris/mSamples).ToString("0",c)).Append(" gc_ko_image=").Append((mGc/mSamples/1024).ToString("0.0",c));
            for(int i=0;i<PerfSections.Count-1;i++)sb.Append(' ').Append(PerfSections.Names[i].Replace('+','_')).Append("_ms=").Append((mSection[i]/mSamples).ToString("0.00",c));
            sb.Append(" renderer=").Append(SystemInfo.graphicsDeviceName.Replace(' ','_'));
            string line=sb.ToString();QaProbe.Mark("BENCH",line);
            try{File.WriteAllText(Path.Combine(Application.persistentDataPath,"perf-benchmark-"+pass+".txt"),line+"\nMesure sur "+SystemInfo.graphicsDeviceName+" : rendu logiciel de l'emulateur, valable en relatif seulement ; ce n'est pas le GPU du Galaxy Z Fold.\n");}catch(Exception){}
        }

        void OnGUI()
        {
            if(!OverlayVisible||Event.current.type!=EventType.Repaint||string.IsNullOrEmpty(text))return;
            if(style==null){style=new GUIStyle(GUI.skin.label){fontSize=Mathf.Max(12,Mathf.RoundToInt(Screen.height*.016f)),richText=false,wordWrap=false,alignment=TextAnchor.UpperLeft};style.normal.textColor=new Color(.7f,1f,.7f,1f);background=new Texture2D(1,1);background.SetPixel(0,0,new Color(0,0,0,.62f));background.Apply();}
            var safe=Screen.safeArea;var size=style.CalcSize(new GUIContent(text));
            var rect=new Rect(safe.x+12,Screen.height-safe.yMax+12,size.x+16,size.y+10);
            GUI.DrawTexture(rect,background);GUI.Label(new Rect(rect.x+8,rect.y+5,size.x+4,size.y),text,style);
        }
    }
}
