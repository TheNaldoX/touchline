using System;
using System.IO;
using UnityEngine;
using Touchline.Core;

namespace Touchline
{
    // Fichier de surcharge de l'éditeur : persistentDataPath/overrides.json (JSON de DatabaseOverrides). Appliqué à la base d'une nouvelle carrière
    // (copie du JSON conservée dans Career.dbOverrides pour recharger la même base) ; jamais à une carrière existante sans cette copie.
    public static class OverridesStore
    {
        public const string FileName="overrides.json";
        public static string FilePath=>Path.Combine(Application.persistentDataPath,FileName);

        public static DatabaseOverrides Read()
        {
            try{if(File.Exists(FilePath))return JsonUtility.FromJson<DatabaseOverrides>(File.ReadAllText(FilePath))??new DatabaseOverrides();}
            catch(Exception error){Debug.LogWarning("Surcharge illisible : "+error.Message);}
            return new DatabaseOverrides();
        }
        public static string Json()
        {
            try{return File.Exists(FilePath)?File.ReadAllText(FilePath):"";}catch(Exception){return "";}
        }
        public static void Write(DatabaseOverrides overrides)
        {
            Directory.CreateDirectory(Application.persistentDataPath);
            var temporary=FilePath+".tmp";File.WriteAllText(temporary,JsonUtility.ToJson(overrides,true));
            if(File.Exists(FilePath))File.Delete(FilePath);File.Move(temporary,FilePath);
        }
        public static void Reset(){try{if(File.Exists(FilePath))File.Delete(FilePath);}catch(Exception){}ClubKitCatalogue.Overrides=null;}
        public static bool IsEmpty(DatabaseOverrides o)=>o==null||o.players.Count+o.clubs.Count+o.created.Count==0;

        // Applique le JSON à la base (rien si vide ou invalide : la base reste intacte) et branche les tenues modifiées. Renvoie true si appliqué.
        public static bool Apply(Database db,string json)
        {
            if(db==null||string.IsNullOrEmpty(json))return false;
            try{
                var o=JsonUtility.FromJson<DatabaseOverrides>(json);if(IsEmpty(o))return false;
                var errors=o.Validate(db);if(errors.Count>0){Debug.LogWarning("Surcharge refusée : "+errors[0]+(errors.Count>1?" (+"+(errors.Count-1)+")":""));return false;}
                ClubKitCatalogue.Overrides=o.Apply(db);return true;
            }catch(Exception error){Debug.LogWarning("Surcharge ignorée : "+error.Message);return false;}
        }
    }
}
