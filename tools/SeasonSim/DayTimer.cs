using System;using System.Collections.Generic;using System.Linq;
// --daytimes : temps d'un AdvanceDay (ms), jours de mercato ouvert contre autres jours, pour le budget mobile.
static class DayTimer
{
    static readonly List<double> window=new List<double>(),other=new List<double>();
    static readonly List<(double ms,int day)> all=new List<(double,int)>();static int n;
    public static void Add(bool windowOpen,double ms){(windowOpen?window:other).Add(ms);all.Add((ms,n++));}
    static string Line(string name,List<double> v){if(v.Count==0)return name+" : aucun jour";var s=v.OrderBy(x=>x).ToArray();return $"{name} : {v.Count} jours, moyenne {v.Average():0.0} ms, médiane {s[s.Length/2]:0.0} ms, p95 {s[(int)(s.Length*.95)]:0.0} ms, max {s[s.Length-1]:0.0} ms";}
    public static void Print(){Console.WriteLine("\n## Temps d'un jour simulé\n");Console.WriteLine("- "+Line("Mercato ouvert",window));Console.WriteLine("- "+Line("Hors mercato",other));Console.WriteLine("- Jours les plus lents (hors 5 s et plus, passage de saison) : "+string.Join(", ",all.Where(x=>x.ms<5000).OrderByDescending(x=>x.ms).Take(12).Select(x=>"j"+x.day+" "+x.ms.ToString("0")+" ms")));}
}
