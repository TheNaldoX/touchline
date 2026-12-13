using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Touchline.Core;

// --aidepth : staff spécialisé, blessures, clauses libératoires, honoraires d'agent et statistiques des clubs IA.
static class AiDepthReport
{
    static readonly CultureInfo FR=new CultureInfo("fr-FR");
    public static void Print(Database db,Career c)
    {
        var d=c.world.aiDepth;Console.WriteLine("\n## IA approfondie\n");
        var teams=db.clubs.Where(t=>t.playable).ToDictionary(t=>t.id);var staffed=d.staff.Where(s=>s.wage>0&&teams.ContainsKey(s.club)).ToList();
        Console.WriteLine($"Clubs avec staff spécialisé : {staffed.Count} / {teams.Count}. Dépenses cumulées (signatures et salaires) : {d.staffSpent/1e6:0.0} M€.");
        var ordered=staffed.OrderBy(s=>teams[s.club].annualRevenue).ToList();
        for(int tier=0;tier<3&&ordered.Count>0;tier++){
            var part=ordered.Skip(ordered.Count*tier/3).Take(Math.Max(1,ordered.Count/3)).ToList();
            double ratio=part.Average(s=>(double)s.wage*52/Math.Max(1,teams[s.club].annualRevenue));
            Console.WriteLine($"- tiers de recettes {tier+1}/3 (médiane {teams[part[part.Count/2].club].annualRevenue/1e6:0} M€) : compétence moyenne kiné {part.Average(s=>s.physio):0.0}, attaque {part.Average(s=>s.attack):0.0}, défense {part.Average(s=>s.defence):0.0}, gardiens {part.Average(s=>s.goalkeeping):0.0} ; salaires spécialisés {ratio*100:0.00} % des recettes ({part.Average(s=>(double)s.wage):0} €/sem. en moyenne).");
        }
        Console.WriteLine($"Blessures IA en cours : {d.injuries.Count}. Clauses libératoires activées : {d.clauseTriggers} ({d.clauseSales/1e6:0.0} M€). Honoraires d'agent : {d.agentFeesPaid/1e6:0.0} M€ dont renouvellements {d.agentFeesRenewals/1e6:0.0} M€ (le reste : transferts et clauses). Salaires du staff spécialisé engagés : {d.staff.Sum(s=>s.wage)*52/1e6:0.0} M€ par an.");
        Console.WriteLine($"Contrats avec clause libératoire : {c.world.contracts.Count(x=>x.releaseClause>0)} / {c.world.contracts.Count} ; avec prime de but ou de clean sheet : {c.world.contracts.Count(x=>x.goalBonus>0||x.cleanSheetBonus>0)}.");
        Console.WriteLine($"Statistiques : {d.statRows.Count} lignes de la saison en cours, {d.statArchive.Count} lignes d'archive, {d.awards.Count} récompenses.");
        foreach(var season in d.awards.Select(a=>a.season).Distinct().OrderBy(x=>x)){
            var top=d.awards.Where(a=>a.season==season&&a.kind=="scorer"&&a.league!=null&&a.league.EndsWith(".1")).ToList();
            if(top.Count>0)Console.WriteLine($"Saison {season} : meilleurs buteurs des {top.Count} premières divisions : médiane {top.OrderBy(a=>a.value).ElementAt(top.Count/2).value:0}, min {top.Min(a=>a.value):0}, max {top.Max(a=>a.value):0}.");
            foreach(var league in new[]{"fra.1","eng.1","esp.1","ger.1","ita.1"}){
                string Name(string id)=>db.Find(id)?.name??id;var one=d.awards.Where(a=>a.season==season&&a.league==league).ToList();if(one.Count==0)continue;
                string Of(string kind){var a=one.FirstOrDefault(x=>x.kind==kind);return a==null?"-":Name(a.player)+" ("+a.value.ToString(kind=="scorer"||kind=="assist"?"0":"0.00",FR)+")";}
                Console.WriteLine($"  {league} : buteur {Of("scorer")}, passeur {Of("assist")}, meilleur joueur {Of("best")}, jeune {Of("young")}");
            }
        }
    }
}
