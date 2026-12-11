using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Donnees EA SPORTS FC 27 (jeu de donnees communautaire, usage personnel) converties vers le modele du jeu.
    // Precedence des notes : EA d'abord, EFEM seulement si EA n'a pas le joueur, modele ouvert en dernier.
    [Serializable] public class EaFcRow
    {
        public string id,common,first,last,position,alternates,club,league,nationality,foot,birth;
        public int overall,skillMoves,weakFoot;
        public string playstyles;
        // Colonnes numeriques brutes (0-100) par nom de colonne CSV.
        public Dictionary<string,int> stat=new Dictionary<string,int>();
        public string FullName=>!string.IsNullOrEmpty(common)?common:((first??"")+" "+(last??"")).Trim();
        public int Stat(string key)=>stat.TryGetValue(key,out var v)?v:0;
    }
    public static class EaFcMapping
    {
        // Cle d'attribut du jeu -> colonne EA. Les 34 attributs detailles sont repris tels quels (meme echelle 0-100).
        public static readonly (string key,string column)[] Direct=
        {
            ("acceleration","movement_acceleration"),("sprintSpeed","movement_sprint_speed"),("agility","movement_agility"),("balance","movement_balance"),("reactions","movement_reactions"),
            ("jumping","power_jumping"),("stamina","power_stamina"),("strength","power_strength"),("shotPower","power_shot_power"),("longShots","power_long_shots"),
            ("aggression","mentality_aggression"),("interceptions","mentality_interceptions"),("positioning","mentality_positioning"),("vision","mentality_vision"),("penalties","mentality_penalties"),("composure","mentality_composure"),
            ("crossing","attacking_crossing"),("finishing","attacking_finishing"),("headingAccuracy","attacking_heading_accuracy"),("shortPassing","attacking_short_passing"),("volleys","attacking_volleys"),
            ("dribbling","skill_dribbling"),("curve","skill_curve"),("freeKickAccuracy","skill_fk_accuracy"),("longPassing","skill_long_passing"),("ballControl","skill_ball_control"),
            ("defensiveAwareness","defending_awareness"),("standingTackle","defending_standing_tackle"),("slidingTackle","defending_sliding_tackle"),
            ("gkDiving","goalkeeping_diving"),("gkHandling","goalkeeping_handling"),("gkKicking","goalkeeping_kicking"),("gkPositioning","goalkeeping_positioning"),("gkReflexes","goalkeeping_reflexes"),
            // Six notes de synthese EA (carte du joueur).
            ("pac","pace"),("sho","shooting"),("pas","passing"),("dri","dribbling"),("def","defending"),("phy","physicality")
        };
        public static readonly string[] AttributeKeys=Direct.Select(d=>d.key).OrderBy(k=>k,StringComparer.Ordinal).ToArray();
        // Calibration : echelle du jeu = echelle EA (le moteur a ete calibre sur des notes EA). Pas de decalage de note.
        // AttributeSlope < 1 aplatit le profil autour de la note (parametre de calibration, 1 = valeurs EA brutes).
        public static float AttributeSlope=1f;
        public static float RatingFrom(EaFcRow r)=>Math.Max(30f,Math.Min(94f,r.overall));
        static float Clamp(float v)=>v<5?5:v>99?99:v;
        static bool IsSummary(string k)=>k=="pac"||k=="sho"||k=="pas"||k=="dri"||k=="def"||k=="phy";
        public static AttributeValue[] Attributes(EaFcRow r)
        {
            float rating=RatingFrom(r);var list=new List<AttributeValue>();
            var field=Direct.Where(d=>!IsSummary(d.key)&&!d.key.StartsWith("gk")).ToArray();
            float avg=(float)field.Average(d=>(double)r.Stat(d.column));
            foreach(var (key,col) in Direct)
            {
                float v=r.Stat(col);
                if(AttributeSlope<1f&&!IsSummary(key)&&!key.StartsWith("gk"))v=rating-1f+(v-avg)*AttributeSlope;
                list.Add(new AttributeValue{key=key,value=(float)Math.Round(Clamp(v))});
            }
            return list.OrderBy(a=>a.key,StringComparer.Ordinal).ToArray();
        }
        // Code de poste EA -> groupe du jeu (GB, DEF, MIL, ATT).
        public static string Group(string pos)
        {
            switch(pos)
            {
                case "GK":return "GB";
                case "CB":case "LB":case "RB":case "LWB":case "RWB":return "DEF";
                case "CDM":case "DM":case "CM":case "CAM":case "AM":case "LM":case "RM":return "MIL";
                default:return "ATT";
            }
        }
        public static string[] Positions(EaFcRow r)
        {
            var l=new List<string>{r.position};
            foreach(var a in (r.alternates??"").Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries))if(!l.Contains(a))l.Add(a);
            return l.ToArray();
        }
        public static string Foot(string f)=>f=="Left"?"Gauche":f=="Right"?"Droit":"";
        // dd-MM-yyyy -> yyyy-MM-dd, "" si invalide.
        public static string IsoDate(string s)
        {
            if(string.IsNullOrEmpty(s))return "";
            var t=s.Split('-');if(t.Length!=3)return "";
            return t[0].Length==4?s:t[2]+"-"+t[1]+"-"+t[0];
        }
    }
    // Potentiel : aucune colonne source. Calcule de facon deterministe (graine = hachage de l'id) :
    // marge de progression par age x force du championnat, plus un bonus quand la valeur Transfermarkt depasse
    // la valeur attendue pour la note (le marche paie un espoir), plus un ecart a graine.
    public static class PotentialModel
    {
        public const int ModelVersion=1;
        public const float MaxPotential=94f,MaxValueBonus=14f,MaxRoom=22f;
        // Note impliquee par une valeur de marche : inverse de la courbe exponentielle de OpenDataRatings.Value.
        public static float ImpliedRating(long value)=>value<=0?0f:40f+(float)(Math.Log(value/20000.0)/.17);
        // Poids du signal de valeur selon l'age : plein jusqu'a 21 ans, nul a partir de 27 ans.
        public static float ValueAgeWeight(int age)=>age<=21?1f:age>=27?0f:1f-(age-21)/6f;
        // 1 pour les 5 grands championnats, plus bas pour les autres (marge de progression moins certaine).
        public static float LeagueFactor(string league,int tier)
        {
            if(league=="eng.1"||league=="esp.1"||league=="ger.1"||league=="ita.1"||league=="fra.1")return 1f;
            return tier<=1?.92f:tier==2?.85f:.8f;
        }
        public static float Compute(string id,float rating,int age,string league,int tier,long marketValue)
        {
            if(age>=30)return rating;
            float room=OpenDataRatings.AgeGrowth(age)*LeagueFactor(league,tier);
            float u=(float)OpenDataRatings.Unit(id,31);
            float basePot=rating+room*(.35f+.3f*u);
            float bonus=0f;
            if(marketValue>0)bonus=Math.Max(0f,Math.Min(MaxValueBonus,ImpliedRating(marketValue)-rating))*ValueAgeWeight(age)*.8f;
            float pot=Math.Min(rating+MaxRoom,basePot+bonus);
            return Math.Max(rating,Math.Min(MaxPotential,(float)Math.Round(pot)));
        }
    }
    // Salaires hebdomadaires : moyenne geometrique d'une courbe de note et de la valeur Transfermarkt, puis mise a l'echelle
    // de la masse salariale du club (35 % des revenus, ordre de grandeur du jeu) : la richesse du club fixe le niveau global.
    public static class WageModel
    {
        public const double TargetWageRatio=.35,MinScale=.4,MaxScale=2.5;
        public const long MinWage=1500;
        public static double RatingCurve(float rating)=>Math.Max(MinWage,7850.0*Math.Exp(.23*(rating-70)));
        public static double Raw(float rating,long value)
        {
            double byRating=RatingCurve(rating);
            if(value<=0)return byRating;
            double byValue=Math.Max(MinWage,OpenDataRatings.Wage(value));
            return Math.Sqrt(byRating*byValue);
        }
        public static void ScaleSquad(IList<PlayerData> squad,long annualRevenue)
        {
            if(squad.Count==0)return;
            var raw=squad.Select(p=>Raw(p.rating,p.value)).ToList();double bill=raw.Sum()*52;
            double scale=annualRevenue>0?Math.Max(MinScale,Math.Min(MaxScale,TargetWageRatio*annualRevenue/bill)):1.0;
            for(int i=0;i<squad.Count;i++)squad[i].wage=Math.Max(MinWage,(long)Math.Round(raw[i]*scale/50)*50);
        }
    }
}
