using System;using System.Collections.Generic;using System.Globalization;using System.IO;using System.Linq;using System.Text.Json;using System.Threading.Tasks;
using Touchline.Core;using Touchline.Analysis;
// Chaque système du catalogue joue les mêmes affiches équilibrées (même championnat, écart de niveau < FormationMaxGap) contre l'adversaire
// de l'IA, avec les mêmes graines. Vérifie qu'aucun système ne domine ni ne s'effondre : différence de buts, xG et points par match,
// écart apparié au 4-3-3 (IC95 indicatif). Usage : dotnet run -c Release -- --formations [matchs=100] [graine=1] [sortie.csv]
static partial class P{
 const float FormationMaxGap=1.5f;   // points de rating : écart maximal entre les deux équipes d'une affiche « équilibrée »
 const double FormationWarnPoints=.35; // écart de points par match avec le 4-3-3 au-delà duquel le système est signalé (indicatif)
 static void AuditFormations(string[] args){
  int count=args.Length>0?int.Parse(args[0]):100;int seed=args.Length>1?int.Parse(args[1]):1;string output=args.Length>2?args[2]:"formations.csv";
  if(count<2)throw new ArgumentOutOfRangeException(nameof(count));
  if(File.Exists(output))throw new IOException("Le rapport existe déjà : choisissez un autre nom.");
  var db=JsonSerializer.Deserialize<Database>(File.ReadAllText(FindDatabase()),new JsonSerializerOptions{IncludeFields=true});db.Find(db.players[0].id);
  var leagues=db.leagues.Where(l=>!l.scoutingOnly&&l.tier==1).Select(l=>l.id).ToHashSet();
  var clubs=db.clubs.Where(c=>c.playable&&!c.reserve&&leagues.Contains(c.league)).ToArray();
  float Str(string club)=>db.players.Where(p=>p.team==club).OrderByDescending(p=>p.rating).Take(14).Average(p=>p.rating);
  var str=clubs.ToDictionary(c=>c.id,c=>Str(c.id));
  var rng=new Random(seed);var fixtures=new List<(string home,string away,uint seed)>();
  while(fixtures.Count<count){var h=clubs[rng.Next(clubs.Length)];var c=clubs.Where(x=>x.league==h.league&&x.id!=h.id&&Math.Abs(str[x.id]-str[h.id])<FormationMaxGap).ToArray();if(c.Length==0)continue;fixtures.Add((h.id,c[rng.Next(c.Length)].id,(uint)rng.Next()));}
  var fr=CultureInfo.InvariantCulture;var results=new Dictionary<string,double[][]>();
  using var csv=new StreamWriter(output);csv.WriteLine("systeme,domicile,exterieur,graine,buts_pour,buts_contre,xg_pour,xg_contre");
  foreach(var shape in Formations.All){
   var rows=new double[count][];
   Parallel.For(0,count,new ParallelOptions{MaxDegreeOfParallelism=Environment.ProcessorCount},i=>{var f=fixtures[i];double[] r=null;
    var s=Play(db,f.home,f.away,f.seed,t=>t.SetFormation(shape),m=>r=new double[]{m.score[0],m.score[1],m.metrics[0].xg,m.metrics[1].xg});
    if(s.error)throw new InvalidOperationException($"{shape} {f.home}/{f.away} {s.err}");rows[i]=r;});
   results[shape]=rows;
   for(int i=0;i<count;i++)csv.WriteLine($"{shape},{fixtures[i].home},{fixtures[i].away},{fixtures[i].seed},"+string.Join(",",rows[i].Select(x=>x.ToString("R",fr))));csv.Flush();
  }
  double Points(double[] r)=>r[0]>r[1]?3:r[0]==r[1]?1:0;
  var baseline=results["4-3-3"];
  Console.WriteLine($"Systèmes contre l'IA, {count} affiches équilibrées (écart < {FormationMaxGap} pts), graine {seed}. Écart apparié au 4-3-3, IC95 indicatif.\n");
  Console.WriteLine("| Système | Buts pour | Buts contre | Diff. buts | xG diff. | Points/match | Écart points vs 4-3-3 ± IC95 | Signal |\n|---|---:|---:|---:|---:|---:|---:|---|");
  foreach(var shape in Formations.All){
   var rows=results[shape];var pts=new PairedStatistics(baseline.Select(Points).ToArray(),rows.Select(Points).ToArray());
   string flag=shape=="4-3-3"?"référence":Math.Abs(pts.Difference)>FormationWarnPoints&&Math.Abs(pts.Difference)>pts.HalfInterval?(pts.Difference>0?"domine ?":"faible ?"):"ok";
   Console.WriteLine(FormattableString.Invariant($"| {shape} | {rows.Average(r=>r[0]):F2} | {rows.Average(r=>r[1]):F2} | {rows.Average(r=>r[0]-r[1]):F2} | {rows.Average(r=>r[2]-r[3]):F2} | {rows.Average(Points):F2} | {pts.Difference:F2} ± {pts.HalfInterval:F2} | {flag} |"));
  }
 }
}
