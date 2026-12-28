using System;using System.IO;using System.Linq;using System.Text.Json;using Touchline.Core;
// Diagnostic : premier pas ou une position ou une vitesse devient NaN (--nan domicile exterieur graine periode).
static partial class P{
 static void NanDiag(string[] a){
  var db=JsonSerializer.Deserialize<Database>(File.ReadAllText(FindDatabase()),new JsonSerializerOptions{IncludeFields=true});db.Find(db.players[0].id);
  var career=new Career{club=a[0]};career.lineup=Career.Select(db,career.club,career.tactic);var s=MatchSimulation.Create(db,career,a[1],uint.Parse(a[2]),int.Parse(a[3]));var m=s.State;
  bool Bad(Point p)=>float.IsNaN(p.x)||float.IsNaN(p.z);string prev="";
  while(!m.finished){ if(m.halfTime){s.ResumeHalf();continue;}
   string snap=$"clock {m.clock:0.0} phase {m.phase} ball {m.ball.kind} owner {m.ball.owner} to {m.ball.to} pos {m.ball.position.x:0.00},{m.ball.position.z:0.00} v {m.ball.velocity.x:0.00},{m.ball.velocity.z:0.00} end {m.ball.end.x:0.0},{m.ball.end.z:0.0} dur {m.ball.duration:0.00} el {m.ball.elapsed:0.00}";
   try{s.Advance(.1);}catch(Exception e){Console.WriteLine("exception "+e.Message+"\navant : "+snap);break;}
   bool bad=Bad(m.ball.position)||Bad(m.ball.velocity);string who="ballon";
   foreach(var p in m.actors)if(Bad(p.position)||Bad(p.velocity)||float.IsNaN(p.angle)){bad=true;who=$"acteur {p.side}:{p.slot} {p.intent}/{p.action}/{p.actionKind} pos {p.position.x},{p.position.z} v {p.velocity.x},{p.velocity.z} angle {p.angle}";break;}
   if(bad){Console.WriteLine("NaN : "+who+"\navant : "+snap+"\napres : "+$"clock {m.clock:0.0} phase {m.phase} ball {m.ball.kind} pos {m.ball.position.x},{m.ball.position.z} v {m.ball.velocity.x},{m.ball.velocity.z}");return;}
   prev=snap;}
  Console.WriteLine("aucun NaN, score "+m.score[0]+"-"+m.score[1]);
 }
}
