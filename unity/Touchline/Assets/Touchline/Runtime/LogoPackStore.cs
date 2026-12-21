using System;
using System.Collections.Generic;
using System.IO;
using Touchline.Core;
using UnityEngine;

namespace Touchline
{
    // Lecture du « pack de logos » fourni par le joueur (Core/LogoPack, docs/LOGO_PACK.md) depuis
    // Application.persistentDataPath/logos/{ligues,diffuseurs,clubs,sponsors}. Repli : logos livrés dans Resources/Logos (club-<id>.png, ucl/uel/uecl.png).
    public static class LogoPackStore
    {
        const int MaxImageBytes=4*1024*1024; // fichier ignoré au-delà (4 Mo) : évite de bloquer l'interface
        static readonly Dictionary<string,Texture2D> cache=new Dictionary<string,Texture2D>();
        static readonly HashSet<Texture2D> owned=new HashSet<Texture2D>(); // textures créées ici (à détruire) ; celles de Resources sont partagées

        public static string Root=>Application.persistentDataPath;
        public static string FolderPath=>Path.Combine(Root,LogoPack.Folder);

        public static Texture2D Load(string kind,string id,string alias=null)
        {
            string key=kind+"|"+id+"|"+alias;
            if(cache.TryGetValue(key,out var known))return known;
            Texture2D texture=null;
            try{
                string path=LogoPack.Resolve(Root,kind,id,File.Exists,alias);
                if(path!=null&&new FileInfo(path).Length<=MaxImageBytes){
                    texture=new Texture2D(2,2,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp,name="logo-"+LogoPack.FileStem(id)};
                    if(!texture.LoadImage(File.ReadAllBytes(path))){UnityEngine.Object.Destroy(texture);texture=null;}
                    else owned.Add(texture);
                }
            }catch(Exception e){Debug.LogWarning("Pack de logos : "+e.Message);texture=null;}
            // Repli général : logos livrés (Resources/Logos). Tous les écrans passent par ici, match compris.
            if(texture==null){var resource=LogoPack.ResourceName(kind,id);if(resource!=null)texture=Resources.Load<Texture2D>(resource);}
            cache[key]=texture;return texture;
        }
        public static int Count(string kind)
        {
            try{var dir=LogoPack.KindFolder(Root,kind);return Directory.Exists(dir)?LogoPack.CountImages(Directory.GetFiles(dir)):0;}
            catch(Exception){return 0;}
        }
        // Crée les dossiers vides pour que le joueur les trouve depuis son explorateur de fichiers.
        public static bool EnsureFolders()
        {
            try{foreach(var kind in LogoPack.Kinds)Directory.CreateDirectory(LogoPack.KindFolder(Root,kind));return true;}
            catch(Exception e){Debug.LogWarning("Pack de logos : "+e.Message);return false;}
        }
        // Relit le dossier (après ajout d'images) : vide le cache.
        public static void Reload()
        {
            foreach(var t in owned)if(t!=null)UnityEngine.Object.Destroy(t);
            owned.Clear();cache.Clear();
        }
    }
}
