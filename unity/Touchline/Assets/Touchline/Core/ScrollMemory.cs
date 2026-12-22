using System.Collections.Generic;

namespace Touchline.Core
{
    // Positions de défilement par écran et par liste (logique pure, lue par Runtime/ScrollKeeper.cs).
    // Une liste est identifiée par son nom ou ses classes, jamais par son rang global dans l'écran : une liste qui
    // apparaît ou disparaît (bandeau, filtre, fiche) ne décale plus la position des autres.
    public sealed class ScrollMemory
    {
        public struct Place{public float x,y,maxY;public string format;}
        readonly Dictionary<string,Dictionary<string,Place>> pages=new Dictionary<string,Dictionary<string,Place>>();
        public void Clear()=>pages.Clear();
        public void Remember(string page,string list,string format,float x,float y,float maxY)
        {
            if(!pages.TryGetValue(page,out var lists))pages[page]=lists=new Dictionary<string,Place>();
            lists[list]=new Place{x=x,y=y,maxY=maxY,format=format};
        }
        public bool TryGet(string page,string list,out Place place){place=default;return pages.TryGetValue(page,out var lists)&&lists.TryGetValue(list,out place);}
        // Même format : position exacte. Pli ou dépli : les lignes n'ont plus la même hauteur, on garde la proportion parcourue.
        public static float TargetY(Place place,string format,float maxY)=>
            place.format==format||place.maxY<=0||maxY<=0?place.y:System.Math.Min(1f,place.y/place.maxY)*maxY;
        // Identifiant stable d'une liste ; `seen` compte les listes de même signature dans l'écran en cours de lecture.
        public static string Identify(string name,IEnumerable<string> classes,Dictionary<string,int> seen)
        {
            string signature=string.IsNullOrEmpty(name)?"."+string.Join(".",classes):"#"+name;
            seen.TryGetValue(signature,out int rank);seen[signature]=rank+1;return rank==0?signature:signature+"@"+rank;
        }
    }
}
