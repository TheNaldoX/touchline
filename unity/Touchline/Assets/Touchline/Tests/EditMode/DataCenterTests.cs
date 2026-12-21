using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Touchline.Core;

namespace Touchline.Tests
{
    // Centre des données, lot 1 : observateur passif, lignes de match, formules d'équipe, anciennes sauvegardes.
    public class DataCenterTests
    {
        Database db;Career c;
        [SetUp] public void Setup(){db=ManagementTestKit.NewDatabase();c=ManagementTestKit.NewCareer(db);}
        static DataMatchRecord R(int gf,int ga,float xf,float xa,int day=1,int season=2026,string comp="fra.1")=>new DataMatchRecord{season=season,day=day,comp=comp,gf=gf,ga=ga,xgF=xf,xgA=xa,possF=55,shotsF=10,shotsA=8};

        [Test] public void OutcomeProbabilitiesSumToOneAndFollowXg()
        {
            var o=TeamAnalytics.Outcome(2f,.5f);Assert.AreEqual(1f,o.win+o.draw+o.loss,1e-4f);Assert.Greater(o.win,o.loss);
            var even=TeamAnalytics.Outcome(1.2f,1.2f);Assert.AreEqual(even.win,even.loss,1e-4f);
            Assert.AreEqual(1f,TeamAnalytics.Outcome(0,0).draw,1e-3f);
            Assert.Greater(TeamAnalytics.ExpectedPoints(3f,.2f),2.5f);Assert.LessOrEqual(TeamAnalytics.ExpectedPoints(30f,0),3f);
        }
        [Test] public void AggregateHandlesEmptyAndComputesLuck()
        {
            var empty=TeamAnalytics.Aggregate(new DataMatchRecord[0]);Assert.AreEqual(0,empty.matches);Assert.IsFalse(empty.hasPpdaF);Assert.IsFalse(empty.hasTilt);
            Assert.AreEqual(0,TeamAnalytics.Aggregate(null).matches);
            var t=TeamAnalytics.Aggregate(new[]{R(3,0,.4f,1.5f),R(1,1,1f,1f)});
            Assert.AreEqual(4,t.points);Assert.AreEqual(2,t.matches);Assert.AreEqual(1,t.won);Assert.AreEqual(1,t.drawn);
            Assert.Less(t.xPoints,t.points);Assert.Greater(t.LuckPoints,0);
        }
        [Test] public void PpdaAndTiltAreBoundedAndUndefinedWithoutData()
        {
            Assert.AreEqual(-1f,TeamAnalytics.Ppda(100,0));Assert.AreEqual(10f,TeamAnalytics.Ppda(100,10));
            Assert.AreEqual(.5f,TeamAnalytics.FieldTilt(0,0));Assert.AreEqual(.75f,TeamAnalytics.FieldTilt(30,10),1e-5f);
            var r=R(1,0,1,1);r.oppZonePasses=120;r.defActionsF=12;r.finalThirdF=30;r.finalThirdA=10;
            var t=TeamAnalytics.Aggregate(new[]{r});Assert.IsTrue(t.hasPpdaF);Assert.AreEqual(10f,t.ppdaF,1e-4f);Assert.IsFalse(t.hasPpdaA);Assert.AreEqual(.75f,t.tilt,1e-4f);
        }
        [Test] public void FilterByCompetitionSeasonAndLast()
        {
            var all=new List<DataMatchRecord>{R(1,0,1,1,3),R(0,0,1,1,1),R(2,0,1,1,2,2025),R(1,1,1,1,4,2026,"cup.1")};
            Assert.AreEqual(3,TeamAnalytics.Filter(all,2026,"",0,null).Count);
            Assert.AreEqual(2,TeamAnalytics.Filter(all,2026,"L",0,id=>id=="fra.1").Count);
            Assert.AreEqual(1,TeamAnalytics.Filter(all,2026,"cup.1",0,null).Count);Assert.AreEqual(1,TeamAnalytics.Filter(all,2026,"C",0,id=>id=="fra.1").Count);
            var last=TeamAnalytics.Filter(all,-1,"",2,null);Assert.AreEqual(2,last.Count);Assert.AreEqual(4,last[1].day);
            Assert.AreEqual(0,TeamAnalytics.Filter(null,-1,"",0,null).Count);
            Assert.AreEqual("N",TeamAnalytics.FormLetters(last,1)[0]);
        }
        [Test] public void MovingAverageAndShotZones()
        {
            var m=TeamAnalytics.MovingAverage(new float[]{1,3,5},2);Assert.AreEqual(1f,m[0]);Assert.AreEqual(2f,m[1]);Assert.AreEqual(4f,m[2]);
            Assert.AreEqual(0,TeamAnalytics.ShotZone(.99f,.5f));Assert.AreEqual(1,TeamAnalytics.ShotZone(.9f,.5f));Assert.AreEqual(4,TeamAnalytics.ShotZone(.3f,.5f));
            var z=TeamAnalytics.ZoneStats(new[]{new ShotRow{u=.99f,v=.5f,xg=.5f,outcome='G'}});Assert.AreEqual(1,z[0].shots);Assert.AreEqual(1,z[0].goals);
        }
        [Test] public void ShotStringRoundTrips()
        {
            var rows=DataCenter.ParseShots("12|88|47|85|G|0|p5|c;40|70|20|30|O|1|p9|p;bad");
            Assert.AreEqual(2,rows.Count);Assert.AreEqual('G',rows[0].outcome);Assert.AreEqual('c',rows[0].origin);Assert.AreEqual(.085f,rows[0].xg,.0005f);Assert.AreEqual("p9",rows[1].player);
            Assert.AreEqual(0,DataCenter.ParseShots("").Count);Assert.AreEqual(1,DataCenter.ParseLinks("a>b>4;x").Count);
        }
        [Test] public void CellOfIsBounded()
        {
            Assert.AreEqual(0,MatchDataCapture.CellOf(-52.5f,-34f));Assert.AreEqual(MatchDataCapture.Cells-1,MatchDataCapture.CellOf(52.5f,34f));
            Assert.AreEqual(0,MatchDataCapture.CellOf(-500,-500));Assert.AreEqual(MatchDataCapture.Cells-1,MatchDataCapture.CellOf(500,500));
        }
        [Test] public void CaptureIsPassiveAndRecordsAFullMatch()
        {
            var opp=db.clubs.First(x=>x.id!=c.club).id;
            var a=MatchSimulation.Create(db,new Career{club=c.club,lineup=(string[])c.lineup.Clone(),tactic=c.tactic.Copy()},opp,731,360);
            var b=MatchSimulation.Create(db,new Career{club=c.club,lineup=(string[])c.lineup.Clone(),tactic=c.tactic.Copy()},opp,731,360);
            a.PlayToEnd();b.PlayToEnd();
            Assert.AreEqual(JsonUtility.ToJson(a.State.score),JsonUtility.ToJson(b.State.score));Assert.AreEqual(a.State.events.Count,b.State.events.Count);
            Assert.AreEqual(a.State.metrics[0].xg,b.State.metrics[0].xg,0f);
            var d=a.State.data;Assert.IsNotNull(d);Assert.Greater(d.tick,100);Assert.Greater(d.heat.Count,10);
            foreach(var h in d.heat)Assert.AreEqual(h.n,h.cells.Sum());Assert.Greater(d.passesDone[0]+d.passesDone[1],20);Assert.Greater(d.links.Count,5);
            var rec=DataCenter.Build(a.State,2026,5,"fra.1",opp,true);
            Assert.AreEqual(a.State.score[0],rec.gf);Assert.AreEqual(a.State.shots[0]+a.State.shots[1],DataCenter.ParseShots(rec.shots).Count);
        }
        [Test] public void RecordingIsSkippedForFriendliesAndPrunesOldDetail()
        {
            var st=c.DataState();Assert.IsNotNull(st);
            st.matches.Add(new DataMatchRecord{season=2024,shots="1|2|3|4|G|0|p|p",links="a>b>2"});st.matches.Add(new DataMatchRecord{season=2026,shots="x"});
            st.players.Add(new DataPlayerSeason{id="p1",season=2022});
            DataCenter.Prune(st,2026);Assert.AreEqual("",st.matches[0].shots);Assert.AreEqual("x",st.matches[1].shots);Assert.AreEqual(0,st.players.Count);
        }
        [Test] public void OldSaveWithoutStateLoadsWithEmptyCenter()
        {
            var json=JsonUtility.ToJson(c.world);var back=JsonUtility.FromJson<CareerWorld>(json.Replace("\"dataCenter\"","\"unknownField\""));
            Assert.IsNotNull(back.dataCenter);Assert.AreEqual(0,back.dataCenter.matches.Count);
        }
    }
}
