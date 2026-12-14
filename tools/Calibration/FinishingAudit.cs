using System;using System.Collections.Generic;using System.Globalization;using System.IO;using System.Linq;using System.Text.Json;using System.Threading.Tasks;using Touchline.Core;
// Conversion des tirs (buts / xG) selon la distance, le niveau du tireur et du gardien, et le rôle favori/outsider.
// Usage : dotnet run -c Release -- --finishing [matchs=200] [graine=1] [écart minimal=0]
// Mêmes affiches que le rapport principal ; un écart minimal > 0 ne garde que les affiches d'au moins cet écart de niveau
// (pour mesurer la courbe force → résultat des grands écarts sans simuler des milliers de matchs équilibrés).
// But compté s'il suit le tir du même joueur sans autre tir entre les deux (les reprises de rebond sont des tirs à part) ; penalties exclus.
static partial class P{
 static readonly float[] FinishingDistanceBins={0,8,14,20,25};        // m : bornes basses des classes de distance au but
 static readonly float[] FinishingSkillBins={0,60,68,76,84};          // finition (ou frappes lointaines au-delà de 20 m), 0–99
 static readonly float[] FinishingKeeperBins={0,66,72,78,84};         // note générale du gardien adverse, 0–99
 const float FinishingClearGap=6f;                                    // points : écart « net » de la courbe force → résultat
 class ShotRow{public float dist,xg,skill,keeper,gap;public bool aimed,goal,header;}
 static int Bin(float[] lower,float v){int k=0;for(int i=1;i<lower.Length;i++)if(v>=lower[i])k=i;return k;}
 static readonly Dictionary<string,int> goalsWithoutShot=new(); // buts marqués directement par une action qui n'est pas un tir (centre, passe…), par type d'action
 static void AuditFinishing(string[] a){
  int n=a.Length>0?int.Parse(a[0]):200;int seed0=a.Length>1?int.Parse(a[1]):1;float minGap=a.Length>2?float.Parse(a[2],CultureInfo.InvariantCulture):0;
  var db=JsonSerializer.Deserialize<Database>(File.ReadAllText(FindDatabase()),new JsonSerializerOptions{IncludeFields=true});db.Find(db.players[0].id);
  var leagues=db.leagues.Where(l=>!l.scoutingOnly&&l.tier==1).Select(l=>l.id).ToHashSet();
  var clubs=db.clubs.Where(c=>c.playable&&!c.reserve&&leagues.Contains(c.league)).ToArray();
  var str=clubs.ToDictionary(c=>c.id,c=>db.players.Where(p=>p.team==c.id).OrderByDescending(p=>p.rating).Take(14).Average(p=>(float)p.rating));
  var rng=new Random(seed0);var pairs=new List<(string,string,uint)>();
  while(pairs.Count<n){var h=clubs[rng.Next(clubs.Length)];var cands=clubs.Where(c=>c.league==h.league&&c.id!=h.id).ToArray();if(cands.Length==0)continue;var w=cands[rng.Next(cands.Length)];uint s=(uint)rng.Next();if(Math.Abs(str[h.id]-str[w.id])>=minGap)pairs.Add((h.id,w.id,s));}
  var res=new MatchStats[n];var shots=new List<ShotRow>[n];
  Parallel.For(0,n,new ParallelOptions{MaxDegreeOfParallelism=Environment.ProcessorCount},i=>{var (h,w,s)=pairs[i];var rows=shots[i]=new List<ShotRow>();float gap=str[h]-str[w];int seen=0;var aimed=new List<bool>();
   res[i]=Play(db,h,w,s,sample:m=>{while(seen<m.events.Count){if(m.events[seen].kind=="shot")aimed.Add(m.ball.shotOnTarget);seen++;}},observe:m=>{
    ShotRow last=null;string who=null;int k=0;
    foreach(var e in m.events){
     if(e.kind=="shot"){bool on=k<aimed.Count&&aimed[k];k++;last=null;who=null;if(e.xg>=.75f)continue; // penalty : xG fixe 0,76
      float d=Math.Min(Point.Distance(e.position,new Point(52.5f,0)),Point.Distance(e.position,new Point(-52.5f,0)));var p=db.Find(e.player);var kp=db.Find(m.actors[(1-e.side)*11].id);bool head=e.text!=null&&e.text.Contains("tête");
      last=new ShotRow{dist=d,xg=e.xg,skill=p.Attribute(head?"headingAccuracy":d>20?"longShots":"finishing"),keeper=kp.rating,gap=e.side==0?gap:-gap,aimed=on,header=head};who=e.player;rows.Add(last);}
     else if(e.kind=="goal"&&last!=null&&e.player==who){last.goal=true;last=null;}
     else if(e.kind=="goal"){int gi=m.events.IndexOf(e);var pv=gi>0?m.events[gi-1]:null;if(pv!=null&&pv.kind!="shot"&&pv.player==e.player&&!e.text.Contains("propre but"))lock(goalsWithoutShot)goalsWithoutShot[pv.kind]=goalsWithoutShot.GetValueOrDefault(pv.kind)+1;}
    }});
   res[i].diff=gap;});
  var all=shots.SelectMany(x=>x).ToArray();var inv=CultureInfo.InvariantCulture;
  Console.WriteLine($"Conversion des tirs : {n} matchs, graine {seed0}, écart minimal {minGap.ToString(inv)} pts, {all.Length} tirs hors penalties.\n");
  void Table(string title,float[] lower,Func<ShotRow,float> key,Func<ShotRow,bool> keep){
   Console.WriteLine($"### {title}\n| Classe | Tirs/match | Visés cadre % | xG/tir % | Buts/tir % | Buts / xG |\n|---|---:|---:|---:|---:|---:|");
   for(int k=0;k<lower.Length;k++){var b=all.Where(x=>keep(x)&&Bin(lower,key(x))==k).ToArray();if(b.Length==0)continue;double xg=b.Sum(x=>x.xg),g=b.Count(x=>x.goal);
    Console.WriteLine(string.Format(inv,"| {0}{1} | {2:F2} | {3:F1} | {4:F2} | {5:F2} | {6:F2} |",lower[k],k+1<lower.Length?"–"+lower[k+1]:"+",(double)b.Length/n,100.0*b.Count(x=>x.aimed)/b.Length,100*xg/b.Length,100*g/b.Length,g/Math.Max(.001,xg)));}
   Console.WriteLine();}
  Table("Distance (m), tous tirs",FinishingDistanceBins,x=>x.dist,x=>true);
  Table("Niveau du tireur, tirs au pied <= 20 m",FinishingSkillBins,x=>x.skill,x=>!x.header&&x.dist<=20);
  Table("Niveau du tireur (frappes lointaines), tirs > 20 m",FinishingSkillBins,x=>x.skill,x=>!x.header&&x.dist>20);
  Table("Note du gardien adverse, tirs au pied <= 20 m",FinishingKeeperBins,x=>x.keeper,x=>!x.header&&x.dist<=20);
  Table($"Rôle : outsider (classe 0) / équilibré / favori (classe 2), écart net = {FinishingClearGap} pts",new[]{-100f,-FinishingClearGap+.001f,FinishingClearGap},x=>x.gap,x=>true);
  Console.WriteLine("Buts sans tir (par match) : "+(goalsWithoutShot.Count==0?"aucun":string.Join(", ",goalsWithoutShot.OrderByDescending(x=>x.Value).Select(x=>x.Key+" "+((double)x.Value/n).ToString("F2",inv))))+"\n");
  StrengthReport(res.Where(x=>!x.error).ToArray());
 }
}
