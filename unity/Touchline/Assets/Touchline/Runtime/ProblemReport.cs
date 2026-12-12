using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace Touchline
{
    // Tampon circulaire des derniers messages du journal Unity (pour le rapport de problème).
    public static class LogRing
    {
        const int Capacity=300; // lignes conservées
        static readonly string[] lines=new string[Capacity];static int next,count;static bool installed;
        public static void Install(){if(installed)return;installed=true;Application.logMessageReceived+=OnLog;}
        static void OnLog(string message,string stack,LogType type)
        {
            var line=DateTime.Now.ToString("HH:mm:ss.fff")+" ["+type+"] "+message;
            if(type==LogType.Exception||type==LogType.Error)line+="\n"+stack;
            lock(lines){lines[next]=line;next=(next+1)%Capacity;count=Math.Min(count+1,Capacity);}
        }
        public static string[] Last(int n){lock(lines){n=Math.Min(n,count);var result=new string[n];for(int i=0;i<n;i++)result[i]=lines[((next-n+i)%Capacity+Capacity)%Capacity];return result;}}
    }

    public sealed partial class TouchlineApp
    {
        const int ReportLogLines=200,ReportShareLines=60,ReportsKept=10; // lignes enregistrées / partagées ; rapports gardés
        public void ReportProblem()=>StartCoroutine(ReportProblemRoutine(true));
        string ReportInfo()
        {
            var sb=new StringBuilder();sb.AppendLine("Touchline "+Application.version+" (code "+Application.buildGUID.Substring(0,Math.Min(8,Application.buildGUID.Length))+")");
            sb.AppendLine(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")+" · "+SystemInfo.deviceModel+" · "+SystemInfo.operatingSystem+" · "+SystemInfo.graphicsDeviceName+" "+SystemInfo.graphicsDeviceType);
            sb.AppendLine("Écran "+Screen.width+"x"+Screen.height+" dpi "+Screen.dpi+" · mémoire "+SystemInfo.systemMemorySize+" Mo");
            sb.AppendLine("Page : "+page+(Career?.match!=null&&arena!=null?" · match "+Mathf.FloorToInt(Career.match.clock/Career.match.SecondsPerMinute)+" min"+(arena.Paused?" (pause)":""):""));
            if(Career!=null&&careerSelected)sb.AppendLine("Club "+Career.club+" · jour "+(Career.life?.day??-1));
            try{sb.AppendLine(MatchPerformanceText());}catch(Exception){}
            return sb.ToString();
        }
        // Enregistre captures + journal + infos dans <données persistantes>/reports/<date>/ puis propose le partage.
        IEnumerator ReportProblemRoutine(bool share)
        {
            yield return new WaitForEndOfFrame();
            string dir=null,info=ReportInfo(),tail="";Texture2D shot=null;
            try{
                dir=Path.Combine(Application.persistentDataPath,"reports",DateTime.Now.ToString("yyyyMMdd-HHmmss"));Directory.CreateDirectory(dir);
                shot=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);shot.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0);shot.Apply(); // lecture de l'écran en fin d'image (module de capture non inclus)
                if(shot!=null)File.WriteAllBytes(Path.Combine(dir,"screenshot.png"),shot.EncodeToPNG());
                File.WriteAllText(Path.Combine(dir,"info.txt"),info);File.WriteAllLines(Path.Combine(dir,"log.txt"),LogRing.Last(ReportLogLines));
                tail=string.Join("\n",LogRing.Last(ReportShareLines));
                var old=Directory.GetDirectories(Path.GetDirectoryName(dir)).OrderBy(d=>d).ToArray();for(int i=0;i<old.Length-ReportsKept;i++)Directory.Delete(old[i],true);
            }catch(Exception e){Debug.LogWarning("Rapport : "+e.Message);}
            if(QaProbe.Requested)QaProbe.Mark("REPORT","dir="+dir+" files="+(dir==null?"":string.Join(",",Directory.GetFiles(dir).Select(f=>Path.GetFileName(f)+":"+new FileInfo(f).Length))));
            if(shot!=null)Destroy(shot);
            if(!share||dir==null)yield break;
            if(!ShareReport(info+"\n--- journal ---\n"+tail,Path.Combine(dir,"screenshot.png")))Message("Rapport enregistré dans :\n"+dir);
        }
        // Feuille de partage Android sans plugin : texte + capture (insérée dans MediaStore pour obtenir un content://).
        static bool ShareReport(string text,string imagePath)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try{
                using(var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using(var activity=player.GetStatic<AndroidJavaObject>("currentActivity"))
                using(var intent=new AndroidJavaObject("android.content.Intent","android.intent.action.SEND")){
                    intent.Call<AndroidJavaObject>("setType","text/plain");
                    intent.Call<AndroidJavaObject>("putExtra","android.intent.extra.SUBJECT","Touchline : signalement");
                    intent.Call<AndroidJavaObject>("putExtra","android.intent.extra.TEXT",text);
                    var uri=File.Exists(imagePath)?InsertScreenshot(activity,imagePath):null;
                    if(uri!=null){intent.Call<AndroidJavaObject>("setType","image/png");intent.Call<AndroidJavaObject>("putExtra","android.intent.extra.STREAM",uri);intent.Call<AndroidJavaObject>("addFlags",1);}
                    using(var intentClass=new AndroidJavaClass("android.content.Intent"))using(var chooser=intentClass.CallStatic<AndroidJavaObject>("createChooser",intent,"Signaler un problème"))activity.Call("startActivity",chooser);
                    return true;
                }
            }catch(Exception e){Debug.LogWarning("Partage : "+e.Message);}
#endif
            return false;
        }
#if UNITY_ANDROID && !UNITY_EDITOR
        static AndroidJavaObject InsertScreenshot(AndroidJavaObject activity,string path)
        {
            try{
                using(var version=new AndroidJavaClass("android.os.Build$VERSION"))if(version.GetStatic<int>("SDK_INT")<29)return null; // RELATIVE_PATH exige Android 10
                var resolver=activity.Call<AndroidJavaObject>("getContentResolver");var values=new AndroidJavaObject("android.content.ContentValues");
                values.Call("put","_display_name","touchline-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".png");values.Call("put","mime_type","image/png");values.Call("put","relative_path","Pictures/Touchline");
                using(var media=new AndroidJavaClass("android.provider.MediaStore$Images$Media")){
                    var uri=resolver.Call<AndroidJavaObject>("insert",media.GetStatic<AndroidJavaObject>("EXTERNAL_CONTENT_URI"),values);if(uri==null)return null;
                    using(var stream=resolver.Call<AndroidJavaObject>("openOutputStream",uri)){stream.Call("write",(sbyte[])(Array)File.ReadAllBytes(path));stream.Call("close");}
                    return uri;
                }
            }catch(Exception e){Debug.LogWarning("Capture partagée : "+e.Message);return null;}
        }
#endif
    }
}
