using System;using System.Collections.Generic;using System.Globalization;using System.IO;using System.Linq;using System.Text.Json;using System.Threading.Tasks;using Touchline.Core;using Touchline.Analysis;
// Matchs entre équipes de niveau égal : une seule consigne du club dirigé change (0,2 → 0,8), tout le reste est neutre.
// Usage : dotnet run -c Release -- --matchup [matchs=100] [graine=1] [sortie.csv] [consignes,séparées,par,des,virgules]
// Les affiches sont tirées dans un même championnat avec un écart de niveau inférieur à MatchupMaxGap points
// (même mesure de niveau que le rapport principal). Mêmes affiches et mêmes graines pour les deux variantes : écarts appariés.
static partial class P{
 const float MatchupMaxGap=1.5f;   // points de rating : écart maximal entre les deux équipes d'une affiche « équilibrée »
 static readonly float MatchupLow=MatchupRange(0),MatchupHigh=MatchupRange(1); // valeurs comparées de la consigne (0,2 → 0,8 ; variable MATCHUP_RANGE="0.5,0.8" pour comparer au réglage par défaut)
 static float MatchupRange(int i){var v=Environment.GetEnvironmentVariable("MATCHUP_RANGE");return v==null?(i==0?.2f:.8f):float.Parse(v.Split(',')[i],CultureInfo.InvariantCulture);}
 static readonly string[] MatchupMeasures={"Buts pour","Buts contre","Différence de buts","xG pour","xG contre","Tirs pour","Tirs contre","Possession %","Passes réussies %","Centres","Passes profondeur subies","Hors-jeu adverses","Récupérations","Récupérations hautes","Fautes","Condition finale %","Distance courue km","Tirs >20 m","xG >20 m","Buts >20 m","xG <=20 m","Buts <=20 m","Contre-attaques subies","Tirs sur contre subis","Profondeur adv. contrôlées","Profondeur adv. hors-jeu","Profondeur adv. coupées","Profondeur adv. puis tir 5 s","Profondeur adv. contrôlées loin"};
 static double[] MatchupRead(MatchState m){
  var a=m.metrics[0];var b=m.metrics[1];int p=m.passes[0];
  float poss=a.possessionSeconds+b.possessionSeconds>0?100*a.possessionSeconds/(a.possessionSeconds+b.possessionSeconds):50;
  return new double[]{m.score[0],m.score[1],m.score[0]-m.score[1],a.xg,b.xg,m.shots[0],m.shots[1],poss,p>0?100.0*m.completedPasses[0]/p:0,a.crosses,b.throughBalls,b.offsides,a.recoveries,a.highRecoveries,a.fouls,m.actors.Where(x=>x.side==0&&x.slot>0).Average(x=>x.fitness),a.distanceRun/1000.0}.Concat(ShotsByRange(m,0)).ToArray();
 }
 const float MatchupLongShotDistance=20f; // m : frappe « lointaine » (distance au but visé)
 // Tirs du camp side : nombre, xG et buts au-delà de MatchupLongShotDistance, puis xG et buts en deçà (but compté s'il suit le tir du même joueur, sans rebond).
 static double[] ShotsByRange(MatchState m,int side){
  var r=new double[5];string last=null;bool lastLong=false;
  foreach(var e in m.events){
   if(e.kind=="shot"){if(e.side!=side){last=null;continue;}float d=Math.Min(Point.Distance(e.position,new Point(52.5f,0)),Point.Distance(e.position,new Point(-52.5f,0)));lastLong=d>MatchupLongShotDistance;last=e.player;if(lastLong){r[0]++;r[1]+=e.xg;}else r[3]+=e.xg;}
   else if(e.kind=="goal"&&last!=null&&e.player==last){if(lastLong)r[2]++;else r[4]++;last=null;}
  }
  return r;
 }
 // Joue une affiche et ajoute aux mesures les contre-attaques de l'adversaire (camp 1) : nombre et tirs dans les 10 s.
 static MatchStats PlayWithCounters(Database db,(string home,string away,uint seed) f,Action<Tactic> configure,Action<double[]> store){
  CounterObserver co=null;MatchSimulation sim=null;var tp=new ThroughPassObserver();
  return Play(db,f.home,f.away,f.seed,configure,m=>store(MatchupRead(m).Concat(new double[]{co.Counters,co.CounterShots,tp.Counts[1,0],tp.Counts[1,1],tp.Counts[1,2]+tp.Counts[1,3],tp.FollowCounts[1,0],tp.FarReceipts[1]}).ToArray()),x=>sim=x,m=>{co??=new CounterObserver(sim.Direction,sd=>sim.State.turnoverCounter||sim.Tactic(sd).counterAttack||sim.Tactic(1-sd).mentality>=MatchupCounterMentality,1);co.Sample(m);tp.Sample(m);});
 }
 const float MatchupCounterMentality=.65f; // mentalité adverse (0–1) à partir de laquelle le moteur déclenche la contre-attaque (MentalityOpenSpaceMin = .3 sur −1…+1)
 static void AuditMatchup(string[] args){
  int count=args.Length>0?int.Parse(args[0]):100;int seed=args.Length>1?int.Parse(args[1]):1;string output=args.Length>2?args[2]:"matchup.csv";
  if(count<2)throw new ArgumentOutOfRangeException(nameof(count));
  if(File.Exists(output))throw new IOException("Le rapport existe déjà : choisissez un autre nom.");
  var db=JsonSerializer.Deserialize<Database>(File.ReadAllText(FindDatabase()),new JsonSerializerOptions{IncludeFields=true});db.Find(db.players[0].id);
  var leagues=db.leagues.Where(l=>!l.scoutingOnly&&l.tier==1).Select(l=>l.id).ToHashSet();
  var clubs=db.clubs.Where(c=>c.playable&&!c.reserve&&leagues.Contains(c.league)).ToArray();
  float Str(string club)=>db.players.Where(p=>p.team==club).OrderByDescending(p=>p.rating).Take(14).Average(p=>p.rating);
  var str=clubs.ToDictionary(c=>c.id,c=>Str(c.id));
  var rng=new Random(seed);var fixtures=new List<(string home,string away,uint seed)>();
  while(fixtures.Count<count){var h=clubs[rng.Next(clubs.Length)];var c=clubs.Where(x=>x.league==h.league&&x.id!=h.id&&Math.Abs(str[x.id]-str[h.id])<MatchupMaxGap).ToArray();if(c.Length==0)continue;fixtures.Add((h.id,c[rng.Next(c.Length)].id,(uint)rng.Next()));}
  var settings=new (string name,Action<Tactic,float> set)[]{
   ("Mentalité",(t,v)=>t.mentality=v),("Pressing",(t,v)=>t.pressing=v),("Ligne",(t,v)=>t.line=v),("Largeur",(t,v)=>t.width=v),("Rythme",(t,v)=>t.tempo=v),("Passes",(t,v)=>t.directness=v),
   ("Contre",(t,v)=>t.counterAttack=v>.5f),("DefenseCorner",(t,v)=>t.setPieces.cornerDefence=v>.5f?"zonal":"man"),("DefenseCornerMixte",(t,v)=>t.setPieces.cornerDefence=v>.5f?"mixed":"man")};
  if(args.Length>3){var req=args[3].Split(',');settings=settings.Where(s=>req.Any(r=>string.Equals(r,s.name,StringComparison.OrdinalIgnoreCase))).ToArray();}
  using var csv=new StreamWriter(output);csv.WriteLine("consigne,valeur,domicile,exterieur,graine,"+string.Join(",",MatchupMeasures));
  var fr=CultureInfo.InvariantCulture;
  Console.WriteLine($"Matchs équilibrés (écart < {MatchupMaxGap} pts) : {count} affiches, graine {seed}. Consigne du club dirigé : {MatchupLow} → {MatchupHigh}, le reste par défaut. IC95 apparié indicatif.\n");
  foreach(var s in settings){
   var lo=new double[count][];var hi=new double[count][];
   Parallel.For(0,count,new ParallelOptions{MaxDegreeOfParallelism=Environment.ProcessorCount},i=>{var f=fixtures[i];
    var a=PlayWithCounters(db,f,t=>s.set(t,MatchupLow),r=>lo[i]=r);var b=PlayWithCounters(db,f,t=>s.set(t,MatchupHigh),r=>hi[i]=r);
    if(a.error||b.error)throw new InvalidOperationException($"{f.home}/{f.away} {a.err} {b.err}");});
   for(int i=0;i<count;i++)foreach(var (v,row) in new[]{(MatchupLow,lo[i]),(MatchupHigh,hi[i])})csv.WriteLine($"{s.name},{v.ToString(fr)},{fixtures[i].home},{fixtures[i].away},{fixtures[i].seed},"+string.Join(",",row.Select(x=>x.ToString("R",fr))));
   csv.Flush();Console.WriteLine($"### {s.name} {MatchupLow} → {MatchupHigh}\n| Mesure | Bas | Haut | Différence ± IC95 | Sens |\n|---|---:|---:|---:|---|");
   for(int k=0;k<MatchupMeasures.Length;k++){var st=new PairedStatistics(lo.Select(x=>x[k]).ToArray(),hi.Select(x=>x[k]).ToArray());Console.WriteLine(FormattableString.Invariant($"| {MatchupMeasures[k]} | {st.Low:F2} | {st.High:F2} | {st.Difference:F2} ± {st.HalfInterval:F2} | {st.Verdict} |"));}
  }
 }
}
