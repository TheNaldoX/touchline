using System;using System.Collections.Generic;using System.Globalization;using System.IO;using System.Linq;using System.Text;using System.Text.Json;using System.Threading.Tasks;using Touchline.Core;
// Diagnostic d'allure. --pace graine acteur debut duree : trace d'un joueur (vitesse, intention, distance et vitesse de sa destination).
// --pace-by n graine : par intention, part du temps, vitesse moyenne et part des pas a plus de 3 m/s2 (variation de vitesse sur 0,2 s, jeu en cours).
static partial class P{
 static void PaceDiag(string[] a){
  uint seed0=a.Length>0?uint.Parse(a[0]):1;int who=a.Length>1?int.Parse(a[1]):3;float from=a.Length>2?float.Parse(a[2],CultureInfo.InvariantCulture):300,len=a.Length>3?float.Parse(a[3],CultureInfo.InvariantCulture):40;
  var db=JsonSerializer.Deserialize<Database>(File.ReadAllText(FindDatabase()),new JsonSerializerOptions{IncludeFields=true});db.Find(db.players[0].id);
  var leagues=db.leagues.Where(l=>!l.scoutingOnly&&l.tier==1).Select(l=>l.id).ToHashSet();var clubs=db.clubs.Where(c=>c.playable&&!c.reserve&&leagues.Contains(c.league)).ToArray();
  var rng=new Random((int)seed0);var h=clubs[rng.Next(clubs.Length)];var cands=clubs.Where(c=>c.league==h.league&&c.id!=h.id).ToArray();var w=cands[rng.Next(cands.Length)];uint seed=(uint)rng.Next();
  MatchSimulation sim=null;Point[] targets=null;Point prevT=default;
  Play(db,h.id,w.id,seed,prepare:x=>{sim=x;targets=(Point[])typeof(MatchSimulation).GetField("targets",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).GetValue(x);},sample:m=>{
   if(m.period!=1||m.clock<from||m.clock>from+len){prevT=targets[who];return;}
   var p=m.actors[who];var t=targets[who];
   Console.WriteLine(string.Format(CultureInfo.InvariantCulture,"{0,7:0.0} {1,-14} {2,-8} v={3,5:0.00} dist={4,6:0.00} vcible={5,6:0.00} balle={6,5:0.0} {7}",m.clock,p.intent,p.action,p.velocity.Length,Point.Distance(t,p.position),Point.Distance(t,prevT)/.1f,Point.Distance(m.ball.position,p.position),m.phase));
   prevT=t;});
 }
 static void PaceBy(string[] a){
  int n=a.Length>0?int.Parse(a[0]):8;uint seed0=a.Length>1?uint.Parse(a[1]):1;
  var db=JsonSerializer.Deserialize<Database>(File.ReadAllText(FindDatabase()),new JsonSerializerOptions{IncludeFields=true});db.Find(db.players[0].id);
  var leagues=db.leagues.Where(l=>!l.scoutingOnly&&l.tier==1).Select(l=>l.id).ToHashSet();var clubs=db.clubs.Where(c=>c.playable&&!c.reserve&&leagues.Contains(c.league)).ToArray();
  var rng=new Random((int)seed0);var pairs=new List<(string,string,uint)>();
  while(pairs.Count<n){var h=clubs[rng.Next(clubs.Length)];var cands=clubs.Where(c=>c.league==h.league&&c.id!=h.id).ToArray();if(cands.Length==0)continue;var w=cands[rng.Next(cands.Length)];pairs.Add((h.id,w.id,(uint)rng.Next()));}
  MatchSimulation.MoDbgOn=Environment.GetEnvironmentVariable("PACE_DBG")=="2";var dbg=new Dictionary<string,int>();var all=new Dictionary<string,double[]>();object gate=new object();double jumps=0,flips=0,up=0,down=0;
  Parallel.For(0,n,i=>{
   var loc=new Dictionary<string,double[]>();var v1=new float[22];var v2=new float[22];Point[] targets=null;var last=new Point[22];var lastIntent=new string[22];var flipAt=new float[22];var before=new string[22];double j=0,fl=0,u=0,dn=0;bool was=false;
   Play(db,pairs[i].Item1,pairs[i].Item2,pairs[i].Item3,prepare:x=>{targets=(Point[])typeof(MatchSimulation).GetField("targets",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).GetValue(x);},sample:m=>{
    bool play=m.phase=="play";
    for(int k=0;k<22;k++){var p=m.actors[k];float v=p.velocity.Length;
     if(play&&p.slot>0&&!p.sentOff){string key=p.action!="run"&&p.action!="idle"?"["+p.action+"]":p.intent;if(!loc.TryGetValue(key,out var s))loc[key]=s=new double[4];float acc=(v-v2[k])/.2f;s[0]++;s[1]+=v;if(Math.Abs(acc)>3){s[2]++;if(acc>0)u++;else dn++;}if(v>5.5f)s[3]++;
      // Saut de destination : plus de 3 m en un pas. Changement d'avis : retour a l'intention quittee il y a moins de 1,5 s.
      if(was&&Point.Distance(targets[k],last[k])>3){j++;if(Environment.GetEnvironmentVariable("PACE_DBG")=="1"){string kk="J "+lastIntent[k]+">"+p.intent;lock(dbg){dbg.TryGetValue(kk,out var c);dbg[kk]=c+1;}}}
      if(was&&p.intent!=lastIntent[k]){if(p.intent==before[k]&&m.clock-flipAt[k]<1.5f){fl++;if(Environment.GetEnvironmentVariable("PACE_DBG")=="1"){string kk="F "+lastIntent[k]+">"+p.intent;lock(dbg){dbg.TryGetValue(kk,out var c);dbg[kk]=c+1;}}}before[k]=lastIntent[k];flipAt[k]=m.clock;}}
     last[k]=targets[k];lastIntent[k]=p.intent;v2[k]=v1[k];v1[k]=v;}
    was=play;});
   lock(gate){jumps+=j;flips+=fl;up+=u;down+=dn;foreach(var kv in loc){if(!all.TryGetValue(kv.Key,out var s))all[kv.Key]=s=new double[4];for(int q=0;q<4;q++)s[q]+=kv.Value[q];}}});
  double total=all.Values.Sum(s=>s[0]),hard=all.Values.Sum(s=>s[2]),fast=all.Values.Sum(s=>s[3]);
  Console.WriteLine($"Part des pas a |a|>3 m/s2 : {100*hard/total:0.0} % (acceleration {100*up/total:0.0}, freinage {100*down/total:0.0}) ; a plus de 5,5 m/s : {100*fast/total:0.0} %");
  foreach(var kv in MatchSimulation.MoDbg.OrderByDescending(x=>x.Value).Take(30))Console.WriteLine($"   M {kv.Key} {kv.Value/(double)n:0}");
  foreach(var kv in dbg.OrderByDescending(x=>x.Value).Take(40))Console.WriteLine($"   {kv.Key} {kv.Value/(double)n:0}");
  Console.WriteLine($"Par match : sauts de destination de plus de 3 m en un pas {jumps/n:0} ; changements d'avis (retour a l'intention quittee depuis moins de 1,5 s) {flips/n:0}");
  Console.WriteLine("intention | part du temps % | vitesse moyenne | pas a |a|>3 (% de l'intention) | part du total des |a|>3 % | part du total >5,5 m/s %");
  foreach(var kv in all.OrderByDescending(x=>x.Value[2]))Console.WriteLine(string.Format(CultureInfo.InvariantCulture,"{0,-18} {1,5:0.0} {2,5:0.00} {3,5:0.0} {4,5:0.0} {5,5:0.0}",kv.Key,100*kv.Value[0]/total,kv.Value[1]/kv.Value[0],100*kv.Value[2]/kv.Value[0],100*kv.Value[2]/hard,100*kv.Value[3]/fast));
 }
}
