using System;
using System.Linq;
using Touchline.Core;

// --ailedger : somme des écritures récentes (100 dernières par club) des clubs IA, par libellé, en M€.
static class LedgerReport
{
    public static void Print(Career c)
    {
        Console.WriteLine("\n## Écritures IA par libellé (100 dernières par club)\n");
        foreach(var g in c.world.aiAccounts.SelectMany(a=>a.ledger).GroupBy(e=>e.label.Split('·')[0].Trim()).OrderBy(g=>g.Sum(e=>e.amount)).Take(14))
            Console.WriteLine($"- {g.Key} : {g.Sum(e=>e.amount)/1e6:0.0} M€ ({g.Count()})");
    }
}
