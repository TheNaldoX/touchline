using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Supporteurs : groupes aux goûts distincts, affluence par match, abonnés, boutique et objectifs de sponsors.
    public static class FrontOfficeFans
    {
        public const float NeutralMood=70,NeutralReputation=70,NeutralPointsPerMatch=1.4f; // valeurs sans effet sur l'affluence
        public const float MoodAttendance=.003f;        // occupation par point d'humeur
        public const float ReputationAttendance=.0015f; // occupation par point de réputation
        public const float FormAttendance=.03f;         // occupation par point/match au-dessus de la normale
        public const float TitleAttendance=.015f;       // occupation par titre récent (3 maximum)
        public const int RecentTitleYears=5,MaxCountedTitles=3,MinMatchesForForm=3;
        public const float MinAttendanceBonus=-.20f,MaxAttendanceBonus=.10f;
        public const float AttendanceNoise=.03f;        // variation aléatoire par match (+/- 3 %)
        public const float PriceShock=40,MaxPriceShock=15; // humeur perdue par hausse de prix relative
        public const float MatchMoodStep=.6f,MoodDrift=.12f,MonthlyResultStep=1.2f,MonthlyPriceStep=12f;
        public const float FormSmoothing=.2f;           // lissage des points par match

        public static List<SupporterGroup> DefaultGroups()=>new List<SupporterGroup>{
            new SupporterGroup{id="ultras",name="Les Ultras",share=.25f,priceSensitivity=1.4f,resultSensitivity=1.6f,traditionSensitivity=.6f},
            new SupporterGroup{id="familles",name="Familles et jeunes",share=.30f,priceSensitivity=1.8f,resultSensitivity=.6f,traditionSensitivity=.4f},
            new SupporterGroup{id="historiques",name="Abonnés historiques",share=.30f,priceSensitivity=.8f,resultSensitivity=1.0f,traditionSensitivity=1.8f},
            new SupporterGroup{id="entreprises",name="Loges et entreprises",share=.15f,priceSensitivity=.3f,resultSensitivity=1.0f,traditionSensitivity=.5f}};

        public static float AggregateMood(List<SupporterGroup> groups)
        {
            if(groups==null||groups.Count==0)return NeutralMood;
            float total=groups.Sum(g=>g.share);return total<=0?NeutralMood:groups.Sum(g=>g.mood*g.share)/total;
        }
        public static SupporterGroup Group(FrontOfficeState s,string id)=>s.groups.FirstOrDefault(g=>g.id==id);

        // Réaction immédiate à une hausse de prix : chaque groupe selon sa sensibilité (une baisse apaise un peu).
        public static void OnPriceChange(List<SupporterGroup> groups,int oldPrice,int newPrice)
        {
            if(oldPrice<=0||newPrice==oldPrice)return;float rise=(newPrice-oldPrice)/(float)oldPrice;
            foreach(var g in groups){float change=rise>0?-Math.Min(MaxPriceShock,rise*PriceShock*g.priceSensitivity):Math.Min(MaxPriceShock/3,-rise*PriceShock*g.priceSensitivity*.3f);g.mood=Mathx.Clamp(g.mood+change,0,100);}
        }
        // Résultat d'un match : victoire +, défaite -, selon la passion de chaque groupe.
        public static void OnMatch(List<SupporterGroup> groups,int points)
        {
            float step=points==3?MatchMoodStep:points==0?-MatchMoodStep:0;
            foreach(var g in groups)g.mood=Mathx.Clamp(g.mood+step*g.resultSensitivity,0,100);
        }
        public static void OnTitle(List<SupporterGroup> groups){foreach(var g in groups)g.mood=Mathx.Clamp(g.mood+12*g.resultSensitivity,0,100);}
        // Naming ou nouveau stade : les traditionalistes réagissent plus fort.
        public static void OnTradition(List<SupporterGroup> groups,float amount)
        {
            foreach(var g in groups)g.mood=Mathx.Clamp(g.mood+amount*g.traditionSensitivity,0,100);
        }
        public static void MonthlyMood(List<SupporterGroup> groups,float priceRatio,float pointsPerMatch)
        {
            foreach(var g in groups){
                float m=g.mood+(pointsPerMatch-NeutralPointsPerMatch)*MonthlyResultStep*g.resultSensitivity-Math.Max(0,priceRatio-1)*MonthlyPriceStep*g.priceSensitivity;
                m+=(NeutralMood-m)*MoodDrift;g.mood=Mathx.Clamp(m,0,100);
            }
        }

        // Bonus d'affluence ajouté à l'occupation existante ; nul pour un club neutre (aucun changement sur les anciens cas).
        public static float AttendanceBonus(float fanMood,float reputation,float pointsPerMatch,int matches,int recentTitles)
        {
            float form=matches>=MinMatchesForForm?(pointsPerMatch-NeutralPointsPerMatch)*FormAttendance:0;
            float b=(fanMood-NeutralMood)*MoodAttendance+(reputation-NeutralReputation)*ReputationAttendance+form+Math.Min(MaxCountedTitles,recentTitles)*TitleAttendance;
            return Mathx.Clamp(b,MinAttendanceBonus,MaxAttendanceBonus);
        }
        public static int Attendance(int capacity,float occupancy,ref uint seed)
        {
            float noise=(FrontOfficeRng.Next(ref seed)-.5f)*2*AttendanceNoise;
            return (int)Math.Min(capacity,Math.Max(0,capacity*Mathx.Clamp(occupancy+noise,.05f,1f)));
        }
        public static float SmoothPoints(float previous,int points)=>previous+(points-previous)*FormSmoothing;

        // ---- abonnés réseaux sociaux ----
        public const float FollowersPerEuro=.01f;       // 1 abonné pour 100 € de recettes annuelles
        public const float BaseGrowth=.004f,PointsGrowth=.004f,TitleGrowth=.08f,MoodGrowth=.0002f;
        public static long InitialFollowers(long revenue,float reputation)=>(long)(revenue*FollowersPerEuro*(.5f+reputation/140f));
        public static long NextFollowers(long followers,float pointsPerMatch,bool title,float fanMood,ref uint seed)
        {
            float g=BaseGrowth+(pointsPerMatch-NeutralPointsPerMatch)*PointsGrowth+(title?TitleGrowth:0)+(fanMood-NeutralMood)*MoodGrowth+(FrontOfficeRng.Next(ref seed)-.5f)*.002f;
            return Math.Max(0,(long)(followers*(1+g)));
        }
        public const float SocialCampaignShare=.0002f,SocialCampaignGain=.015f; // coût (recettes) et gain (abonnés)

        // ---- boutique ----
        public const int ShirtPrice=90;
        public const long ShirtCost=28;
        public const float ShopConversion=.002f;        // part des abonnés qui achètent le mois du lancement, avant courbe
        public static readonly float[] SalesCurve={2.0f,1.4f,1.0f,1.0f,.9f,.8f,.7f,.6f,.5f,.5f,.4f,.4f};
        public const int MinUnits=1000;
        public static float StyleDemand(string style)=>style=="moderne"?1.15f:style=="retro"?.95f:1f;
        public static float StyleTradition(string style)=>style=="moderne"?-2f:style=="retro"?3f:1f;
        public static string StyleLabel(string style)=>style=="moderne"?"Moderne":style=="retro"?"Rétro":"Classique";
        public static int SuggestedUnits(long followers)=>(int)Math.Max(MinUnits,followers*ShopConversion*3);
        public static int ShirtPriceFor(float reputation)=>(int)Math.Round(ShirtPrice*(.8f+Mathx.Clamp(reputation,0,100)/350f)); // 90 € pour une réputation de 70
        public static ShopCollection Launch(int year,string style,int units,float reputation=70)
        {
            if(units<MinUnits)throw new ArgumentException("Production minimale : "+MinUnits+" maillots.");
            if(style!="classique"&&style!="moderne"&&style!="retro")throw new ArgumentException("Style inconnu.");
            return new ShopCollection{year=year,style=style,unitPrice=ShirtPriceFor(reputation),unitCost=ShirtCost,stock=units,active=true};
        }
        // Ventes du mois : renvoie le nombre d'unités vendues et ajuste le stock.
        public static int MonthlySales(ShopCollection c,long followers,float fanMood,int recentTitles,ref uint seed)
        {
            if(c==null||!c.active||c.stock<=0)return 0;
            float curve=SalesCurve[Math.Min(c.monthsSold,SalesCurve.Length-1)];
            float demand=followers*ShopConversion*curve*StyleDemand(c.style)*(.6f+fanMood/100f*.8f)*(1+.1f*Math.Min(MaxCountedTitles,recentTitles));
            demand*=.9f+FrontOfficeRng.Next(ref seed)*.2f;
            int units=Math.Min(c.stock,(int)demand);c.stock-=units;c.sold+=units;c.monthsSold++;c.revenue+=units*(long)c.unitPrice;
            return units;
        }
        // Fin de saison : le stock restant est soldé à moitié prix. Renvoie la recette de solde.
        public static long ClearStock(ShopCollection c)
        {
            if(c==null||!c.active)return 0;long money=c.stock*(long)c.unitPrice/2;c.sold+=c.stock;c.revenue+=money;c.stock=0;c.active=false;return money;
        }

        // ---- objectifs de sponsors ----
        public const float BonusMaillot=.10f,BonusEquip=.08f,BonusNaming=.06f; // part de l'annuité
        public const float AttendanceGoal=.85f;        // occupation moyenne visée
        public static SponsorObjective Objective(string dealName,string slot,long annual,int season,int boardTargetRank,int divisionSize,float baseOccupancy,long followers)
        {
            var o=new SponsorObjective{deal=dealName,slot=slot,season=season};
            if(slot=="maillot"){
                int top=Math.Max(1,Math.Min(boardTargetRank,Math.Max(1,divisionSize/2)));
                o.kind="rank";o.target=Math.Max(1,top-(boardTargetRank>3?1:0));o.label="Terminer dans les "+o.target+" premiers du championnat";o.bonus=(long)(annual*BonusMaillot);
            }else if(slot=="équipementier"){
                o.kind="shop";o.target=(int)Math.Max(MinUnits,followers*ShopConversion*2);o.label="Vendre "+o.target.ToString("N0")+" maillots de la collection";o.bonus=(long)(annual*BonusEquip);
            }else{
                int pct=(int)Math.Round(Mathx.Clamp(baseOccupancy+.03f,.5f,AttendanceGoal)*100);
                o.kind="attendance";o.target=pct;o.label="Remplir le stade à "+pct+" % en moyenne à domicile";o.bonus=(long)(annual*BonusNaming);
            }
            return o;
        }
        // Valeur courante de l'objectif, pour affichage et évaluation.
        public static int Progress(SponsorObjective o,FrontOfficeState s,int finalRank)
        {
            if(o.kind=="rank")return finalRank;
            if(o.kind=="shop")return s.shop.year==o.season?s.shop.sold:0;
            return s.statCapacity<=0?0:(int)(s.statAttendance*100/s.statCapacity);
        }
        public static bool Achieved(SponsorObjective o,int progress)=>o.kind=="rank"?progress>0&&progress<=o.target:progress>=o.target;
    }
}
