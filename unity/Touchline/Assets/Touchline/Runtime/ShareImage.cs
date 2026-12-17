using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.UIElements;

namespace Touchline
{
    // Export en image PNG d'un arbre UI Toolkit rendu hors écran (PanelSettings.targetTexture), puis feuille de partage Android
    // (Intent ACTION_SEND par AndroidJavaObject, image écrite dans MediaStore : aucun FileProvider ni permission de stockage).
    public static class ShareImage
    {
        public const int CardWidth=1080,CardHeight=1350;   // 4:5, lisible dans les réseaux sociaux
        const int SettleFrames=3;                           // images pour que la mise en page et les textures de police soient prêtes
        public static readonly Color Background=new Color32(10,15,28,255),Panel=new Color32(19,27,48,255),Accent=new Color32(198,244,50,255),Text=new Color32(242,245,250,255),Muted=new Color32(152,162,184,255);

        public static IEnumerator Render(Action<VisualElement> build,int width,int height,Action<byte[]> done)
        {
            var host=new GameObject("ShareRender");var texture=new RenderTexture(width,height,24,RenderTextureFormat.ARGB32);texture.Create();
            var settings=UnityEngine.Object.Instantiate(Resources.Load<PanelSettings>("TouchlinePanel"));
            settings.targetTexture=texture;settings.scaleMode=PanelScaleMode.ConstantPixelSize;settings.scale=1;settings.clearColor=true;settings.colorClearValue=Background;
            var document=host.AddComponent<UIDocument>();document.panelSettings=settings;
            yield return null;
            byte[] png=null;Texture2D image=null;
            try{
                var root=document.rootVisualElement;root.styleSheets.Add(Resources.Load<StyleSheet>("UI/Touchline"));root.styleSheets.Add(Resources.Load<StyleSheet>("UI/TouchlineTheme"));
                root.style.width=width;root.style.height=height;root.style.backgroundColor=Background;build(root);
            }catch(Exception error){Debug.LogWarning("Carte de partage : "+error.Message);}
            for(int i=0;i<SettleFrames;i++)yield return null;
            yield return new WaitForEndOfFrame();
            try{
                var previous=RenderTexture.active;RenderTexture.active=texture;
                image=new Texture2D(width,height,TextureFormat.RGBA32,false);image.ReadPixels(new Rect(0,0,width,height),0,0);image.Apply();RenderTexture.active=previous;
                png=image.EncodeToPNG();
            }catch(Exception error){Debug.LogWarning("Capture de la carte : "+error.Message);}
            if(image!=null)UnityEngine.Object.Destroy(image);texture.Release();UnityEngine.Object.Destroy(texture);UnityEngine.Object.Destroy(settings);UnityEngine.Object.Destroy(host);
            done(png);
        }

        // Écrit le PNG dans persistentDataPath/partages (aussi utile hors Android) et renvoie son chemin.
        public static string Save(byte[] png,string name)
        {
            var directory=Path.Combine(Application.persistentDataPath,"partages");Directory.CreateDirectory(directory);
            var path=Path.Combine(directory,name+".png");File.WriteAllBytes(path,png);return path;
        }

        // Ouvre la feuille de partage Android ; renvoie false hors Android ou en cas d'échec (l'image reste enregistrée).
        public static bool OpenShareSheet(byte[] png,string name,string text)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try{
                using(var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using(var activity=player.GetStatic<AndroidJavaObject>("currentActivity"))
                using(var resolver=activity.Call<AndroidJavaObject>("getContentResolver"))
                using(var values=new AndroidJavaObject("android.content.ContentValues"))
                using(var media=new AndroidJavaClass("android.provider.MediaStore$Images$Media"))
                using(var collection=media.GetStatic<AndroidJavaObject>("EXTERNAL_CONTENT_URI")){
                    values.Call<AndroidJavaObject>("put","_display_name",name+".png");values.Call<AndroidJavaObject>("put","mime_type","image/png");values.Call<AndroidJavaObject>("put","relative_path","Pictures/Touchline");
                    using(var uri=resolver.Call<AndroidJavaObject>("insert",collection,values)){
                        if(uri==null)return false;
                        using(var stream=resolver.Call<AndroidJavaObject>("openOutputStream",uri)){stream.Call("write",(sbyte[])(Array)png);stream.Call("close");}
                        using(var intent=new AndroidJavaObject("android.content.Intent","android.intent.action.SEND"))
                        using(var intentClass=new AndroidJavaClass("android.content.Intent")){
                            intent.Call<AndroidJavaObject>("setType","image/png");intent.Call<AndroidJavaObject>("putExtra","android.intent.extra.STREAM",uri);
                            if(!string.IsNullOrEmpty(text))intent.Call<AndroidJavaObject>("putExtra","android.intent.extra.TEXT",text);
                            intent.Call<AndroidJavaObject>("addFlags",1);   // FLAG_GRANT_READ_URI_PERMISSION
                            using(var chooser=intentClass.CallStatic<AndroidJavaObject>("createChooser",intent,"Partager avec"))activity.Call("startActivity",chooser);
                        }
                    }
                }
                return true;
            }catch(Exception error){Debug.LogWarning("Partage Android : "+error.Message);return false;}
#else
            return false;
#endif
        }
    }
}
