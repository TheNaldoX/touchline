using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Unity.Profiling;
using UnityEngine;

namespace Touchline
{
    // Outils de test automatisé (émulateur, voir docs/BUILD-APK.md). Inactifs sauf si le jeu est lancé avec
    // "-qa-autoplay" (argument de ligne de commande Unity : adb shell am start ... -e unity "-qa-autoplay")
    // ou avec l'extra d'intent "qa" ; un joueur normal n'y est jamais exposé.
    public static class QaProbe
    {
        public static readonly string[] Tokens=ReadTokens();
        public static bool Requested=>Tokens.Contains("-qa-autoplay");
        public static string Context="boot"; // écran ou moment en cours, copié dans chaque à-coup
        public static Func<string> Dynamic;  // contexte calculé à chaque image (minute de match…)
        public static int IntValue(string name,int fallback){var t=Tokens.FirstOrDefault(x=>x.StartsWith(name+"=",StringComparison.Ordinal));return t!=null&&int.TryParse(t.Substring(name.Length+1),out var v)?v:fallback;}
        public static string TextValue(string name,string fallback){var t=Tokens.FirstOrDefault(x=>x.StartsWith(name+"=",StringComparison.Ordinal));return t!=null?t.Substring(name.Length+1):fallback;}
        // Durée et octets alloués d'une étape (ligne TL_QA_STAGE), seulement en mode QA : sert à localiser les à-coups.
        public readonly struct StageTimer:IDisposable
        {
            readonly string name;readonly long t0,a0;
            public StageTimer(string n){name=n;t0=System.Diagnostics.Stopwatch.GetTimestamp();a0=GC.GetAllocatedBytesForCurrentThread();}
            public void Dispose(){if(name==null)return;Mark("STAGE",name+" ms="+((System.Diagnostics.Stopwatch.GetTimestamp()-t0)*1000/System.Diagnostics.Stopwatch.Frequency)+" alloc_kb="+(GC.GetAllocatedBytesForCurrentThread()-a0)/1024);}
        }
        public static StageTimer Stage(string name)=>new StageTimer(Requested?name:null);
        // Lignes lues par le script de l'émulateur (adb logcat) : captures d'écran, fin de parcours.
        public static void Mark(string kind,string text)=>Debug.Log("TL_QA_"+kind+" "+text);
        static string[] ReadTokens()
        {
            var list=new List<string>(Environment.GetCommandLineArgs());
#if UNITY_ANDROID && !UNITY_EDITOR
            try{
                using(var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using(var activity=player.GetStatic<AndroidJavaObject>("currentActivity"))
                using(var intent=activity.Call<AndroidJavaObject>("getIntent")){var extra=intent.Call<string>("getStringExtra","qa");if(!string.IsNullOrEmpty(extra))list.AddRange(extra.Split(' '));}
            }catch(Exception){}
#endif
            return list.ToArray();
        }
    }

