using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // « Ce qui a changé ce mois-ci » (Finances > Budget) : flux des derniers jours regroupés par nature, sans aucune prévision.
    public sealed class FinanceMove { public string label; public long amount; public int count; }
    public sealed class FinanceMonth
    {
        public const int WindowDays=30;          // « ce mois-ci » : les trente derniers jours de jeu
        public const string OtherLabel="Autres mouvements";
        public long income,spent;                // spent est positif
        public long Net=>income-spent;
        public readonly List<FinanceMove> moves=new List<FinanceMove>(); // plus gros montants d'abord, reste regroupé en dernier

        // La nature d'un mouvement est le début de son libellé (« Billetterie • fra.1 » -> « Billetterie »).
        public static string Nature(string label){int cut=(label??"").IndexOf('•');return (cut<0?label??"":label.Substring(0,cut)).Trim();}

        public static FinanceMonth Summarize(IEnumerable<AccountEntry> ledger,int day,int top=5)
        {
            var result=new FinanceMonth();if(ledger==null)return result;
            var recent=ledger.Where(e=>e.day>day-WindowDays&&e.day<=day&&e.amount!=0).ToList();
            result.income=recent.Where(e=>e.amount>0).Sum(e=>e.amount);result.spent=-recent.Where(e=>e.amount<0).Sum(e=>e.amount);
            var groups=recent.GroupBy(e=>Nature(e.label)).Select(g=>new FinanceMove{label=g.Key,amount=g.Sum(e=>e.amount),count=g.Count()})
                .OrderByDescending(m=>Math.Abs(m.amount)).ThenBy(m=>m.label,StringComparer.Ordinal).ToList();
            result.moves.AddRange(groups.Take(top));
            var rest=groups.Skip(top).ToList();
            if(rest.Count>0)result.moves.Add(new FinanceMove{label=OtherLabel,amount=rest.Sum(m=>m.amount),count=rest.Sum(m=>m.count)});
            return result;
        }
    }
}
