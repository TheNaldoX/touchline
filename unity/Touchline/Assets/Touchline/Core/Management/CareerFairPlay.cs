using System;
using System.Collections.Generic;

namespace Touchline.Core
{
    public partial class Career
    {
        // Verdict de fair-play : historique des saisons closes (résultat net estimé = revenus - coût d'effectif - achats nets) puis saison en cours (résultat 0 tant qu'elle n'est pas close).
        public FairPlayVerdict FairPlay(Database db)
        {
            var costs=AnnualEmploymentCosts(db);
            var seasons=new List<FairPlaySeason>(life.fairPlayHistory??new List<FairPlaySeason>());
            seasons.Add(new FairPlaySeason{year=(world==null?0:world.year),revenue=life.revenue,squadCost=costs.Total,transferNetSpend=life.fairPlaySpent});
            return FinancialFairPlay.Evaluate(seasons);
        }
        public void RecordFairPlaySeason(Database db)
        {
            var costs=AnnualEmploymentCosts(db);
            if(life.fairPlayHistory==null)life.fairPlayHistory=new List<FairPlaySeason>();
            life.fairPlayHistory.Add(new FairPlaySeason{year=world==null?0:world.year,revenue=life.revenue,squadCost=costs.Total,transferNetSpend=life.fairPlaySpent,result=life.revenue-costs.Total-life.fairPlaySpent});
            while(life.fairPlayHistory.Count>FinancialFairPlay.WindowSeasons)life.fairPlayHistory.RemoveAt(0);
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
