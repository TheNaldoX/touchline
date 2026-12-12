using System;using System.Collections.Generic;using System.Linq;using System.Text.Json;using System.IO;using System.Threading.Tasks;using Touchline.Core;using Touchline.Analysis;
static partial class P{
 const float BoxMinX=36f,BoxHalfWidth=20.15f,UnmarkedGap=2.5f,LineSpreadMax=12f,CompactMax=35f,SupportReach=20f;
 class DiagRes{public double[] sh=new double[8];public Touchline.Analysis.DecisionAuditObserver da;public int crosses,crossUnmarked,attInBox,attUnmarked;public Touchline.Analysis.BehindLineObserver bl;public Touchline.Analysis.CounterObserver co2;public Touchline.Analysis.RestartCauseObserver ti=new Touchline.Analysis.RestartCauseObserver("throw-in"),co=new Touchline.Analysis.RestartCauseObserver("corner"),gk=new Touchline.Analysis.RestartCauseObserver("goal-kick");public int fkDirect,fkDirectGoals,fkDirectOnTarget,goalsAll,goalsCorner,goalsFreeKick,goalsPenalty;public int overlapFrames,overlapRuns;public HashSet<string> overlapOn=new HashSet<string>();public int lineFrames,ownHalfFrames,thirdFrames,oopFrames,supportFrames,compactFrames,pens;}
 static void Diag(string[] a){
  int n=a.Length>0?int.Parse(a[0]):200;uint seed0=a.Length>1?uint.Parse(a[1]):1;
  var db=JsonSerializer.Deserialize<Database>(File.ReadAllText(FindDatabase()),new JsonSerializerOptions{IncludeFields=true});db.Find(db.players[0].id);
  var leagues=db.leagues.Where(l=>!l.scoutingOnly&&l.tier==1).Select(l=>l.id).ToHashSet();
  var clubs=db.clubs.Where(c=>c.playable&&!c.reserve&&leagues.Contains(c.league)).ToArray();
  var rng=new Random((int)seed0);var pairs=new List<(string,string,uint)>();
  while(pairs.Count<n){var h=clubs[rng.Next(clubs.Length)];var cands=clubs.Where(c=>c.league==h.league&&c.id!=h.id).ToArray();if(cands.Length==0)continue;var w=cands[rng.Next(cands.Length)];pairs.Add((h.id,w.id,(uint)rng.Next()));}
  var res=new DiagRes[n];
  Parallel.For(0,n,i=>{var r=new DiagRes();res[i]=r;MatchSimulation sim=null;string key=null;
   var s=Play(db,pairs[i].Item1,pairs[i].Item2,pairs[i].Item3,prepare:x=>sim=x,sample:m=>{
    r.da??=new Touchline.Analysis.DecisionAuditObserver(sim.Direction);r.da.Sample(m);r.bl??=new Touchline.Analysis.BehindLineObserver(sim.Direction);r.bl.Sample(m);r.co2??=new Touchline.Analysis.CounterObserver(sim.Direction,sd=>sim.State.turnoverCounter||sim.Tactic(sd).counterAttack||sim.Tactic(1-sd).mentality>=.65f);r.co2.Sample(m);r.ti.Sample(m);r.co.Sample(m);r.gk.Sample(m);
    var b=m.ball;
    foreach(var oa in m.actors){if(oa.overlap>0){r.overlapFrames++;if(r.overlapOn.Add(oa.id))r.overlapRuns++;}else r.overlapOn.Remove(oa.id);}
    if(b.kind=="cross"&&b.duration>0&&b.elapsed/b.duration>=.74f){string k=b.from+b.start.x+b.start.z;if(k!=key){key=k;r.crosses++;int dir=sim.Direction(b.side);bool any=false;
      foreach(var at in m.actors){if(at.sentOff||at.side!=b.side||at.slot==0||at.id==b.from)continue;if(at.position.x*dir<BoxMinX||Math.Abs(at.position.z)>BoxHalfWidth)continue;
       float nd=99;foreach(var d in m.actors)if(!d.sentOff&&d.side!=b.side&&d.slot>0)nd=Math.Min(nd,Point.Distance(d.position,at.position));
       r.attInBox++;if(nd>UnmarkedGap){r.attUnmarked++;any=true;}}
      if(any)r.crossUnmarked++;}}
    if(m.phase!="play"&&m.phase!=null&&m.restart>0)return;
    if(string.IsNullOrEmpty(b.owner))return;
    int ds=1-b.side;int dd=sim.Direction(ds),ad=sim.Direction(b.side);var tD=sim.Tactic(ds);var tA=sim.Tactic(b.side);
    float lo=999,hi=-999,mid=-999;
    foreach(var p in m.actors){if(p.sentOff||p.side!=ds||p.slot==0)continue;float y=tD.withoutBall[p.slot].y;float x=p.position.x*dd;if(y<38){lo=Math.Min(lo,x);hi=Math.Max(hi,x);}else if(y<60)mid=Math.Max(mid,x);}
    if(hi>-999&&b.position.x*dd<0){r.ownHalfFrames++;if(hi-lo>LineSpreadMax)r.lineFrames++;}
    if(hi>-999&&mid>-999)r.oopFrames++;
    if(hi>-999&&mid>-999&&mid-lo>CompactMax)r.compactFrames++;
    foreach(var o in m.actors)if(o.id==b.owner){float f1=-100,f2=-100;foreach(var dq in m.actors)if(!dq.sentOff&&dq.side!=o.side){float xx=dq.position.x*ad;if(xx>f1){f2=f1;f1=xx;}else if(xx>f2)f2=xx;}
    if(o.position.x*ad>17.5f&&o.position.x*ad<40f&&f2-o.position.x*ad>3f){r.thirdFrames++;bool opt=false;foreach(var t in m.actors)if(!t.sentOff&&t.side==o.side&&t.slot>0&&t!=o&&(t.position.x-o.position.x)*ad>1&&Point.Distance(t.position,o.position)<SupportReach){opt=true;break;}if(!opt)r.supportFrames++;}break;}
   },observe:m=>{string last=null;string rk=null;float rt=-99;int rs=-1;for(int ei=0;ei<m.events.Count-1;ei++){var e0=m.events[ei];var e1=m.events[ei+1];if(e0.kind=="free-kick"&&e1.kind=="shot"&&e1.side==e0.side&&e1.time-e0.time<45&&e1.text!=null&&!e1.text.Contains("tête")){r.fkDirect++;if(ei+2<m.events.Count&&m.events[ei+2].kind=="goal"&&m.events[ei+2].player==e1.player&&m.events[ei+2].time-e1.time<6)r.fkDirectGoals++;}}
   foreach(var e in m.events){if(e.kind=="corner"||e.kind=="free-kick"||e.kind=="penalty"){rk=e.kind;rt=e.time;rs=e.side;}else if(e.kind=="goal"){r.goalsAll++;if(rk!=null&&e.side==rs&&e.time-rt<(rk=="penalty"?60:45)){if(rk=="corner")r.goalsCorner++;else if(rk=="free-kick")r.goalsFreeKick++;else r.goalsPenalty++;}rk=null;}else if(e.kind=="throw-in"||e.kind=="goal-kick"||e.kind=="kickoff")rk=null;}bool lh=false;float lx=0;foreach(var e in m.events){if(e.kind=="shot"){last=e.player;lh=e.text!=null&&e.text.Contains("tête");lx=e.xg;r.sh[lh?0:4]++;r.sh[lh?1:5]+=lx;}else if(e.kind=="goal"&&last!=null&&e.player==last){r.sh[lh?2:6]++;last=null;}}});r.pens=s.pens;});
  Console.WriteLine(string.Format(System.Globalization.CultureInfo.InvariantCulture,"overlap runs/m {0:0.0}, overlap seconds/m {1:0.0}",res.Average(r=>r.overlapRuns),res.Average(r=>r.overlapFrames)*.1));
  {double g=Math.Max(1,res.Sum(r=>r.goalsAll));Console.WriteLine(string.Format(System.Globalization.CultureInfo.InvariantCulture,"set-piece goals: corner {0:0.0}% free-kick {1:0.0}% penalty {2:0.0}% total {3:0.0}% of {4:0.00} goals/m",100*res.Sum(r=>r.goalsCorner)/g,100*res.Sum(r=>r.goalsFreeKick)/g,100*res.Sum(r=>r.goalsPenalty)/g,100*res.Sum(r=>r.goalsCorner+r.goalsFreeKick+r.goalsPenalty)/g,g/n));}
  Console.WriteLine(string.Format(System.Globalization.CultureInfo.InvariantCulture,"direct free-kick shots/m {0:0.00}, goals/m {1:0.000}, goal rate {2:0.0}%",res.Average(r=>r.fkDirect),res.Average(r=>r.fkDirectGoals),100.0*res.Sum(r=>r.fkDirectGoals)/Math.Max(1,res.Sum(r=>r.fkDirect))));
  {var D=new double[8];foreach(var r in res)for(int q=0;q<8;q++)D[q]+=r.sh[q];Console.WriteLine(string.Format(System.Globalization.CultureInfo.InvariantCulture,"shots/m (header | other): header {0:0.00} xG {1:0.00} goals {2:0.00} | other {3:0.00} xG {4:0.00} goals {5:0.00}; goals from shots in event log only (no rebounds)",D[0]/n,D[1]/n,D[2]/n,D[4]/n,D[5]/n,D[6]/n));}
  double A(Func<DiagRes,double> f)=>res.Average(f);var F=System.Globalization.CultureInfo.InvariantCulture;
  Console.WriteLine(string.Format(F,"n={0} seed={1}\ncrosses/m {2:0.00}, crosses with >=1 unmarked in box {3:0.00}, attackers in box/cross {4:0.00}, unmarked/cross {5:0.00}\nline spread>{6}m s/m {7:0.0}\nno-forward-option carrier final third s/m {8:0.0}\ncompactness>{9}m s/m {10:0.0}\npens/m {11:0.00}\ndenominators s/m: own-half-opp-possession {12:0.0}, carrier central final third {13:0.0}, out-of-possession {14:0.0}",n,seed0,A(r=>r.crosses),A(r=>r.crossUnmarked),res.Sum(r=>r.attInBox)/(double)Math.Max(1,res.Sum(r=>r.crosses)),res.Sum(r=>r.attUnmarked)/(double)Math.Max(1,res.Sum(r=>r.crosses)),LineSpreadMax,A(r=>r.lineFrames)*.1,A(r=>r.supportFrames)*.1,CompactMax,A(r=>r.compactFrames)*.1,A(r=>r.pens),A(r=>r.ownHalfFrames)*.1,A(r=>r.thirdFrames)*.1,A(r=>r.oopFrames)*.1));
  {var tot=new double[7];foreach(var r in res)for(int q=0;q<7;q++)tot[q]+=r.da.Counts[q];var order=Enumerable.Range(0,7).OrderByDescending(q=>tot[q]);
   Console.WriteLine("decision audit (illogical decisions/m, ranked): "+string.Join("; ",order.Select(q=>Touchline.Analysis.DecisionAuditObserver.Labels[q]+" "+(tot[q]/n).ToString("0.00",F))));}
  int rc=res.Sum(r=>r.bl.Receptions),sh=res.Sum(r=>r.bl.Shots),gl=res.Sum(r=>r.bl.Goals);
  Console.WriteLine(string.Format(F,"receptions behind the line (controlled, >={0}m from own goal, goal seen under >={6} rad, |z|<={7}m, no outfield defender goalside)/m {1:0.00}, shot by receiver within {2}s {3:0.0}%, goals {4:0.00}/m ({5:0.0}% of receptions)",BehindLineObserver.MinAttackDepth,rc/(double)n,BehindLineObserver.FollowSeconds,100.0*sh/Math.Max(1,rc),gl/(double)n,100.0*gl/Math.Max(1,rc),BehindLineObserver.MinShotAngle,BehindLineObserver.MaxLateral));
  {var f=new int[5];foreach(var r in res)for(int q=0;q<5;q++)f[q]+=r.co2.Fate[q];double ft=Math.Max(1,f.Sum());Console.WriteLine("counter fates %: lost<28m "+(100*f[0]/ft).ToString("0.0",F)+", lost after 28m "+(100*f[1]/ft).ToString("0.0",F)+", kept not reaching 28m "+(100*f[2]/ft).ToString("0.0",F)+", kept after 28m no shot "+(100*f[3]/ft).ToString("0.0",F)+", shot "+(100*f[4]/ft).ToString("0.0",F));}
  Console.WriteLine(string.Format(F,"counter-attacks (ball won before x={6}m with >={0} outfield opponents passed)/m {1:0.00}, shot by the winner within {2}s {3:0.0}%, shots from counters/m {4:0.00}; ball reached x>=17.5m in window {7:0.0}%, ball lost again {8:0.0}%, shots within 10s of any turnover {9:0.0}%; shots by receiver after a reception behind the line/m {5:0.00}",CounterObserver.CommittedMin,res.Sum(r=>r.co2.Counters)/(double)n,CounterObserver.ShotWindow,100.0*res.Sum(r=>r.co2.CounterShots)/Math.Max(1,res.Sum(r=>r.co2.Counters)),res.Sum(r=>r.co2.CounterShots)/(double)n,sh/(double)n,CounterObserver.OwnHalfMax,100.0*res.Sum(r=>r.co2.CounterThird)/Math.Max(1,res.Sum(r=>r.co2.Counters)),100.0*res.Sum(r=>r.co2.CounterLost)/Math.Max(1,res.Sum(r=>r.co2.Counters)),100.0*res.Sum(r=>r.co2.ShotsSoonAfterTurnover)/Math.Max(1,res.Sum(r=>r.co2.AllShots))));
  Console.WriteLine("  first outcome within 5s: "+string.Join(", ",BehindLineObserver.OutcomeLabels.Select((l,i)=>l+" "+(100.0*res.Sum(r=>r.bl.Outcomes[i])/Math.Max(1,rc)).ToString("0.0",F)+"%")));
  foreach(var (label,pick) in new (string,Func<DiagRes,Touchline.Analysis.RestartCauseObserver>)[]{("throw-ins",r=>r.ti),("corners",r=>r.co),("goal-kicks",r=>r.gk)}){
   var causes=new SortedDictionary<string,int>();var onsets=new SortedDictionary<string,int>();
   foreach(var r in res){foreach(var kv in pick(r).Causes)causes[kv.Key]=causes.GetValueOrDefault(kv.Key)+kv.Value;foreach(var kv in pick(r).Onsets)onsets[kv.Key]=onsets.GetValueOrDefault(kv.Key)+kv.Value;}
   Console.WriteLine("loose balls/m by origin ("+label+": share leaving that way): "+string.Join(", ",onsets.Where(kv=>kv.Value>=n/10).Select(kv=>kv.Key+" "+(kv.Value/(double)n).ToString("0.00",F)+" ("+(100.0*causes.GetValueOrDefault("loose<-"+kv.Key)/kv.Value).ToString("0",F)+"%)")));
   Console.WriteLine(label+"/m by cause (ball state before exit): "+string.Join(", ",causes.Select(kv=>kv.Key+" "+(kv.Value/(double)n).ToString("0.00",F))));
  }
 }
}
