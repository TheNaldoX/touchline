using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Notes EFEM.club utilisees avec l'accord de l'auteur du site (accord recu par e-mail par le proprietaire du projet, decembre 2026).
    // Les valeurs EFEM sont sur 0-100. Le tableau key/value porte les attributs EFEM bruts (cles EFEM : finishing, longshots, pace...).
    [Serializable] public class EfemPlayer
    {
        public string id;                       // identifiant du joueur dans le jeu
        public float ca,pa;                     // capacite actuelle et potentielle EFEM (0-100)
        public float left,right;                // pied faible/fort EFEM (1-20), 0 si inconnu
        public AttributeValue[] attrs;
    }
    [Serializable] public class EfemFile { public EfemPlayer[] players; }
    public static class EfemRatings
    {
        // Echelle : droite de regression CA EFEM -> note du jeu, ajustee pour conserver moyenne et ecart-type des notes
        // des joueurs apparies (tools/OpenData/Importer l'affiche, voir docs/open-data.md).
        public const float CaMean=76.8f,CaSd=4.7f,RatingMean=75.7f,RatingSd=5.2f;
        public static float ToRating(float ca)=>Math.Max(30f,Math.Min(94f,(float)Math.Round(RatingMean+(ca-CaMean)*RatingSd/CaSd)));
        // Attribut de jeu -> formule sur les attributs EFEM (moyenne ponderee).
        static readonly Dictionary<string,(string key,float w)[]> Map=new Dictionary<string,(string,float)[]>
        {
            {"acceleration",new[]{("acceleration",1f)}},{"sprintSpeed",new[]{("pace",1f)}},{"agility",new[]{("agility",1f)}},{"jumping",new[]{("jumpingReach",1f)}},
            {"stamina",new[]{("stamina",1f)}},{"strength",new[]{("strength",1f)}},{"aggression",new[]{("aggression",1f)}},{"balance",new[]{("balance",1f)}},
            {"ballControl",new[]{("firstTouch",1f),("technique",1f)}},{"composure",new[]{("composure",1f)}},{"crossing",new[]{("crossing",1f)}},
            {"curve",new[]{("technique",2f),("crossing",1f),("freekicks",1f)}},{"dribbling",new[]{("dribbling",1f)}},{"finishing",new[]{("finishing",1f)}},
            {"freeKickAccuracy",new[]{("freekicks",1f)}},{"gkDiving",new[]{("reflexes",1f),("oneVsOne",1f)}},{"gkHandling",new[]{("handling",1f)}},
            {"gkKicking",new[]{("kicking",1f),("throwing",1f)}},{"gkPositioning",new[]{("commandOfArea",1f),("anticipation",1f)}},{"gkReflexes",new[]{("reflexes",1f)}},
            {"headingAccuracy",new[]{("heading",1f)}},{"interceptions",new[]{("anticipation",1f),("positioning",1f)}},
            {"defensiveAwareness",new[]{("marking",1f),("positioning",1f),("concentration",1f)}},{"longPassing",new[]{("passing",1f),("vision",1f)}},
            {"shortPassing",new[]{("passing",2f),("firstTouch",1f)}},{"longShots",new[]{("longshots",1f)}},{"penalties",new[]{("penalties",1f)}},
            {"positioning",new[]{("offTheBall",1f)}},{"reactions",new[]{("anticipation",1f),("concentration",1f)}},
            {"shotPower",new[]{("longshots",3f),("strength",1f),("technique",1f)}},{"slidingTackle",new[]{("tackling",2f),("bravery",1f)}},
            {"standingTackle",new[]{("tackling",1f)}},{"vision",new[]{("vision",1f)}},{"volleys",new[]{("finishing",1f),("technique",1f)}}
        };
        // Pente : ecart de l'attribut a la CA EFEM conserve, autour de la nouvelle note.
        const float ProfileSlope=.9f;
        public static bool Apply(PlayerData p,EfemPlayer e)
        {
            if(p==null||e==null||e.ca<=0)return false;
            var src=new Dictionary<string,float>();foreach(var a in e.attrs??new AttributeValue[0])src[a.key]=a.value;
            float rating=ToRating(e.ca);
            var map=new Dictionary<string,float>();
            foreach(var kv in Map)
            {
                float sum=0,w=0;foreach(var (k,wt) in kv.Value)if(src.TryGetValue(k,out var v)){sum+=v*wt;w+=wt;}
                if(w>0)map[kv.Key]=Clamp(rating+(sum/w-e.ca)*ProfileSlope);
            }
            if(map.Count<20)return false;
            float M(params string[] ks){var v=ks.Where(map.ContainsKey).Select(k=>map[k]).ToList();return v.Count==0?rating:(float)Math.Round(v.Average());}
            map["pac"]=M("acceleration","sprintSpeed");map["sho"]=M("finishing","shotPower","longShots","positioning");
            map["pas"]=M("shortPassing","longPassing","vision","crossing");map["dri"]=M("dribbling","agility","balance","ballControl");
            map["def"]=M("interceptions","defensiveAwareness","standingTackle","slidingTackle");map["phy"]=M("strength","stamina","aggression","jumping");
            p.attributes=map.OrderBy(kv=>kv.Key,StringComparer.Ordinal).Select(kv=>new AttributeValue{key=kv.Key,value=(float)Math.Round(kv.Value)}).ToArray();
            p.rating=rating;
            p.potential=Math.Max(rating,Math.Min(94f,ToRating(Math.Max(e.pa,e.ca))));
            if(string.IsNullOrEmpty(p.preferredFoot)&&e.left>0&&e.right>0&&Math.Abs(e.left-e.right)>=6)p.preferredFoot=e.right>e.left?"Droit":"Gauche";
            return true;
        }
        static float Clamp(float v)=>v<5?5:v>99?99:v;
    }
}
