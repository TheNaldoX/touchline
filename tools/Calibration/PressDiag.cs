using System;using System.Collections.Generic;using System.Linq;using System.Text.Json;using System.IO;using System.Threading.Tasks;using Touchline.Core;
// Qui est pres du porteur, et pourquoi : pour chaque pas ou un joueur de champ tient le ballon en jeu, distance de l'adversaire
// de champ le plus proche et intention de cet adversaire. Observateur passif.
// Usage : dotnet run -c Release -- --press [matchs=8] [graine=1]
static partial class P{
 static void PressDiag(string[] a){
  int n=a.Length>0?int.Parse(a[0]):8;uint seed0=a.Length>1?uint.Parse(a[1]):1;
  var db=JsonSerializer.Deserialize<Database>(File.ReadAllText(FindDatabase()),new JsonSerializerOptions{IncludeFields=true});db.Find(db.players[0].id);
  var leagues=db.leagues.Where(l=>!l.scoutingOnly&&l.tier==1).Select(l=>l.id).ToHashSet();
  var clubs=db.clubs.Where(c=>c.playable&&!c.reserve&&leagues.Contains(c.league)).ToArray();
  var rng=new Random((int)seed0);var pairs=new List<(string,string,uint)>();
  while(pairs.Count<n){var h=clubs[rng.Next(clubs.Length)];var cands=clubs.Where(c=>c.league==h.league&&c.id!=h.id).ToArray();if(cands.Length==0)continue;var w=cands[rng.Next(cands.Length)];pairs.Add((h.id,w.id,(uint)rng.Next()));}
  bool detail=Environment.GetEnvironmentVariable("PRESS_DETAIL")=="1";var by=new Dictionary<string,List<float>>();var all=new List<float>();var gate=new object();
  Parallel.For(0,n,new ParallelOptions{MaxDegreeOfParallelism=Environment.ProcessorCount},i=>{
   var local=new List<(string,float)>();MatchSimulation sim=null;
   Play(db,pairs[i].Item1,pairs[i].Item2,pairs[i].Item3,prepare:x=>sim=x,sample:m=>{
    if(m.halfTime||m.finished||m.phase!="play"||m.ball.owner==null)return;var o=Array.Find(m.actors,p=>p.id==m.ball.owner);if(o==null||o.slot==0)return;
    Actor best=null;float d=1e9f;foreach(var p in m.actors){if(p.sentOff||p.side==o.side||p.slot==0)continue;float x=Point.Distance(p.position,o.position);if(x<d){d=x;best=p;}}
    if(best!=null){string k=best.intent??"";if(detail&&(k=="press"||k=="delay")){float g=Point.Distance(o.position,new Point(-sim.Direction(best.side)*52.5f,0));k+=best.pressCommit>0?" engage":g<24?" zone but":g<34?" zone 24-34":" cadre";}local.Add((k,d));}
   });
   lock(gate)foreach(var (k,d) in local){all.Add(d);if(!by.TryGetValue(k,out var l))by[k]=l=new List<float>();l.Add(d);}
  });
  float Med(List<float> l){var s=l.OrderBy(x=>x).ToList();return s[s.Count/2];}
  Console.WriteLine($"porteur de champ : adversaire le plus proche, mediane {Med(all):0.00} m, a moins de 2 m {all.Count(x=>x<2)*100.0/all.Count:0.0} %, pas {all.Count}");
  foreach(var kv in by.OrderByDescending(k=>k.Value.Count))Console.WriteLine($"  {kv.Key,-16} part {kv.Value.Count*100.0/all.Count,5:0.0} %  mediane {Med(kv.Value),5:0.00} m  <2 m {kv.Value.Count(x=>x<2)*100.0/kv.Value.Count,5:0.0} %  part des pas <2 m {kv.Value.Count(x=>x<2)*100.0/all.Count,5:0.0} %");
 }
}
static partial class P{
 // Meme mesure que JockeyTests.CarrierIsNotShadowedAtArmsLengthAwayFromGoal, pour regler son seuil.
 static void JockeyMatch(string[] a){
  // --jockey-match [n] : n matchs 176-160 a partir de la graine 731 (1 par defaut, celui de JockeyTests).
  int n=a.Length>0?int.Parse(a[0]):1;
  var db=JsonSerializer.Deserialize<Database>(File.ReadAllText(FindDatabase()),new JsonSerializerOptions{IncludeFields=true});db.Find(db.players[0].id);
  var career=new Career{club="176"};career.lineup=Career.Select(db,career.club,career.tactic);int steps=0,close=0;
  for(uint seed=731;seed<731+n;seed++){var s=MatchSimulation.Create(db,career,"160",seed);var m=s.State;
  while(!m.finished){if(m.halfTime){s.ResumeHalf();continue;}s.Advance(.1);if(m.phase!="play"||m.ball.owner==null)continue;
   Actor o=null;foreach(var x in m.actors)if(x.id==m.ball.owner)o=x;if(o==null||o.slot==0)continue;
   float goalX=-s.Direction(1-o.side)*52.5f;if(Point.Distance(o.position,new Point(goalX,0))<MatchSimulation.JockeyDangerFar)continue;
   float nearest=1e9f;foreach(var x in m.actors){if(x.sentOff||x.side==o.side||x.slot==0)continue;nearest=Math.Min(nearest,Point.Distance(x.position,o.position));}
   steps++;if(nearest<2)close++;}}
  Console.WriteLine($"{n} match(s) 176-160 a partir de la graine 731 : porteur avec un adversaire a moins de 2 m, hors zone de but : {close} / {steps} = {close*100.0/steps:0.0} %");
 }
}
