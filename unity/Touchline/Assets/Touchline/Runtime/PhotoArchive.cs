using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Touchline.Core;
using UnityEngine;
using UnityEngine.Networking;

namespace Touchline
{
    // Accès aux archives de photos (StreamingAssets/Photos/*.bin, index : Resources/Data/photos-index, docs/PHOTOS.md).
    // Hors Android, StreamingAssets est un dossier : lecture directe par FileStream (accès aléatoire).
    // Sur Android, StreamingAssets est dans l'APK et n'est lisible que par UnityWebRequest (doc Unity) : chaque archive est copiée
    // une fois dans persistentDataPath/photos (DownloadHandlerFile, sans passer par la mémoire), puis lue par accès aléatoire.
    // Tant que la copie n'est pas finie, les photos sont simplement absentes (repli : initiales, pas de bandeau).
    public static class PhotoArchive
    {
        public const string Folder="Photos";
        static PhotoIndex index;
        static readonly Dictionary<string,string> ready=new Dictionary<string,string>();
        static readonly HashSet<string> copying=new HashSet<string>(),failed=new HashSet<string>();

        public static PhotoIndex Index
        {
            get
            {
                if(index==null){var asset=Resources.Load<TextAsset>("Data/photos-index");index=asset==null?PhotoIndex.Empty:PhotoIndex.Parse(asset.text);}
                return index;
            }
        }
        // Pour les tests et les captures : remplace l'index chargé.
        public static void UseIndex(PhotoIndex value){index=value;}

        static string CopyFolder=>Path.Combine(Application.persistentDataPath,"photos");
        static bool NeedsCopy=>Application.platform==RuntimePlatform.Android;

        public static bool IsReady(string blob)=>ready.ContainsKey(blob);
        public static bool HasFailed(string blob)=>failed.Contains(blob);

        // Démarre (une seule fois par archive) la mise à disposition de l'archive. À appeler depuis un MonoBehaviour actif.
        public static IEnumerator Prepare(string blob)
        {
            if(ready.ContainsKey(blob)||failed.Contains(blob))yield break;
            if(!NeedsCopy)
            {
                string path=Path.Combine(Application.streamingAssetsPath,Folder,blob);
                if(File.Exists(path))ready[blob]=path;else failed.Add(blob);
                yield break;
            }
            if(!copying.Add(blob)){while(copying.Contains(blob))yield return null;yield break;}
            string target=Path.Combine(CopyFolder,blob);
            long expected=Index.Blobs.TryGetValue(blob,out var size)?size:-1;
            bool ok=false;
            try{Directory.CreateDirectory(CopyFolder);ok=File.Exists(target)&&expected>0&&new FileInfo(target).Length==expected;}catch(Exception e){Debug.LogWarning("Photos : "+e.Message);}
            if(!ok)
            {
                string temp=target+".part";
                try{if(File.Exists(temp))File.Delete(temp);}catch(Exception){}
                using(var request=new UnityWebRequest(Application.streamingAssetsPath+"/"+Folder+"/"+blob,UnityWebRequest.kHttpVerbGET))
                {
                    request.downloadHandler=new DownloadHandlerFile(temp){removeFileOnAbort=true};
                    yield return request.SendWebRequest();
                    ok=request.result==UnityWebRequest.Result.Success;
                    if(!ok)Debug.LogWarning("Photos : copie de "+blob+" impossible : "+request.error);
                }
                if(ok)
                {
                    try{if(File.Exists(target))File.Delete(target);File.Move(temp,target);ok=expected<=0||new FileInfo(target).Length==expected;}
                    catch(Exception e){Debug.LogWarning("Photos : "+e.Message);ok=false;}
                }
            }
            if(ok)ready[blob]=target;else failed.Add(blob);
            copying.Remove(blob);
        }
        // Une copie interrompue (coroutine arrêtée) ne doit pas bloquer les lectures suivantes.
        public static void AbortCopies(){copying.Clear();}
        public static void Reset(){ready.Clear();copying.Clear();failed.Clear();index=null;}

        // Lit les octets JPEG d'une entrée (null si l'archive n'est pas prête ou si la lecture échoue).
        public static byte[] Read(PhotoEntry entry)
        {
            if(entry==null||!ready.TryGetValue(entry.blob,out var path))return null;
            try
            {
                using(var stream=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read))
                {
                    if(entry.offset+entry.length>stream.Length)return null;
                    var bytes=new byte[entry.length];stream.Seek(entry.offset,SeekOrigin.Begin);
                    int done=0;while(done<bytes.Length){int n=stream.Read(bytes,done,bytes.Length-done);if(n<=0)return null;done+=n;}
                    return bytes;
                }
            }
            catch(Exception e){Debug.LogWarning("Photos : "+e.Message);return null;}
        }
    }
}
