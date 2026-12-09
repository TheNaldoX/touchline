using System;using System.Collections.Generic;using System.Linq;using System.Text.Json;using System.IO;using System.Threading.Tasks;using Touchline.Core;
static partial class P{
 const float BoxMinX=36f,BoxHalfWidth=20.15f,UnmarkedGap=2.5f,LineSpreadMax=12f,CompactMax=35f,SupportReach=20f;
 class DiagRes{public int crosses,crossUnmarked,attInBox,attUnmarked;public int lineFrames,ownHalfFrames,thirdFrames,oopFrames,supportFrames,compactFrames,pens;}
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
    var b=m.ball;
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
   });r.pens=s.pens;});
  double A(Func<DiagRes,double> f)=>res.Average(f);var F=System.Globalization.CultureInfo.InvariantCulture;
  Console.WriteLine(string.Format(F,"n={0} seed={1}\ncrosses/m {2:0.00}, crosses with >=1 unmarked in box {3:0.00}, attackers in box/cross {4:0.00}, unmarked/cross {5:0.00}\nline spread>{6}m s/m {7:0.0}\nno-forward-option carrier final third s/m {8:0.0}\ncompactness>{9}m s/m {10:0.0}\npens/m {11:0.00}\ndenominators s/m: own-half-opp-possession {12:0.0}, carrier central final third {13:0.0}, out-of-possession {14:0.0}",n,seed0,A(r=>r.crosses),A(r=>r.crossUnmarked),res.Sum(r=>r.attInBox)/(double)Math.Max(1,res.Sum(r=>r.crosses)),res.Sum(r=>r.attUnmarked)/(double)Math.Max(1,res.Sum(r=>r.crosses)),LineSpreadMax,A(r=>r.lineFrames)*.1,A(r=>r.supportFrames)*.1,CompactMax,A(r=>r.compactFrames)*.1,A(r=>r.pens),A(r=>r.ownHalfFrames)*.1,A(r=>r.thirdFrames)*.1,A(r=>r.oopFrames)*.1));
 }
}
