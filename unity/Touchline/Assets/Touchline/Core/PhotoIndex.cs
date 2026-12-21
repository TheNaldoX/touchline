using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Touchline.Core
{
    // Photos de joueurs, de stades et de villes (Wikimedia Commons, licences libres). Index texte tabulé produit par
    // tools/OpenData/fetch_photos.py (format : docs/PHOTOS.md) ; les JPEG sont concaténés dans des fichiers .bin lus par accès
    // aléatoire (offset, longueur). Logique pure, sans Unity. Aucune photo sans licence libre lisible n'entre dans l'index.
    public static class PhotoLicense
    {
        // Licences acceptées : CC0, domaine public, CC BY, CC BY-SA. Les variantes NC et ND sont refusées.
        public static bool IsFree(string license)
        {
            if(string.IsNullOrWhiteSpace(license))return false;
            var l=license.Trim().ToUpperInvariant();
            foreach(var token in l.Split(new[]{' ','-','/'},StringSplitOptions.RemoveEmptyEntries))if(token=="NC"||token=="ND")return false;
            return l.StartsWith("CC0",StringComparison.Ordinal)||l.StartsWith("PUBLIC DOMAIN",StringComparison.Ordinal)||l.StartsWith("PD",StringComparison.Ordinal)
                ||l.StartsWith("CC BY",StringComparison.Ordinal)||l.StartsWith("CC-BY",StringComparison.Ordinal);
        }
    }

    public sealed class PhotoEntry
    {
        public const char PlayerKind='P',StadiumKind='S',CityKind='C';
        public char kind;
        public string key;      // identifiant de joueur ou de club du jeu
        public string qid;      // identifiant Wikidata de l'élément photographié (joueur, stade ou ville)
        public string blob;     // fichier .bin contenant le JPEG
        public long offset;
        public int length;
        public string author,license,title; // Commons : auteur, licence, titre du fichier
        public string label;    // nom du stade ou de la ville (S, C)
        public string PageUrl=>"https://commons.wikimedia.org/wiki/File:"+Uri.EscapeDataString((title??"").Replace(' ','_'));
        public string CreditLine=>"Photo : "+author+", "+license;
        // Clé de recherche dans les magasins d'images : joueur « id », stade « s:id », ville « c:id ».
        public string StoreKey=>kind==StadiumKind?"s:"+key:kind==CityKind?"c:"+key:key;
    }

    public sealed class PhotoIndex
    {
        public const string Header="#touchline-photos";
        public static readonly PhotoIndex Empty=new PhotoIndex();
        readonly Dictionary<string,PhotoEntry> byStoreKey=new Dictionary<string,PhotoEntry>();
        readonly Dictionary<string,long> blobSizes=new Dictionary<string,long>();
        public IReadOnlyDictionary<string,long> Blobs=>blobSizes;
        public int Count=>byStoreKey.Count;
        public int Rejected{get;private set;}

        public PhotoEntry Player(string id)=>Find(id);
        public PhotoEntry Stadium(string clubId)=>Find("s:"+clubId);
        public PhotoEntry City(string clubId)=>Find("c:"+clubId);
        public PhotoEntry Find(string storeKey)=>storeKey!=null&&byStoreKey.TryGetValue(storeKey,out var e)?e:null;
        public IEnumerable<PhotoEntry> All=>byStoreKey.Values;
        public int CountOf(char kind)=>byStoreKey.Values.Count(e=>e.kind==kind);

        // Lecture tolérante : ligne invalide, licence non libre, bloc non déclaré ou borne hors du fichier = ignorée (comptée dans Rejected).
        public static PhotoIndex Parse(string text)
        {
            var index=new PhotoIndex();
            if(string.IsNullOrEmpty(text))return index;
            foreach(var raw in text.Split('\n'))
            {
                var line=raw.TrimEnd('\r');
                if(line.Length==0||line[0]=='#')continue;
                var f=line.Split('\t');
                if(f[0]=="B"&&f.Length>=3){if(long.TryParse(f[2],NumberStyles.Integer,CultureInfo.InvariantCulture,out var size)&&size>0)index.blobSizes[f[1]]=size;continue;}
                if(f.Length<9||f[0].Length!=1||"PSC".IndexOf(f[0][0])<0){index.Rejected++;continue;}
                var kind=f[0][0];
                if((kind!='P'&&f.Length<10)||!long.TryParse(f[4],NumberStyles.Integer,CultureInfo.InvariantCulture,out var offset)||!int.TryParse(f[5],NumberStyles.Integer,CultureInfo.InvariantCulture,out var length)){index.Rejected++;continue;}
                var e=new PhotoEntry{kind=kind,key=f[1],qid=f[2],blob=f[3],offset=offset,length=length,author=f[6],license=f[7],title=f[8],label=f.Length>9?f[9]:null};
                if(e.key.Length==0||offset<0||length<=0||!PhotoLicense.IsFree(e.license)||string.IsNullOrWhiteSpace(e.author)||string.IsNullOrWhiteSpace(e.title)
                   ||!index.blobSizes.TryGetValue(e.blob,out var blobSize)||offset+length>blobSize){index.Rejected++;continue;}
                index.byStoreKey[e.StoreKey]=e;
            }
            return index;
        }

        // Crédits distincts (un fichier Commons n'apparaît qu'une fois), triés par auteur puis titre, filtre facultatif sur le texte.
        public List<PhotoEntry> Credits(string filter=null)
        {
            var seen=new HashSet<string>();var list=new List<PhotoEntry>();
            foreach(var e in byStoreKey.Values.OrderBy(x=>x.author,StringComparer.OrdinalIgnoreCase).ThenBy(x=>x.title,StringComparer.Ordinal).ThenBy(x=>x.StoreKey,StringComparer.Ordinal))
            {
                if(!seen.Add(e.title))continue;
                if(!string.IsNullOrWhiteSpace(filter)){var f=filter.Trim();
                    if(e.author.IndexOf(f,StringComparison.OrdinalIgnoreCase)<0&&e.title.IndexOf(f,StringComparison.OrdinalIgnoreCase)<0&&e.license.IndexOf(f,StringComparison.OrdinalIgnoreCase)<0&&(e.label==null||e.label.IndexOf(f,StringComparison.OrdinalIgnoreCase)<0))continue;}
                list.Add(e);
            }
            return list;
        }
    }
}
