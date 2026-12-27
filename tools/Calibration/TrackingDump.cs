using System;using System.Collections.Generic;using System.Globalization;using System.IO;using System.Linq;using System.Text;using System.Text.Json;using System.Threading.Tasks;using Touchline.Core;
// Ecrit les positions des 22 joueurs et du ballon de matchs entiers, au format lu par tools/RealCompare/compare.py
// (meme mesures que sur des donnees de suivi reelles). Observateur passif : aucun tirage, rien de modifie.
// Usage : dotnet run -c Release -- --track [matchs=4] [graine=1] [dossier=track-out]
static partial class P{
 static void DumpTracking(string[] a){
  int n=a.Length>0?int.Parse(a[0]):4;uint seed0=a.Length>1?uint.Parse(a[1]):1;string dir=a.Length>2?a[2]:"track-out";Directory.CreateDirectory(dir);
  var db=JsonSerializer.Deserialize<Database>(File.ReadAllText(FindDatabase()),new JsonSerializerOptions{IncludeFields=true});db.Find(db.players[0].id);
  var leagues=db.leagues.Where(l=>!l.scoutingOnly&&l.tier==1).Select(l=>l.id).ToHashSet();
  var clubs=db.clubs.Where(c=>c.playable&&!c.reserve&&leagues.Contains(c.league)).ToArray();
  var rng=new Random((int)seed0);var pairs=new List<(string,string,uint)>(); // memes affiches que la calibration pour une graine donnee
  while(pairs.Count<n){var h=clubs[rng.Next(clubs.Length)];var cands=clubs.Where(c=>c.league==h.league&&c.id!=h.id).ToArray();if(cands.Length==0)continue;var w=cands[rng.Next(cands.Length)];pairs.Add((h.id,w.id,(uint)rng.Next()));}
  var inv=CultureInfo.InvariantCulture;
  Parallel.For(0,n,new ParallelOptions{MaxDegreeOfParallelism=Environment.ProcessorCount},i=>{
   var sb=new StringBuilder(8<<20);var ev=new StringBuilder();MatchSimulation sim=null;int seen=0;
   // Une ligne par pas de 0,1 s : horloge, periode, en jeu (1/0), sens d'attaque du camp 0, porteur (indice d'acteur, -1 sinon), ballon x z hauteur, puis x z par acteur (nan si expulse).
   var st=Play(db,pairs[i].Item1,pairs[i].Item2,pairs[i].Item3,prepare:x=>{sim=x;var h=new StringBuilder("#actors");foreach(var p in x.State.actors)h.Append(' ').Append(p.side).Append(':').Append(p.slot);sb.AppendLine(h.ToString());},sample:m=>{
    if(m.halfTime||m.finished)return;int owner=-1;if(m.ball.owner!=null)owner=Array.FindIndex(m.actors,p=>p.id==m.ball.owner);
    sb.Append(m.clock.ToString("0.0",inv)).Append(',').Append(m.period).Append(',').Append(m.phase=="play"?1:0).Append(',').Append(sim.Direction(0)).Append(',').Append(owner).Append(',')
      .Append(m.ball.position.x.ToString("0.00",inv)).Append(',').Append(m.ball.position.z.ToString("0.00",inv)).Append(',').Append(m.ball.height.ToString("0.00",inv));
    foreach(var p in m.actors){if(p.sentOff)sb.Append(",nan,nan");else sb.Append(',').Append(p.position.x.ToString("0.00",inv)).Append(',').Append(p.position.z.ToString("0.00",inv));}
    sb.Append('\n');
    for(;seen<m.events.Count;seen++){var e=m.events[seen];ev.Append(m.clock.ToString("0.0",inv)).Append(',').Append(m.period).Append(',').Append(e.kind).Append(',').Append(e.side).Append(',').Append(Array.FindIndex(m.actors,p=>p.id==e.player)).Append(',').Append(Array.FindIndex(m.actors,p=>p.id==e.receiver)).Append('\n');}
   });
   if(st.error){Console.WriteLine($"match {i} : erreur {st.err}");return;}
   File.WriteAllText(Path.Combine(dir,$"match-{i:00}-tracking.csv"),sb.ToString());File.WriteAllText(Path.Combine(dir,$"match-{i:00}-events.csv"),ev.ToString());
  });
  Console.WriteLine($"{n} matchs ecrits dans {dir}");
 }
}
