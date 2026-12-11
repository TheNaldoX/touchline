using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    public class TourOption { public string id,label;public int matches,distanceKm;public long cost,feePerMatch;public string reason;public bool available; }
    public class GestureOption { public string id,label,effect;public long cost;public float goodwill,mood; }
    public class FoundationProjectOption { public string id,label;public long cost;public float goodwill,mood,board; }

    // Vie du club : tournées de pré-saison, fondation (fonds propre), petit geste mensuel pour la ville.
    public static class FrontOfficeClubLife
    {
        public const int MaxTourMatches=4,TourSpacingDays=4;
        public const float TourCostShare=.0008f;            // frais de voyage par match (part des recettes)
        public const float TourFeeShare=.0006f;             // cachet de base par match (part des recettes)
        public const float TourFollowerGain=.003f;          // abonnés gagnés par match joué
        public const float TourFitnessCost=3;               // condition perdue par joueur et par match (0-100)

        public static List<TourOption> Tours(long revenue,long followers,bool preseason,bool alreadyBooked,float reputation=70)
        {
            var list=new List<TourOption>();
            var defs=new[]{("asie","Tournée en Asie",9000,3),("amerique","Tournée en Amérique du Nord",7500,3),("golfe","Tournée dans le Golfe",5000,2),("maghreb","Tournée au Maghreb",1500,2)};
            foreach(var d in defs){
                long cost=(long)(revenue*TourCostShare*d.Item4*(d.Item3/5000f+.4f));
                long fee=(long)(revenue*TourFeeShare*(1+Math.Min(1f,followers/10000000f))*(.6f+d.Item3/12000f)*(.5f+reputation/140f));
                var o=new TourOption{id=d.Item1,label=d.Item2,distanceKm=d.Item3,matches=d.Item4,cost=cost,feePerMatch=fee,available=preseason&&!alreadyBooked};
                o.reason=!preseason?"Les tournées se réservent en pré-saison (juin à mi-août).":alreadyBooked?"Une tournée est déjà réservée cet été.":d.Item4+" matchs, "+fee.ToString("N0")+" € par match joué, frais de "+cost.ToString("N0")+" €.";
                list.Add(o);
            }
            return list;
        }
        // Résultat simulé d'un match de tournée (adversaire local), graine propre : 0 = défaite, 1 = nul, 3 = victoire.
        public static int TourMatchPoints(float ownStrength,ref uint seed)
        {
            float p=Mathx.Clamp(.5f+(ownStrength-60)*.01f,.25f,.8f);float r=FrontOfficeRng.Next(ref seed);
            return r<p?3:r<p+.2f?1:0;
        }
        public static long TourMatchRevenue(long feePerMatch,int points)=>feePerMatch+(points==3?feePerMatch/10:0);

        // ---- fondation ----
        public const float FoundationCommunityShare=.001f;   // part du revenu mensuel reversée par défaut si le taux est réglé
        public static readonly float[] ContributionChoices={0f,.5f,1f,2f}; // % des recettes mensuelles
        public const long FanDonationPerThousandFollowers=2;   // € par mois et par millier d'abonnés
        public const int MaxFoundationLevel=5;
        public static long MonthlyContribution(long annualRevenue,float percent)=>(long)(annualRevenue/12.0*percent/100.0);
        public static long MonthlyFanDonations(long followers)=>followers/1000*FanDonationPerThousandFollowers;
        public static List<FoundationProjectOption> FoundationProjects(long revenue)=>new List<FoundationProjectOption>{
            new FoundationProjectOption{id="ecole",label="Soutien scolaire dans les quartiers",cost=Math.Max(20000,revenue/250),goodwill=3,mood=1.5f,board=.5f},
            new FoundationProjectOption{id="sport",label="Écoles de foot gratuites",cost=Math.Max(30000,revenue/180),goodwill=4,mood=2f,board=.5f},
            new FoundationProjectOption{id="sante",label="Prévention santé et handisport",cost=Math.Max(50000,revenue/120),goodwill=6,mood=3f,board=1f}};

        // ---- geste mensuel ----
        public static List<GestureOption> Gestures(long revenue)=>new List<GestureOption>{
            new GestureOption{id="entrainement",label="Entraînement ouvert au public",cost=0,goodwill=1f,mood=.8f,effect="Gratuit, petit effet sur les supporters."},
            new GestureOption{id="hopital",label="Visite des joueurs à l'hôpital",cost=Math.Max(1000,revenue/10000),goodwill=2f,mood=.5f,effect="Image du club auprès de la ville."},
            new GestureOption{id="ecoles",label="Places offertes aux écoles",cost=Math.Max(2000,revenue/5000),goodwill=1.5f,mood=1.5f,effect="Renouvelle les familles en tribune."},
            new GestureOption{id="caritatif",label="Match caritatif entre anciens",cost=Math.Max(3000,revenue/3000),goodwill=3f,mood=1f,effect="Fort effet sur la ville."}};
        public static int MonthIndex(int day)=>day/FrontOfficeStadium.DaysPerMonth;
    }

    // Légendes et temple de la renommée : XI de tous les temps et podium à partir des statistiques cumulées.
    public static class FrontOfficeLegends
    {
        public const int RatingValue=1;                        // points par appréciation de note moyenne au-dessus de 6 et par match noté
        public const int GoalValue=4,DefenderGoalValue=8,AssistValue=2,AppValue=1,CleanSheetValue=3,TitleValue=15,SeasonValue=3; // points de légende
        public const int HallOfFameThreshold=250;             // score d'entrée au temple
        public static readonly Dictionary<string,int> XiShape=new Dictionary<string,int>{{"GK",1},{"DF",4},{"MF",3},{"FW",3}};

        public static string Group(string position)
        {
            string p=(position??"").Trim().ToUpperInvariant();
            if(p=="GK"||p=="GB"||p.StartsWith("G"))return "GK";
            if(p.StartsWith("D")||p=="CB"||p=="LB"||p=="RB"||p=="LWB"||p=="RWB"||p=="SW")return "DF";
            if(p.StartsWith("M")||p=="CM"||p=="DM"||p=="AM"||p=="LM"||p=="RM")return "MF";
            return "FW";
        }
        public static int Score(LegendRecord r)=>r.apps*AppValue+r.goals*(r.group=="DF"||r.group=="GK"?DefenderGoalValue:GoalValue)+r.assists*AssistValue+r.cleanSheets*CleanSheetValue+r.titles*TitleValue+r.seasons*SeasonValue+RatingBonus(r);
        // (note moyenne - 6) x matchs notés, jamais négatif : récompense la régularité, pas un seul bon match.
        public static int RatingBonus(LegendRecord r)=>r.ratedApps>0?(int)Math.Round(Math.Max(0f,r.ratingSum/r.ratedApps-PlayerStats.BaseRating)*r.ratedApps*RatingValue):0;
        public static LegendRecord Record(List<LegendRecord> all,string id,string name,string position,int year)
        {
            var r=all.FirstOrDefault(x=>x.id==id);
            if(r==null){r=new LegendRecord{id=id,name=name,group=Group(position),firstYear=year,lastYear=year,seasons=1};all.Add(r);}
            return r;
        }
        public static void Appearance(List<LegendRecord> all,string id,string name,string position,int year,int goals,int assists,bool cleanSheet,float rating=0)
        {
            var r=Record(all,id,name,position,year);r.apps++;if(rating>0){r.ratingSum+=rating;r.ratedApps++;}r.goals+=goals;r.assists+=assists;if(cleanSheet&&(r.group=="GK"||r.group=="DF"))r.cleanSheets++;
            if(year!=r.lastYear){r.lastYear=year;r.seasons++;}
        }
        public static void Title(List<LegendRecord> all,IEnumerable<string> squadIds){foreach(var r in all)if(squadIds.Contains(r.id))r.titles++;}
        // Renvoie les joueurs nouvellement intronisés.
        public static List<LegendRecord> UpdateHall(List<LegendRecord> all,int year)
        {
            var fresh=new List<LegendRecord>();
            foreach(var r in all)if(!r.hallOfFame&&Score(r)>=HallOfFameThreshold){r.hallOfFame=true;r.inductedYear=year;fresh.Add(r);}
            return fresh;
        }
        public static List<LegendRecord> AllTimeXI(List<LegendRecord> all)
        {
            var xi=new List<LegendRecord>();
            foreach(var shape in XiShape)xi.AddRange(all.Where(r=>r.group==shape.Key).OrderByDescending(Score).ThenBy(r=>r.id,StringComparer.Ordinal).Take(shape.Value));
            return xi;
        }
        public static List<LegendRecord> Podium(List<LegendRecord> all)=>all.OrderByDescending(Score).ThenBy(r=>r.id,StringComparer.Ordinal).Take(3).ToList();
    }
}
