using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Fair-play financier simplifié (règle de jeu, pas une copie d'un règlement réel) : rapport coût d'effectif / revenus sur la saison,
    // pertes cumulées sur trois saisons, et sanctions graduées. Pur calcul, sans aléatoire, testable hors Unity.
    public enum FairPlayLevel { Compliant, Warning, Restricted, Sanctioned }
    [Serializable] public class FairPlaySeason { public int year;public long revenue,squadCost,transferNetSpend,result; }
    public sealed class FairPlayVerdict
    {
        public FairPlayLevel level;
        public float squadCostRatio;          // coût d'effectif / revenus de la dernière saison
        public long cumulativeLoss;           // pertes cumulées sur la fenêtre (>= 0)
        public long lossAllowance;            // pertes tolérées sur la fenêtre
        public long transferNetSpendCap;      // dépense nette maximale au mercato (>= 0) ; 0 = aucun achat net
        public int pointsDeduction;           // retrait de points au classement (0 si aucune sanction)
        public string reason;
    }
    public static class FinancialFairPlay
    {
        public const float WarningRatio=.70f,BreachRatio=.85f;      // rapport coût d'effectif / revenus : alerte, puis dépassement
        public const int WindowSeasons=3;                            // saisons prises en compte pour les pertes cumulées
        public const float LossAllowanceOfRevenue=.30f;              // pertes cumulées tolérées, en part des revenus moyens
        public const long MinimumLossAllowance=5000000;              // plancher de la tolérance (unités monétaires du jeu)
        public const int MaxPointsDeduction=9;                       // retrait de points maximal par saison
        public const float FreeSpendOfRevenue=.25f;                  // dépense nette libre au mercato quand tout est conforme
        public static FairPlayVerdict Evaluate(IList<FairPlaySeason> history)
        {
            var window=(history??new List<FairPlaySeason>()).Where(s=>s!=null).OrderByDescending(s=>s.year).Take(WindowSeasons).ToList();
            if(window.Count==0)return new FairPlayVerdict{level=FairPlayLevel.Compliant,reason="Aucune saison jouée."};
            var last=window[0];
            float ratio=last.revenue>0?(float)((double)last.squadCost/last.revenue):float.PositiveInfinity;
            long averageRevenue=(long)window.Average(s=>(double)s.revenue);
            long allowance=Math.Max(MinimumLossAllowance,(long)(averageRevenue*LossAllowanceOfRevenue));
            long loss=Math.Max(0,-window.Sum(s=>s.result));
            bool lossBreach=loss>allowance,ratioBreach=ratio>BreachRatio,ratioWarning=ratio>WarningRatio;
            var verdict=new FairPlayVerdict{squadCostRatio=ratio,cumulativeLoss=loss,lossAllowance=allowance};
            if(lossBreach&&ratioBreach){
                verdict.level=FairPlayLevel.Sanctioned;
                double excess=(loss-allowance)/(double)Math.Max(1,allowance);
                verdict.pointsDeduction=Math.Min(MaxPointsDeduction,3+(int)Math.Floor(excess*6));
                verdict.transferNetSpendCap=0;verdict.reason="Pertes et masse salariale au-delà des limites : retrait de points et gel des achats nets.";
            }else if(lossBreach||ratioBreach){
                verdict.level=FairPlayLevel.Restricted;verdict.transferNetSpendCap=0;
                verdict.reason=lossBreach?"Pertes cumulées au-delà de la tolérance : achats nets interdits.":"Masse salariale au-delà de 85 % des revenus : achats nets interdits.";
            }else if(ratioWarning||loss>allowance*.75){
                verdict.level=FairPlayLevel.Warning;verdict.transferNetSpendCap=(long)(last.revenue*FreeSpendOfRevenue*.4);
                verdict.reason="Proche des limites : dépense nette plafonnée.";
            }else{
                verdict.level=FairPlayLevel.Compliant;verdict.transferNetSpendCap=(long)(last.revenue*FreeSpendOfRevenue);
                verdict.reason="Conforme.";
            }
            return verdict;
        }
        // Un achat net (frais de transfert moins ventes) est-il permis ce mercato ? spentSoFar : dépense nette déjà engagée.
        public static bool AllowsSpend(FairPlayVerdict verdict,long spentSoFar,long additionalNetSpend)
            =>verdict!=null&&additionalNetSpend<=0||verdict!=null&&spentSoFar+additionalNetSpend<=verdict.transferNetSpendCap;
    }
}