    // Mesure chaque image : durée, ramasse-miettes, allocations. Écrit les à-coups (> 50 ms) au fil de l'eau
    // et un résumé par écran à la fin. Les valeurs de ProfilerRecorder valent pour l'image précédente.
    public sealed class QaMetrics : MonoBehaviour
    {
        const float HitchMs=50,BigHitchMs=100;const int MaxHitchLines=300;const float WarmupSeconds=8; // démarrage du processus (chargement), non attribué à un écran
        sealed class Bucket{public readonly List<float> ms=new List<float>();public int h50,h100,gcFrames,gcHitch;public long alloc;public float seconds;}
        readonly Dictionary<string,Bucket> buckets=new Dictionary<string,Bucket>();
        readonly List<(float t,float ms,string ctx,int gc,long alloc,double main)> hitches=new List<(float,float,string,int,long,double)>();
        ProfilerRecorder allocBytes,mainThread;int lastGc,frame,printed;float t0;long allocHitch,allocNormal;int nHitch,nNormal;
        void OnEnable(){allocBytes=ProfilerRecorder.StartNew(ProfilerCategory.Memory,"GC Allocated In Frame");mainThread=ProfilerRecorder.StartNew(ProfilerCategory.Internal,"Main Thread",1);lastGc=GC.CollectionCount(0);t0=Time.realtimeSinceStartup;}
        void OnDisable(){allocBytes.Dispose();mainThread.Dispose();}
        void Update()
        {
            frame++;float ms=Time.unscaledDeltaTime*1000;if(frame<=2)return;
            string ctx=Time.realtimeSinceStartup-t0<WarmupSeconds?"boot":(QaProbe.Dynamic!=null?QaProbe.Dynamic():QaProbe.Context);
            int gc=GC.CollectionCount(0),gcd=gc-lastGc;lastGc=gc;long alloc=allocBytes.Valid?allocBytes.LastValue:-1;double main=mainThread.Valid?mainThread.LastValue/1e6:-1;
            if(!buckets.TryGetValue(ctx,out var b))buckets[ctx]=b=new Bucket();
            b.ms.Add(ms);b.seconds+=ms/1000;if(gcd>0)b.gcFrames++;if(alloc>0)b.alloc+=alloc;
            bool hitch=ms>HitchMs;
            if(hitch){b.h50++;if(ms>BigHitchMs)b.h100++;if(gcd>0)b.gcHitch++;nHitch++;allocHitch+=Math.Max(0,alloc);float t=Time.realtimeSinceStartup-t0;hitches.Add((t,ms,ctx,gcd,alloc,main));
                if(printed++<MaxHitchLines)QaProbe.Mark("HITCH","t="+t.ToString("0.0")+" dt="+ms.ToString("0")+"ms ctx="+ctx+" gcd="+gcd+" alloc="+alloc+" main="+main.ToString("0.0")+"ms");}
            else{nNormal++;allocNormal+=Math.Max(0,alloc);}
        }
        static float Percentile(List<float> sorted,float p){if(sorted.Count==0)return 0;return sorted[Mathf.Clamp(Mathf.CeilToInt(p*sorted.Count)-1,0,sorted.Count-1)];}
        public void Report(string pass)
        {
            var all=buckets.Values.SelectMany(b=>b.ms).OrderBy(x=>x).ToList();if(all.Count==0){QaProbe.Mark("SUMMARY","pass="+pass+" frames=0");return;}
            int frames=all.Count,h50=buckets.Values.Sum(b=>b.h50),h100=buckets.Values.Sum(b=>b.h100),gcFrames=buckets.Values.Sum(b=>b.gcFrames),gcHitch=buckets.Values.Sum(b=>b.gcHitch);
            // fps p50 = médiane ; fps p5 = les 5 % d'images les plus lentes (durée du 95e centile).
            QaProbe.Mark("SUMMARY","pass="+pass+" frames="+frames+" fps_p50="+(1000/Percentile(all,.5f)).ToString("0.0")+" fps_p5="+(1000/Percentile(all,.95f)).ToString("0.0")+" p99_ms="+Percentile(all,.99f).ToString("0.0")+" max_ms="+all[all.Count-1].ToString("0")+" hitch50="+h50+" hitch100="+h100
                +" gc_frames="+gcFrames+" hitch50_with_gc="+gcHitch+" gc_frame_share="+(100f*gcFrames/frames).ToString("0.0")+"% hitch_with_gc_share="+(h50==0?0:100f*gcHitch/h50).ToString("0")+"% alloc_kb_per_hitch="+(nHitch==0?0:allocHitch/nHitch/1024)+" alloc_kb_per_normal="+(nNormal==0?0:allocNormal/nNormal/1024));
            foreach(var kv in buckets.OrderByDescending(k=>k.Value.h50*1000+k.Value.h100*10000+k.Value.ms.Count/100.0)){var s=kv.Value.ms.OrderBy(x=>x).ToList();
                QaProbe.Mark("CTX","name="+kv.Key+" frames="+s.Count+" s="+kv.Value.seconds.ToString("0.0")+" fps_p50="+(1000/Percentile(s,.5f)).ToString("0.0")+" fps_p5="+(1000/Percentile(s,.95f)).ToString("0.0")+" max_ms="+s[s.Count-1].ToString("0")+" hitch50="+kv.Value.h50+" hitch100="+kv.Value.h100+" gc_frames="+kv.Value.gcFrames+" hitch_with_gc="+kv.Value.gcHitch+" alloc_kb_per_frame="+(kv.Value.alloc/Math.Max(1,s.Count)/1024));}
            foreach(var h in hitches.OrderByDescending(x=>x.ms).Take(10))QaProbe.Mark("TOP","t="+h.t.ToString("0.0")+" dt="+h.ms.ToString("0")+"ms ctx="+h.ctx+" gcd="+h.gc+" alloc_kb="+h.alloc/1024+" main="+h.main.ToString("0.0")+"ms");
        }
    }
}
