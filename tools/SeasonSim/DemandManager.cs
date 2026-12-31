// Demandes des joueurs pour SeasonSim (--demands promise|explain|refuse|ignore) : répond toujours de la même façon aux demandes
// (place de titulaire, prolongation, départ) et compte demandes, promesses tenues ou rompues, demandes de départ, humeur du vestiaire.
using System;using System.Collections.Generic;using System.Linq;using Touchline.Core;
static class DemandManager{
 static readonly Dictionary<string,int> opened=new();static readonly HashSet<int> seen=new();static int answered;
 public static void Step(Database db,Career c,string mode){
  if(c.world.managerStatus!="employed"||c.management?.stories==null)return;
  foreach(var e in c.management.stories.events.Where(e=>DemandRules.Handles(e.kind)).ToArray()){
   if(seen.Add(e.id))opened[e.kind]=opened.GetValueOrDefault(e.kind)+1;
   if(e.status!="open"||mode=="ignore")continue;
   try{c.ResolveStory(db,e.id,mode);answered++;}catch(InvalidOperationException){} // jour de match : réponse le lendemain
  }
 }
 public static void Print(Database db,Career c,string mode){
  Console.WriteLine("\n## Demandes des joueurs (réponse : "+mode+")\n");
  Console.WriteLine("- Demandes : "+(opened.Count==0?"aucune":string.Join(", ",opened.OrderBy(k=>k.Key).Select(k=>k.Key+" "+k.Value)))+" ; réponses données : "+answered+".");
  var all=c.Promises();Console.WriteLine($"- Promesses : {all.Count} au registre, {all.Count(r=>r.status=="kept")} tenues, {all.Count(r=>r.status=="broken")} rompues, {all.Count(r=>r.status=="open")} en cours, {all.Count(r=>r.status=="void")} annulées ; par type : "+string.Join(", ",all.GroupBy(r=>r.kind).Select(g=>g.Key+" "+g.Count(r=>r.status=="kept")+"/"+g.Count(r=>r.status=="broken"))));
  var w=c.ManagerWord();var squad=c.life.players.Where(p=>db.Find(p.id)?.team==c.club).ToList();
  Console.WriteLine($"- Parole (un an) : {w.score:0} / 100, {w.label} ; demandes de départ ouvertes : {c.departureRequests.Count(r=>r.club==c.club&&r.status=="requested")} ; cohésion {c.EnsureStories().cohesion:0} ; moral moyen {(squad.Count==0?0:squad.Average(p=>p.morale)):0.0}, confiance moyenne {(squad.Count==0?0:squad.Average(p=>p.trust)):0.0} ; confiance du conseil {c.life.boardTrust:0}, statut {c.world.managerStatus}.");
 }
}
