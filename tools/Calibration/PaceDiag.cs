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
  var all=new Dictionary<string,double[]>();object gate=new object();double jumps=0,flips=0,up=0,down=0;
  Parallel.For(0,n,i=>{
   var loc=new Dictionary<string,double[]>();var v1=new float[22];var v2=new float[22];Point[] targets=null;var last=new Point[22];var lastIntent=new string[22];var flipAt=new float[22];var before=new string[22];double j=0,fl=0,u=0,dn=0;bool was=false;
   Play(db,pairs[i].Item1,pairs[i].Item2,pairs[i].Item3,prepare:x=>{targets=(Point[])typeof(MatchSimulation).GetField("targets",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).GetValue(x);},sample:m=>{
    bool play=m.phase=="play";
    for(int k=0;k<22;k++){var p=m.actors[k];float v=p.velocity.Length;
     if(play&&p.slot>0&&!p.sentOff){string key=p.action!="run"&&p.action!="idle"?"["+p.action+"]":p.intent;if(!loc.TryGetValue(key,out var s))loc[key]=s=new double[4];float acc=(v-v2[k])/.2f;s[0]++;s[1]+=v;if(Math.Abs(acc)>3){s[2]++;if(acc>0)u++;else dn++;}if(v>5.5f)s[3]++;
      // Saut de destination : plus de 3 m en un pas. Changement d'avis : retour a l'intention quittee il y a moins de 1,5 s.
      if(was&&Point.Distance(targets[k],last[k])>3)j++;
      if(was&&p.intent!=lastIntent[k]){if(p.intent==before[k]&&m.clock-flipAt[k]<1.5f)fl++;before[k]=lastIntent[k];flipAt[k]=m.clock;}}
     last[k]=targets[k];lastIntent[k]=p.intent;v2[k]=v1[k];v1[k]=v;}
    was=play;});
   lock(gate){jumps+=j;flips+=fl;up+=u;down+=dn;foreach(var kv in loc){if(!all.TryGetValue(kv.Key,out var s))all[kv.Key]=s=new double[4];for(int q=0;q<4;q++)s[q]+=kv.Value[q];}}});
  double total=all.Values.Sum(s=>s[0]),hard=all.Values.Sum(s=>s[2]),fast=all.Values.Sum(s=>s[3]);
  Console.WriteLine($"Part des pas a |a|>3 m/s2 : {100*hard/total:0.0} % (acceleration {100*up/total:0.0}, freinage {100*down/total:0.0}) ; a plus de 5,5 m/s : {100*fast/total:0.0} %");
  Console.WriteLine($"Par match : sauts de destination de plus de 3 m en un pas {jumps/n:0} ; changements d'avis (retour a l'intention quittee depuis moins de 1,5 s) {flips/n:0}");
  Console.WriteLine("intention | part du temps % | vitesse moyenne | pas a |a|>3 (% de l'intention) | part du total des |a|>3 % | part du total >5,5 m/s %");
  foreach(var kv in all.OrderByDescending(x=>x.Value[2]))Console.WriteLine(string.Format(CultureInfo.InvariantCulture,"{0,-18} {1,5:0.0} {2,5:0.00} {3,5:0.0} {4,5:0.0} {5,5:0.0}",kv.Key,100*kv.Value[0]/total,kv.Value[1]/kv.Value[0],100*kv.Value[2]/kv.Value[0],100*kv.Value[2]/hard,100*kv.Value[3]/fast));
 }
 // --stride n graine : passes au sol des joueurs de champ lances (plus de 2 m/s au debut du geste, jeu en cours) : part de celles ou le passeur
 // tombe sous 1 m/s pendant le geste (passe a l'arret), allure au debut, a la fin du geste (0,6 s) et 1 s apres le debut. Idem pour le controle du pied.
 static void PassStride(string[] a){
  int n=a.Length>0?int.Parse(a[0]):8;uint seed0=a.Length>1?uint.Parse(a[1]):1;
  var db=JsonSerializer.Deserialize<Database>(File.ReadAllText(FindDatabase()),new JsonSerializerOptions{IncludeFields=true});db.Find(db.players[0].id);
  var leagues=db.leagues.Where(l=>!l.scoutingOnly&&l.tier==1).Select(l=>l.id).ToHashSet();var clubs=db.clubs.Where(c=>c.playable&&!c.reserve&&leagues.Contains(c.league)).ToArray();
  var rng=new Random((int)seed0);var pairs=new List<(string,string,uint)>();
  while(pairs.Count<n){var h=clubs[rng.Next(clubs.Length)];var cands=clubs.Where(c=>c.league==h.league&&c.id!=h.id).ToArray();if(cands.Length==0)continue;var w=cands[rng.Next(cands.Length)];pairs.Add((h.id,w.id,(uint)rng.Next()));}
  var sum=new double[2,7];object gate=new object(); // [passe|controle, passes lancees, arrets, v debut, v fin, v a 1 s, tous gestes, duree]
  Parallel.For(0,n,i=>{
   var loc=new double[2,7];var seq=new int[22];var kind=new int[22];var t0=new float[22];var v0=new float[22];var vmin=new float[22];var vend=new float[22];var open=new bool[22];var ended=new bool[22];
   for(int k=0;k<22;k++){seq[k]=-1;kind[k]=-1;}
   Play(db,pairs[i].Item1,pairs[i].Item2,pairs[i].Item3,sample:m=>{
    for(int k=0;k<22;k++){var p=m.actors[k];float v=p.velocity.Length;
     if(open[k]){float age=m.clock-t0[k];
      if(!ended[k]){vmin[k]=Math.Min(vmin[k],v);if(age>=.6f||p.actionSequence!=seq[k]&&age>.25f){ended[k]=true;vend[k]=v;}}
      if(age>=1f||m.phase!="play"){if(age>=1f&&ended[k]){int c=kind[k];loc[c,0]++;if(vmin[k]<1)loc[c,1]++;loc[c,2]+=v0[k];loc[c,3]+=vend[k];loc[c,4]+=v;}open[k]=false;}}
     bool pass=p.action=="kick"&&(p.actionKind=="pass"||p.actionKind=="through"||p.actionKind=="cutback")&&p.actionHeight<.3f,control=p.action=="control"&&p.actionKind=="control-foot";
     if((pass||control)&&p.actionSequence!=seq[k]&&m.phase=="play"&&p.slot>0&&!open[k]){seq[k]=p.actionSequence;int c=pass?0:1;loc[c,5]++;
      if(v>2){open[k]=true;ended[k]=false;kind[k]=c;t0[k]=m.clock;v0[k]=v;vmin[k]=v;}}
     else if(!(pass||control))seq[k]=seq[k];}
   });
   lock(gate){for(int c=0;c<2;c++)for(int q=0;q<7;q++)sum[c,q]+=loc[c,q];}});
  for(int c=0;c<2;c++){double launched=Math.Max(1,sum[c,0]);
   Console.WriteLine(string.Format(CultureInfo.InvariantCulture,"{0} : {1:0.0} par match, dont lances (plus de 2 m/s) {2:0.0} ; parmi eux, arret pendant le geste (moins de 1 m/s) {3:0.0} % ; allure au debut {4:0.00} m/s, a la fin du geste {5:0.00}, 1 s apres le debut {6:0.00}",
    c==0?"Passes au sol":"Controles du pied",sum[c,5]/n,sum[c,0]/n,100*sum[c,1]/launched,sum[c,2]/launched,sum[c,3]/launched,sum[c,4]/launched));}
 }
}
