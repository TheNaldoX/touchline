using System;
using System.Collections;
using System.Collections.Generic;
using Touchline.Core;
using UnityEngine;
using UnityEngine.Networking;

namespace Touchline
{
    public sealed class PortraitStore : MonoBehaviour
    {
        const int CacheLimit=24,VenueCacheLimit=4,ConcurrentLimit=3; // joueurs (160 px) et lieux (640x360, plus lourds) comptés à part
        [Serializable] class Entry { public string player,file,author,license; }
        [Serializable] class Catalog { public Entry[] entries; }
        sealed class LoadRequest
        {
            public string id,file;public PhotoEntry entry;
            public UnityWebRequest request;
            public readonly List<Action<Texture2D>> callbacks=new List<Action<Texture2D>>();
        }
        readonly Dictionary<string,Texture2D> cache=new Dictionary<string,Texture2D>();
        readonly LinkedList<string> recent=new LinkedList<string>();
        readonly Dictionary<string,LoadRequest> pending=new Dictionary<string,LoadRequest>();
        readonly Dictionary<string,LoadRequest> active=new Dictionary<string,LoadRequest>();
        readonly Queue<LoadRequest> queue=new Queue<LoadRequest>();
        Dictionary<string,string> files,credits;Dictionary<string,PhotoEntry> photos;
        bool destroyed,cancelling,pumping;
        public int CachedCount=>cache.Count;
        public int ActiveLoadCount=>active.Count;
        public int PendingLoadCount=>pending.Count;
        // Profile actual reads and decodes, rather than counting subscribers.
        public int RequestsStarted { get; private set; }
        public int TexturesDecoded { get; private set; }
        public bool Contains(string id){EnsureCatalog();return id!=null&&(photos.ContainsKey(id)||files.ContainsKey(id));}
        // Entrée d'index (photo embarquée : joueur « id », stade « s:id », ville « c:id »), ou null.
        public PhotoEntry PhotoOf(string id){EnsureCatalog();return id!=null&&photos.TryGetValue(id,out var e)?e:null;}
        static bool IsVenue(string id)=>id.Length>2&&id[1]==':'&&(id[0]=='s'||id[0]=='c');
        // Credit de la photo (Wikimedia Commons), ou null.
        public string Credit(string id){EnsureCatalog();if(id==null)return null;if(photos.TryGetValue(id,out var e))return e.CreditLine;return credits.TryGetValue(id,out var c)?c:null;}
        void EnsureCatalog()
        {
            if(photos==null){photos=new Dictionary<string,PhotoEntry>();foreach(var photo in PhotoArchive.Index.All)photos[photo.StoreKey]=photo;}
            if(files!=null)return;
            files=new Dictionary<string,string>();credits=new Dictionary<string,string>();
            var data=Resources.Load<TextAsset>("Data/portraits");
            var entries=data==null?null:JsonUtility.FromJson<Catalog>(data.text)?.entries;
            if(entries==null)return;
            foreach(var entry in entries)
                if(entry!=null&&!string.IsNullOrEmpty(entry.player)&&!string.IsNullOrEmpty(entry.file)){files[entry.player]=entry.file;if(!string.IsNullOrEmpty(entry.author))credits[entry.player]="Photo : "+entry.author+", "+entry.license;}
        }
        public void Load(string id,Action<Texture2D> complete)
        {
            if(complete==null)return;
            if(destroyed||cancelling||!isActiveAndEnabled){Notify(complete,null);return;}
            EnsureCatalog();
            if(string.IsNullOrEmpty(id)){Notify(complete,null);return;}
            if(cache.TryGetValue(id,out var texture))
            {
                if(texture!=null){recent.Remove(id);recent.AddLast(id);Notify(complete,texture);return;}
                cache.Remove(id);recent.Remove(id);
            }
            if(pending.TryGetValue(id,out var existing)){existing.callbacks.Add(complete);return;}
            photos.TryGetValue(id,out var entry);string file=null;
            if(entry==null&&!files.TryGetValue(id,out file)){Notify(complete,null);return;}
            var load=new LoadRequest{id=id,file=file,entry=entry};load.callbacks.Add(complete);
            pending.Add(id,load);queue.Enqueue(load);Pump();
        }
        void Pump()
        {
            if(pumping||destroyed||cancelling||!isActiveAndEnabled)return;
            pumping=true;
            try
            {
                while(active.Count<ConcurrentLimit&&queue.Count>0&&!destroyed&&!cancelling&&isActiveAndEnabled)
                {
                    var load=queue.Dequeue();if(!IsPending(load))continue;
                    active.Add(load.id,load);StartCoroutine(Read(load));
                }
            }
            finally{pumping=false;}
        }
        bool IsPending(LoadRequest load)=>pending.TryGetValue(load.id,out var current)&&ReferenceEquals(current,load);
        IEnumerator Read(LoadRequest load)
        {
            // Android StreamingAssets live inside the APK; provider URLs from
            // the import report are never requested by the game.
            if(load.entry!=null){yield return ReadArchive(load);yield break;}
            UnityWebRequestAsyncOperation operation=null;
            try
            {
                string path=Application.streamingAssetsPath+"/Portraits/"+load.file;
                string url=path.Contains("://")?path:new Uri(path).AbsoluteUri;
                load.request=UnityWebRequestTexture.GetTexture(url,true);
                operation=load.request.SendWebRequest();RequestsStarted++;
            }
            catch(Exception){DisposeRequest(load);}
            if(operation==null){Finish(load,null);yield break;}
            yield return operation;
            if(!IsPending(load)){DisposeRequest(load);yield break;}
            Texture2D texture=null;
            try
            {
                if(load.request.result==UnityWebRequest.Result.Success)
                {
                    texture=DownloadHandlerTexture.GetContent(load.request);
                    if(texture!=null){texture.name="Portrait "+load.id;TexturesDecoded++;}
                }
            }
            catch(Exception){if(texture!=null)Destroy(texture);texture=null;}
            DisposeRequest(load);Finish(load,texture);
        }
        // Photo embarquée : archive .bin lue par accès aléatoire (copiée au premier usage sur Android, voir PhotoArchive).
        IEnumerator ReadArchive(LoadRequest load)
        {
            var blob=load.entry.blob;
            if(!PhotoArchive.IsReady(blob)&&!PhotoArchive.HasFailed(blob))yield return PhotoArchive.Prepare(blob);
            if(!IsPending(load)){yield break;}
            Texture2D texture=null;
            var bytes=PhotoArchive.IsReady(blob)?PhotoArchive.Read(load.entry):null;
            if(bytes!=null)
            {
                try
                {
                    texture=new Texture2D(2,2,TextureFormat.RGB24,false){wrapMode=TextureWrapMode.Clamp,name="Photo "+load.id};
                    if(!texture.LoadImage(bytes,true)){Destroy(texture);texture=null;}else TexturesDecoded++;
                }
                catch(Exception){if(texture!=null)Destroy(texture);texture=null;}
            }
            Finish(load,texture);
        }
        // Libère une photo (fermeture d'une fiche) : la texture est détruite, elle sera relue si on la redemande.
        public void Release(string id)
        {
            if(id==null||pending.ContainsKey(id))return;
            if(cache.TryGetValue(id,out var texture)){cache.Remove(id);recent.Remove(id);if(texture!=null)Destroy(texture);}
        }
        void Evict(bool venues,int limit)
        {
            int count=0;foreach(var key in recent)if(IsVenue(key)==venues)count++;
            for(var node=recent.First;node!=null&&count>limit;)
            {
                var next=node.Next;
                if(IsVenue(node.Value)==venues){string key=node.Value;recent.Remove(node);if(cache.TryGetValue(key,out var old)&&old!=null)Destroy(old);cache.Remove(key);count--;}
                node=next;
            }
        }
        void Finish(LoadRequest load,Texture2D texture)
        {
            if(!IsPending(load)){if(texture!=null)Destroy(texture);return;}
            pending.Remove(load.id);active.Remove(load.id);
            if(texture!=null)
            {
                cache.Add(load.id,texture);recent.AddLast(load.id);
                Evict(false,CacheLimit);Evict(true,VenueCacheLimit);
            }
            var callbacks=load.callbacks.ToArray();load.callbacks.Clear();
            foreach(var callback in callbacks)Notify(callback,destroyed||!isActiveAndEnabled?null:texture);
            Pump();
        }
        static void Notify(Action<Texture2D> callback,Texture2D texture)
        {
            // One detached UI subscriber cannot starve the other subscribers
            // or leave the next queued portrait waiting forever.
            try{callback(texture);}catch(Exception error){Debug.LogException(error);}
        }
        static void DisposeRequest(LoadRequest load)
        {
            var request=load.request;load.request=null;if(request==null)return;
            try{if(!request.isDone)request.Abort();}finally{request.Dispose();}
        }
        void CancelPending()
        {
            if(cancelling)return;
            cancelling=true;
            var loads=new List<LoadRequest>(pending.Values);
            pending.Clear();active.Clear();queue.Clear();StopAllCoroutines();PhotoArchive.AbortCopies();
            try
            {
                foreach(var load in loads)
                {
                    DisposeRequest(load);
                    var callbacks=load.callbacks.ToArray();load.callbacks.Clear();
                    foreach(var callback in callbacks)Notify(callback,null);
                }
            }
            finally{cancelling=false;}
        }
        void OnDisable(){CancelPending();}
        void OnDestroy()
        {
            destroyed=true;CancelPending();
            foreach(var texture in cache.Values)if(texture!=null)Destroy(texture);
            cache.Clear();recent.Clear();
        }
    }
}
