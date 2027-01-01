using System;using System.Collections.Generic;using System.IO;using System.Linq;using System.Text.Json;using System.Threading.Tasks;using Touchline;using Touchline.Core;
// Mesure le calage des temps forts (Runtime/MatchBroadcast.cs, compile ici tel quel) sur des matchs entiers.
// Passe 1 : le match pas a pas, pour dater les tirs et le debut de chaque action (recuperation ou remise en jeu).
// Passe 2 : le meme match (meme graine) vu par MatchBroadcast image par image, pour dater les fenetres affichees.
// Usage : dotnet run -c Release -- --highlights [matchs=40] [graine=1] [mode=Highlights] [vitesse=1] [chrono calme=60]
static partial class P{
 const float HighlightFlashSeconds=.75f; // s reelles : un retour au tableau de bord plus court que cela est un flash
 static int ScoutResyncs(MatchBroadcast view){var p=typeof(MatchBroadcast).GetProperty("ScoutResyncs");return p==null?0:(int)p.GetValue(view);} // absent avant l'anticipation
 const float HighlightContextCap=8; // s : contexte maximal attendu avant un tir (au-dela, rejoindre l'action en cours est normal)
 class HighlightRow{public int shots,shown,late,inFlight,goals,goalsLate,windows,shotWindows,shortGaps,flashGaps,resyncs,errors;public double lead,missed,tail,live,leadGoal,real;public List<float> leads=new List<float>();}
 static void AuditHighlights(string[] a){
  int n=a.Length>0?int.Parse(a[0]):40;uint seed0=a.Length>1?uint.Parse(a[1]):1;var mode=a.Length>2?(MatchViewingMode)Enum.Parse(typeof(MatchViewingMode),a[2]):MatchViewingMode.Highlights;
  int speed=a.Length>3?int.Parse(a[3]):1,quiet=a.Length>4?int.Parse(a[4]):60;
  var db=JsonSerializer.Deserialize<Database>(File.ReadAllText(FindDatabase()),new JsonSerializerOptions{IncludeFields=true});db.Find(db.players[0].id);
  var leagues=db.leagues.Where(l=>!l.scoutingOnly&&l.tier==1).Select(l=>l.id).ToHashSet();
  var clubs=db.clubs.Where(c=>c.playable&&!c.reserve&&leagues.Contains(c.league)).ToArray();
  var rng=new Random((int)seed0);var pairs=new List<(string,string,uint)>(); // memes affiches que la calibration pour une graine donnee
  while(pairs.Count<n){var h=clubs[rng.Next(clubs.Length)];var cands=clubs.Where(c=>c.league==h.league&&c.id!=h.id).ToArray();if(cands.Length==0)continue;var w=cands[rng.Next(cands.Length)];pairs.Add((h.id,w.id,(uint)rng.Next()));}
  var rows=new HighlightRow[n];
  Parallel.For(0,n,new ParallelOptions{MaxDegreeOfParallelism=Environment.ProcessorCount},i=>{try{rows[i]=HighlightMatch(db,pairs[i].Item1,pairs[i].Item2,pairs[i].Item3,mode,speed,quiet);}catch(Exception e){rows[i]=new HighlightRow{errors=1};Console.WriteLine("match "+i+" : "+e.GetType().Name+" "+e.Message);}});
  var fr=System.Globalization.CultureInfo.GetCultureInfo("fr-FR");string F(double v)=>v.ToString("0.00",fr);
  int shots=rows.Sum(r=>r.shots),shown=rows.Sum(r=>r.shown),goals=rows.Sum(r=>r.goals);var leads=rows.SelectMany(r=>r.leads).OrderBy(x=>x).ToArray();
  float Q(double q)=>leads.Length==0?0:leads[(int)Math.Min(leads.Length-1,q*leads.Length)];
  Console.WriteLine($"Temps forts : {n} matchs, graine {seed0}, mode {mode}, vitesse x{speed}, chrono calme x{quiet}, erreurs {rows.Sum(r=>r.errors)}\n");
  Console.WriteLine("| Mesure | Valeur |\n|---|---:|");
  Console.WriteLine($"| tirs par match | {F(shots/(double)n)} |");
  Console.WriteLine($"| tirs affiches (%) | {F(100.0*shown/Math.Max(1,shots))} |");
  Console.WriteLine($"| debut affiche -> tir, moyenne (s) | {F(rows.Sum(r=>r.lead)/Math.Max(1,shown))} |");
  Console.WriteLine($"| debut affiche -> tir, p10 / mediane / p90 (s) | {F(Q(.1))} / {F(Q(.5))} / {F(Q(.9))} |");
  Console.WriteLine($"| tirs affiches moins de 3 s apres l'ouverture (%) | {F(100.0*leads.Count(x=>x<3)/Math.Max(1,leads.Length))} |");
  Console.WriteLine($"| tirs dont l'action a commence avant l'ouverture (%) | {F(100.0*rows.Sum(r=>r.late)/Math.Max(1,shown))} |");
  Console.WriteLine($"| debut d'action manque, moyenne par tir affiche (s, contexte plafonne a {HighlightContextCap} s) | {F(rows.Sum(r=>r.missed)/Math.Max(1,shown))} |");
  Console.WriteLine($"| ouvertures ballon deja frappe (%) | {F(100.0*rows.Sum(r=>r.inFlight)/Math.Max(1,rows.Sum(r=>r.windows)))} |");
  Console.WriteLine($"| buts : debut affiche -> but, moyenne (s) | {F(rows.Sum(r=>r.leadGoal)/Math.Max(1,goals))} |");
  Console.WriteLine($"| buts dont l'action a commence avant l'ouverture (%) | {F(100.0*rows.Sum(r=>r.goalsLate)/Math.Max(1,goals))} |");
  Console.WriteLine($"| dernier tir -> fermeture, moyenne (s) | {F(rows.Sum(r=>r.tail)/Math.Max(1,rows.Sum(r=>r.shotWindows)))} |");
  Console.WriteLine($"| fenetres par match | {F(rows.Sum(r=>r.windows)/(double)n)} |");
  Console.WriteLine($"| coupures de moins de 5 s entre deux fenetres, par match | {F(rows.Sum(r=>r.shortGaps)/(double)n)} |");
  Console.WriteLine($"| retours au tableau de bord de moins de {HighlightFlashSeconds} s reelles, par match | {F(rows.Sum(r=>r.flashGaps)/(double)n)} |");
  Console.WriteLine($"| reprises de la copie d'anticipation par match (2 attendues : une par periode) | {F(rows.Sum(r=>r.resyncs)/(double)n)} |");
  Console.WriteLine($"| duree reelle du match a l'ecran (min) | {F(rows.Sum(r=>r.real)/n/60)} |");
  Console.WriteLine($"| temps de jeu affiche par match (min) | {F(rows.Sum(r=>r.live)/n/60)} |");
 }
 static HighlightRow HighlightMatch(Database db,string home,string away,uint seed,MatchViewingMode mode,int speed,int quiet){
  MatchSimulation New(){var c=new Career{club=home};c.lineup=Career.Select(db,home,c.tactic);var s=MatchSimulation.Create(db,c,away,seed,2700);s.State.professionalRules=true;return s;}
  // Passe 1 : tirs, buts et debut d'action (dernier changement de possession ou derniere remise en jeu du camp qui tire).
  var sim=New();var m=sim.State;var shots=new List<(float time,float start,bool goal)>();int seen=0,side=-1;float start=0;bool dead=true;
  void Pass1(){while(!m.halfTime&&!m.finished){sim.Advance(.1);
   bool stopped=m.restart>0;int now=stopped?-1:MatchSimulation.PossessionSide(m);
   for(;seen<m.events.Count;seen++){var e=m.events[seen];if(e.kind=="shot")shots.Add((e.time,side==e.side?start:e.time,false));else if(e.kind=="goal"&&shots.Count>0&&e.time-shots[shots.Count-1].time<6)shots[shots.Count-1]=(shots[shots.Count-1].time,shots[shots.Count-1].start,true);}
   if(stopped){dead=true;side=-1;}else if(dead){dead=false;side=now>=0?now:m.restartSide;start=m.clock;}else if(now>=0&&now!=side){side=now;start=m.clock;}}}
  Pass1();sim.ResumeHalf();Pass1();
  // Passe 2 : fenetres affichees.
  sim=New();m=sim.State;var view=new MatchBroadcast(sim);view.SetMode(mode);view.QuietSpeed=quiet;
  var windows=new List<(float open,float close,bool inFlight,long openFrame,long closeFrame)>();bool live=false;float open=0;bool flight=false;long frame=0,openFrame=0;
  void Pass2(){while(!m.halfTime&&!m.finished){view.Advance(1f/60,speed);frame++;bool now=!view.Quiet&&!m.halfTime&&!m.finished;
   if(now&&!live){open=m.clock;openFrame=frame;flight=m.ball.kind=="shot"||m.ball.goalAttempt;}if(!now&&live)windows.Add((open,m.clock,flight,openFrame,frame));live=now;}
   if(live){windows.Add((open,m.clock,flight,openFrame,frame));live=false;}}
  Pass2();sim.ResumeHalf();view.ShowLive(4,"Reprise");Pass2();
  var r=new HighlightRow{shots=shots.Count,windows=windows.Count};
  foreach(var w in windows){r.live+=w.close-w.open;if(w.inFlight)r.inFlight++;float last=-1;foreach(var s in shots)if(s.time>=w.open-.05f&&s.time<=w.close)last=s.time;if(last>=0){r.tail+=w.close-last;r.shotWindows++;}}
  for(int i=1;i<windows.Count;i++){float gap=windows[i].open-windows[i-1].close;if(gap<5)r.shortGaps++;if(windows[i].open<2700==windows[i-1].close<2700&&(windows[i].openFrame-windows[i-1].closeFrame)/60f<HighlightFlashSeconds)r.flashGaps++;}
  r.real=frame/60.0;
  r.resyncs=ScoutResyncs(view);
  foreach(var s in shots){
   int at=windows.FindIndex(w=>s.time>=w.open-.25f&&s.time<=w.close+.25f);if(at<0)continue;
   // Une coupure tres courte ne fait pas une nouvelle ouverture : remonter les fenetres collees (moins de 0,5 s).
   while(at>0&&windows[at].open-windows[at-1].close<.5f)at--;
   float lead=Math.Max(0,s.time-windows[at].open),expected=Math.Max(s.start,s.time-HighlightContextCap),missed=Math.Max(0,windows[at].open-expected);
   r.shown++;r.lead+=lead;r.leads.Add(lead);r.missed+=missed;if(missed>.5f)r.late++;
   if(s.goal){r.goals++;r.leadGoal+=lead;if(missed>.5f)r.goalsLate++;}
  }
  return r;
 }
}
