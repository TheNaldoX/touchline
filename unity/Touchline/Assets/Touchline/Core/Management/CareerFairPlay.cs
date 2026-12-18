using System;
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
        public void SetFairPlayEnforced(bool on){life.fairPlayEnforced=on;}
        // Frein au mercato (optionnel, désactivé par défaut) : un club en infraction n'achète plus, un club en alerte reste sous son plafond de dépense annuelle.
        void EnforceFairPlay(Database db,long fee)
        {
            if(!life.fairPlayEnforced||fee<=0)return;
            var verdict=FairPlay(db);
            if(verdict.level>=FairPlayLevel.Restricted)throw new InvalidOperationException("Fair-play financier : achats gelés ("+verdict.reason+")");
            if(!FinancialFairPlay.AllowsSpend(verdict,life.fairPlaySpent,fee))throw new InvalidOperationException("Fair-play financier : plafond de dépense annuel dépassé.");
            life.fairPlaySpent+=fee;
        }
    }
}
