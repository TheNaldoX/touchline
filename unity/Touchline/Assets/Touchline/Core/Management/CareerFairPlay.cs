using System.Collections.Generic;

namespace Touchline.Core
{
    public partial class Career
    {
        // Verdict de fair-play sur la saison en cours : revenus annuels du club, coût d'effectif (salaires, charges et personnel) ;
        // le résultat net n'est pas encore suivi par saison, il vaut donc 0 (seul le rapport coût/revenus peut déclencher une sanction ici).
        public FairPlayVerdict FairPlay(Database db)
        {
            var costs=AnnualEmploymentCosts(db);
            return FinancialFairPlay.Evaluate(new List<FairPlaySeason>{new FairPlaySeason{year=1,revenue=life.revenue,squadCost=costs.Total}});
        }
    }
}
