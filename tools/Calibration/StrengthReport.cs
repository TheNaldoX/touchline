using System;using System.Collections.Generic;using System.Globalization;using System.Linq;using Touchline.Analysis;
// Courbe force -> résultat : les matchs sont rangés par écart de niveau entre les deux équipes
// (moyenne des 14 meilleurs ratings initiaux, échelle 0-99). Le favori est l'équipe au niveau le plus haut.
static partial class P{
 static void StrengthReport(MatchStats[] ok){
  if(ok.Length==0)return;var fr=CultureInfo.GetCultureInfo("fr-FR");
  string F(double v)=>v.ToString("0.0",fr);
  Console.WriteLine("\nCourbe force → résultat (favori = meilleur niveau ; V/N/D du favori ; buts et xG par match du favori / de l'outsider) :");
  Console.WriteLine("| Écart (pts) | Matchs | V fav % | Nuls % | D fav % | Buts fav | Buts out | xG fav | xG out |\n|---|---:|---:|---:|---:|---:|---:|---:|---:|");
  for(int k=0;k<StrengthBuckets.Lower.Length;k++){
   float lo=StrengthBuckets.Lower[k],hi=k+1<StrengthBuckets.Lower.Length?StrengthBuckets.Lower[k+1]:float.MaxValue;
   var b=ok.Where(x=>StrengthBuckets.Index(x.diff)==k).ToArray();if(b.Length==0)continue;
   int Gf(MatchStats x)=>x.diff>=0?x.homeGoals:x.awayGoals;int Ga(MatchStats x)=>x.diff>=0?x.awayGoals:x.homeGoals;
   double Xf(MatchStats x)=>x.diff>=0?x.xgHome:x.xgAway;double Xa(MatchStats x)=>x.diff>=0?x.xgAway:x.xgHome;
   double w=100.0*b.Count(x=>StrengthBuckets.FavouriteResult(x.diff,x.homeGoals,x.awayGoals)>0)/b.Length,d=100.0*b.Count(x=>StrengthBuckets.FavouriteResult(x.diff,x.homeGoals,x.awayGoals)==0)/b.Length;
   Console.WriteLine($"| {lo:0}–{(hi>1000?"+":hi.ToString("0"))} | {b.Length} | {F(w)} | {F(d)} | {F(100-w-d)} | {F(b.Average(x=>Gf(x)))} | {F(b.Average(x=>Ga(x)))} | {F(b.Average(Xf))} | {F(b.Average(Xa))} |");
  }
  Console.WriteLine($"Écart moyen absolu {F(ok.Average(x=>Math.Abs(x.diff)))} pts ; part des matchs à écart < {StrengthBuckets.Lower[1]:0} pts : {F(100.0*ok.Count(x=>Math.Abs(x.diff)<StrengthBuckets.Lower[1])/ok.Length)} %");
  double xgAll=ok.Sum(x=>x.xg),gAll=ok.Sum(x=>x.goals);Console.WriteLine($"Buts / xG : {F(gAll)} / {F(xgAll)} = {(gAll/Math.Max(1,xgAll)).ToString("0.000",fr)} (sur {ok.Length} matchs)");
 }
}
