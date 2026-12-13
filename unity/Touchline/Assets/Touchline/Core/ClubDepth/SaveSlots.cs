using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Touchline.Core
{
    // Emplacements de carriere : l'emplacement 1 garde le fichier historique, les suivants ont leur propre fichier ; un index
    // (touchline-slots.json) conserve les noms choisis. Aucune lecture du contenu des carrieres ici (resume : voir Runtime).
    [Serializable] public class SaveSlotInfo { public int slot;public string name; }
    [Serializable] public class SaveSlotIndex { public int active;public List<SaveSlotInfo> slots=new List<SaveSlotInfo>(); }
    public static class SaveSlots
    {
        public const int Count=5,MaxNameLength=32;
        public const string LegacyFile="touchline-unity-career.json",IndexFile="touchline-slots.json";
        public static string FileName(int slot)
        {
            if(slot<0||slot>=Count)throw new ArgumentOutOfRangeException(nameof(slot));
            return slot==0?LegacyFile:"touchline-unity-career-slot"+(slot+1)+".json";
        }
        public static string DefaultName(int slot)=>"Partie "+(slot+1);
        public static string CleanName(string name,int slot)
        {
            var chars=(name??"").Where(c=>!char.IsControl(c)).ToArray();var clean=string.Join(" ",new string(chars).Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries));
            if(clean.Length>MaxNameLength)clean=clean.Substring(0,MaxNameLength).TrimEnd();
            return clean.Length==0?DefaultName(slot):clean;
        }
        // Format texte simple (Core n'utilise aucune API Unity) : "active=N" puis "name<N>=<nom>" ; les lignes illisibles sont ignorees.
        public static SaveSlotIndex Parse(string text)
        {
            var index=new SaveSlotIndex();
            foreach(var line in (text??"").Split('\n')){
                int eq=line.IndexOf('=');if(eq<=0)continue;string key=line.Substring(0,eq).Trim(),value=line.Substring(eq+1).TrimEnd('\r');
                if(key=="active"&&int.TryParse(value,out int active))index.active=Math.Max(0,Math.Min(Count-1,active));
                else if(key.StartsWith("name",StringComparison.Ordinal)&&int.TryParse(key.Substring(4),out int slot)&&slot>=0&&slot<Count)index.slots.Add(new SaveSlotInfo{slot=slot,name=CleanName(value,slot)});
            }
            return index;
        }
        public static string Serialize(SaveSlotIndex index)=>"active="+index.active+"\n"+string.Concat(index.slots.OrderBy(s=>s.slot).Select(s=>"name"+s.slot+"="+CleanName(s.name,s.slot)+"\n"));
        public static SaveSlotIndex Load(string directory)
        {
            try{string path=Path.Combine(directory,IndexFile);if(File.Exists(path))return Parse(File.ReadAllText(path));}catch(Exception){}
            return new SaveSlotIndex();
        }
        public static void Save(string directory,SaveSlotIndex index)
        {
            Directory.CreateDirectory(directory);string path=Path.Combine(directory,IndexFile),temp=path+".tmp";
            File.WriteAllText(temp,Serialize(index));if(File.Exists(path))File.Replace(temp,path,null);else File.Move(temp,path);
        }
        public static string NameOf(SaveSlotIndex index,int slot)=>index.slots.FirstOrDefault(s=>s.slot==slot)?.name??DefaultName(slot);
        public static void Rename(SaveSlotIndex index,int slot,string name)
        {
            var info=index.slots.FirstOrDefault(s=>s.slot==slot);if(info==null){info=new SaveSlotInfo{slot=slot};index.slots.Add(info);}info.name=CleanName(name,slot);
        }
        public static bool Exists(string directory,int slot)=>File.Exists(Path.Combine(directory,FileName(slot)));
        // Supprime la carriere, sa copie de secours et ses restes ; le nom revient au nom par defaut.
        public static void Delete(string directory,SaveSlotIndex index,int slot)
        {
            string file=FileName(slot);
            foreach(var path in Directory.GetFiles(directory,file+"*")){string tail=Path.GetFileName(path).Substring(file.Length);if(tail.Length==0||tail==".backup"||tail==".tmp"||tail.StartsWith(".invalid-",StringComparison.Ordinal))File.Delete(path);}
            index.slots.RemoveAll(s=>s.slot==slot);
        }
        public static string Summary(string club,string manager,DateTime date,string detail=null)=>club+" · "+manager+" · "+date.ToString("dd MMM yyyy",System.Globalization.CultureInfo.GetCultureInfo("fr-FR"))+(string.IsNullOrEmpty(detail)?"":" · "+detail);
    }
}
