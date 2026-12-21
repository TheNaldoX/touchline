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

        [Test] public void PercentileAndPer90AreBounded()
        {
            Assert.AreEqual(-1f,PlayerAnalytics.Percentile(1,new float[0]));Assert.AreEqual(-1f,PlayerAnalytics.Percentile(1,null));
            var pop=new float[]{1,2,3,4};Assert.AreEqual(100f*3.5f/4f*0f+87.5f,PlayerAnalytics.Percentile(4,pop),1e-3f);Assert.AreEqual(0f,PlayerAnalytics.Percentile(0,pop));Assert.AreEqual(100f,PlayerAnalytics.Percentile(9,pop));
            Assert.AreEqual(0f,PlayerAnalytics.Per90(5,0));Assert.AreEqual(1f,PlayerAnalytics.Per90(2,180),1e-5f);
        }
        [Test] public void SpreadLoadAndValueGapLabels()
        {
            Assert.AreEqual(-1f,PlayerAnalytics.RatingSpread(new float[]{6,7}));Assert.AreEqual(0f,PlayerAnalytics.RatingSpread(new float[]{6,6,6,6}),1e-5f);
            Assert.AreEqual("Très régulier",PlayerAnalytics.SpreadLabel(.2f));Assert.AreEqual("Irrégulier",PlayerAnalytics.SpreadLabel(1.5f));Assert.AreEqual("Pas assez de matchs",PlayerAnalytics.SpreadLabel(-1));
            var notes=new[]{new MatchNote{day=100,minutes=90},new MatchNote{day=95,minutes=60},new MatchNote{day=10,minutes=90}};
            Assert.AreEqual(150,PlayerAnalytics.RecentMinutes(notes,100));Assert.AreEqual("Charge légère",PlayerAnalytics.LoadLabel(150));Assert.AreEqual("Charge lourde",PlayerAnalytics.LoadLabel(600));
            Assert.IsTrue(float.IsNaN(PlayerAnalytics.ValueGap(-1,50)));Assert.AreEqual("Rend plus qu'il ne coûte",PlayerAnalytics.ValueGapLabel(PlayerAnalytics.ValueGap(90,40)));Assert.AreEqual("Coûte plus qu'il ne rend",PlayerAnalytics.ValueGapLabel(-30));
        }
        [Test] public void SimilarPlayersAreClosestInProfile()
        {
            PlayerRates R(string id,float g,float a,float k,float t,float r)=>new PlayerRates{id=id,group="FW",minutes=900,goals=g,assists=a,keyPasses=k,tackles=t,rating=r};
            var target=R("t",.8f,.2f,1.5f,.3f,7f);var pool=new List<PlayerRates>{R("far",0,1,0,3,5f),R("near",.75f,.25f,1.4f,.3f,6.9f),R("mid",.4f,.4f,1f,1f,6.5f)};
            var sim=PlayerAnalytics.Similar(target,pool,2);Assert.AreEqual("near",sim[0].id);Assert.AreEqual(2,sim.Count);Assert.AreEqual(0,PlayerAnalytics.Similar(target,new List<PlayerRates>(),3).Count);
        }
        [Test] public void PlayerCardHandlesMissingAndMinimalData()
        {
            Assert.IsNull(c.BuildPlayerDataCard(db,"p0",c.world.year));
            var id=db.Squad(c.club).First(p=>!p.Goalkeeper).id;
            c.playerStats.Add(new PlayerStatLine{id=id,name="X",club=c.club,group="MF",season=c.world.year,apps=2,minutes=120,goals=1,ratingSum=13f});
            var card=c.BuildPlayerDataCard(db,id,c.world.year);Assert.IsNotNull(card);Assert.Greater(card.rows.Count,3);
            foreach(var row in card.rows)Assert.AreEqual(-1f,row.leaguePct);   // moins de 450 minutes : aucun rang
            Assert.IsTrue(card.rows.Any(r=>r.def.measuredOnly&&!r.available));Assert.AreEqual(0,card.similar.Count);Assert.IsTrue(float.IsNaN(card.valueGap));
            c.playerStats.Add(new PlayerStatLine{id="other",name="Y",club=c.club,group="MF",season=c.world.year,apps=10,minutes=900,goals=2,ratingSum=65f});
            c.playerStats.Add(new PlayerStatLine{id=id,name="X",club=c.club,group="MF",season=c.world.year-1,apps=20,minutes=1800,goals=5,ratingSum=130f});
            Assert.IsNotNull(c.BuildPlayerDataCard(db,id,c.world.year-1));
        }
        [Test] public void ShotRowsCarryTheKeyPassAndOldRowsStillParse()
        {
            var rows=DataCenter.ParseShots("12|88|47|85|G|0|p5|c|p7;40|70|20|30|O|0|p5|p");
            Assert.AreEqual("p7",rows[0].keyPass);Assert.AreEqual("",rows[1].keyPass);
            var rec=new DataMatchRecord{shots="12|88|47|100|G|0|p5|c|p7;40|70|20|300|O|0|p5|p|p5;3|1|1|500|S|1|p9|p|p5"};
            var t=PlayerAnalytics.ShotTotals(new[]{rec},"p5");Assert.AreEqual(.4f,t.xg,1e-4f);Assert.AreEqual(2,t.shots);Assert.AreEqual(.1f,PlayerAnalytics.ShotTotals(new[]{rec},"p7").xa,1e-4f);
        }

        [Test] public void AcwrRiskAndAdviceFollowTheGameRules()
        {
            Assert.AreEqual(-1f,HealthAnalytics.Acwr(90,0));Assert.AreEqual(1f,HealthAnalytics.Acwr(90,360),1e-4f);Assert.AreEqual(2f,HealthAnalytics.Acwr(180,360),1e-4f);
            Assert.AreEqual(.9f,HealthAnalytics.MatchInjuryRiskPct(100,0,1),1e-4f);
            Assert.Greater(HealthAnalytics.MatchInjuryRiskPct(50,0,1),HealthAnalytics.MatchInjuryRiskPct(90,0,1));
            Assert.Greater(HealthAnalytics.MatchInjuryRiskPct(80,1.6f,1),HealthAnalytics.MatchInjuryRiskPct(80,.6f,1));Assert.Greater(HealthAnalytics.MatchInjuryRiskPct(80,1,2),HealthAnalytics.MatchInjuryRiskPct(80,1,1));
            Assert.AreEqual(HealthAnalytics.MatchInjuryRiskPct(100,0,1),HealthAnalytics.MatchInjuryRiskPct(150,0,.2f),1e-4f);   // bornes : condition 0-100, rechute au moins x1
            string tone;Assert.AreEqual("Indisponible",HealthAnalytics.Advice(true,0,100,1,0,out tone));Assert.AreEqual("red",tone);
            Assert.AreEqual("Ménager : repos conseillé",HealthAnalytics.Advice(false,0.9f,50,1,200,out tone));
            Assert.AreEqual("Charge élevée : faire tourner",HealthAnalytics.Advice(false,1f,85,1.8f,300,out tone));Assert.AreEqual("orange",tone);
            Assert.AreEqual("Frais : peut jouer plus",HealthAnalytics.Advice(false,.9f,95,.5f,90,out tone));Assert.AreEqual("lime",tone);
            Assert.AreEqual("Rien à signaler",HealthAnalytics.Advice(false,1f,80,1f,300,out tone));
        }
        [Test] public void HealthSummaryCoversTheSquadAndWorksWithoutNotes()
        {
            var h=c.BuildHealth(db);Assert.AreEqual(db.Squad(c.club).Count,h.rows.Count);Assert.AreEqual(0,h.injured);
            foreach(var r in h.rows){Assert.AreEqual(-1f,r.acwr);Assert.AreEqual(-1,r.restDays);Assert.Greater(r.riskPct,0f);}
            var p=db.Squad(c.club)[0];p.fitness=40;var low=c.BuildHealth(db);Assert.IsTrue(low.rows.First(r=>r.id==p.id).tone=="red");Assert.AreEqual(p.id,low.rows[0].id);
            Assert.AreEqual(0,new Career().BuildHealth(db).rows.Count);
        }

        [Test] public void XgCurveIsCumulativeAndBounded()
        {
            var shots=new[]{new ShotRow{minute=10,side=0,xg=.5f,outcome='G'},new ShotRow{minute=10,side=1,xg=.1f},new ShotRow{minute=95,side=0,xg=.2f},new ShotRow{minute=-3,side=1,xg=.2f}};
            var c=MatchReports.Curve(shots);Assert.AreEqual(0f,c.us[9]);Assert.AreEqual(.5f,c.us[10],1e-5f);Assert.AreEqual(.7f,c.us[90],1e-5f);Assert.AreEqual(.3f,c.them[90],1e-5f);Assert.AreEqual(.2f,c.them[0],1e-5f);
            Assert.AreEqual(0f,MatchReports.Curve(null).us[90]);Assert.AreEqual(1,MatchReports.KeyMoments(shots).Count(s=>s.outcome=='G'));Assert.AreEqual(0,MatchReports.KeyMoments(null).Count);
        }
        [Test] public void CompareUsesTheOtherMatchesOfTheSeason()
        {
            var a=R(2,0,2f,.5f);a.possF=60;var b=R(0,1,1f,1.5f);b.possF=40;var c2=R(1,1,1f,1f);
            var rows=MatchReports.Compare(a,new[]{a,b,c2});var xg=rows.First(r=>r.label=="xG pour");Assert.IsTrue(xg.hasSeason);Assert.AreEqual(1f,xg.season,1e-4f);Assert.IsTrue(xg.Better);
            var against=rows.First(r=>r.label=="xG contre");Assert.IsTrue(against.Better);
            var alone=MatchReports.Compare(a,new[]{a});Assert.IsFalse(alone.First().hasSeason);Assert.IsFalse(alone.First().Better);
        }
        [Test] public void HeadToHeadListsOnlyOfficialMeetingsWithThatOpponent()
        {
            var fx=new[]{new Fixture{id="1",league="fra.1",home="c0",away="c1",hg=2,ag=0,played=true,day=10},new Fixture{id="2",league="fra.1",home="c1",away="c0",hg=1,ag=1,played=true,day=20},
                new Fixture{id="3",league="friendly",home="c0",away="c1",hg=5,ag=0,played=true,day=30},new Fixture{id="4",league="fra.1",home="c0",away="c2",hg=1,ag=0,played=true,day=40},new Fixture{id="5",league="fra.1",home="c0",away="c1",hg=0,ag=0,played=false,day=50},new Fixture{id="1",league="fra.1",home="c0",away="c1",hg=2,ag=0,played=true,day=10}};
            var h=MatchReports.Meetings(fx,new[]{new DataMatchRecord{opponent="c1",day=10,xgF=1.5f,season=2026}},"c0","c1");
            Assert.AreEqual(2,h.meetings.Count);Assert.AreEqual(1,h.Won);Assert.AreEqual(1,h.Drawn);Assert.AreEqual(3,h.GoalsFor);Assert.AreEqual(20,h.meetings[0].day);Assert.IsTrue(h.meetings[1].hasXg);Assert.IsFalse(h.meetings[0].hasXg);
            Assert.AreEqual(0,MatchReports.Meetings(null,null,"c0","c1").meetings.Count);Assert.AreEqual(0,c.HeadToHeadWith("c1").meetings.Count);Assert.AreEqual(0,c.MatchDayNotes(1,2026).Count);
        }

        [Test] public void AdjustedRatingIsBoundedAndNeutralAtSix()
        {
            Assert.AreEqual(0f,RecruitmentAnalytics.AdjustedRating(0,70,70));Assert.AreEqual(6f,RecruitmentAnalytics.AdjustedRating(6,70,90),1e-5f);
            Assert.AreEqual(7f,RecruitmentAnalytics.AdjustedRating(7,70,70),1e-5f);Assert.AreEqual(6f+1f*1.3f,RecruitmentAnalytics.AdjustedRating(7,50,100),1e-4f);Assert.AreEqual(6f+1f*.7f,RecruitmentAnalytics.AdjustedRating(7,100,10),1e-4f);
            Assert.AreEqual(7f,RecruitmentAnalytics.AdjustedRating(7,0,80),1e-5f);   // niveau inconnu : pas d'ajustement
            var levels=RecruitmentAnalytics.LeagueLevels(db);Assert.AreEqual(65f,levels["fra.1"],1e-3f);
        }
        [Test] public void ScoutBoardRanksValueForMoneyAndFilters()
        {
            var others=db.Squad("c1").Where(p=>!p.Goalkeeper).Take(4).ToList();
            for(int k=0;k<others.Count;k++){others[k].value=k==0?1000000:20000000;others[k].age=k==3?35:24;
                c.playerStats.Add(new PlayerStatLine{id=others[k].id,name=others[k].name,club="c1",group="MF",season=c.world.year,apps=10,minutes=900,goals=k,ratingSum=(k==0?7.5f:6.5f)*10});}
            var board=c.BuildScoutBoard(db,new ScoutFilter());Assert.AreEqual(4,board.Count);Assert.AreEqual(others[0].id,board[0].rates.id);Assert.Greater(board[0].gap,board[3].gap);
            Assert.AreEqual(3,c.BuildScoutBoard(db,new ScoutFilter{maxAge=30}).Count);Assert.AreEqual(1,c.BuildScoutBoard(db,new ScoutFilter{maxValue=2000000}).Count);Assert.AreEqual(0,c.BuildScoutBoard(db,new ScoutFilter{group="GK"}).Count);
            Assert.AreEqual(0,c.BuildScoutBoard(db,new ScoutFilter{minMinutes=5000}).Count);Assert.AreEqual(others[3].id,c.BuildScoutBoard(db,new ScoutFilter{sort="goals"})[0].rates.id);
            Assert.AreEqual(0,new Career().BuildScoutBoard(db,null).Count);
        }

        [Test] public void CumulativeSeriesStartAtZeroAndAddUp()
        {
            var recs=new[]{new DataMatchRecord{gf=2,ga=0,xgF=1.5f,xgA=.5f},new DataMatchRecord{gf=0,ga=0,xgF=.5f,xgA=.5f}};
            var t=SeasonTrends.Cumulative(recs);Assert.AreEqual(2,t.matches);Assert.AreEqual(0f,t.points[0]);Assert.AreEqual(3f,t.points[1]);Assert.AreEqual(4f,t.points[2]);Assert.AreEqual(2f,t.goalDiff[2]);Assert.AreEqual(1f,t.xgDiff[2],1e-5f);
            Assert.Greater(t.expected[2],t.expected[1]);Assert.AreEqual(1,SeasonTrends.Cumulative(null).points.Length);
        }
        [Test] public void ProjectionUsesRealPaceThenBlendsExpected()
        {
            Assert.IsFalse(SeasonTrends.Project(0,0,38,null).available);
            var few=SeasonTrends.Project(4,8,34,new List<DataMatchRecord>());Assert.IsTrue(few.available);Assert.IsFalse(few.usesExpected);Assert.AreEqual(2f,few.rate,1e-5f);Assert.AreEqual(8+34*2f,few.projected,1e-3f);
            var recs=Enumerable.Range(0,10).Select(i=>new DataMatchRecord{gf=1,ga=0,xgF=.5f,xgA=1.5f}).ToList();
            var p=SeasonTrends.Project(10,30,28,recs);Assert.IsTrue(p.usesExpected);Assert.Less(p.rate,p.ppg);Assert.AreEqual(30+28*p.rate,p.projected,1e-3f);
            Assert.LessOrEqual(p.low,p.projected);Assert.GreaterOrEqual(p.high,p.projected);Assert.LessOrEqual(p.high,30+3*28);Assert.GreaterOrEqual(p.low,30);
            Assert.AreEqual(SeasonTrends.DefaultPointsSd,SeasonTrends.PointsSd(new List<DataMatchRecord>()));
            var done=SeasonTrends.Project(38,80,0,null);Assert.AreEqual(80f,done.projected);Assert.AreEqual(80f,done.low);Assert.AreEqual(80f,done.high);
        }
        [Test] public void CsvHasHeaderOneRowPerMatchAndFrenchDecimals()
        {
            var recs=new[]{new DataMatchRecord{season=2026,day=12,comp="fra.1",opponent="c1",home=true,gf=2,ga=1,xgF=1.25f,xgA=.5f}};
            var csv=SeasonTrends.MatchesCsv(recs,id=>"Club; \"un\"",id=>"Championnat");var lines=csv.TrimEnd('\n').Split('\n');
            Assert.AreEqual(2,lines.Length);Assert.IsTrue(lines[1].Contains("1,25"));Assert.IsTrue(lines[1].Contains("\"Club; \"\"un\"\"\""));
            Assert.AreEqual(1,SeasonTrends.MatchesCsv(null,null,null).TrimEnd('\n').Split('\n').Length);
        }
        [Test] public void HomeAwaySplitSeparatesVenues()
        {
            var recs=new[]{new DataMatchRecord{home=true,gf=1,ga=0,xgF=1,xgA=0},new DataMatchRecord{home=false,gf=0,ga=2,xgF=0,xgA=1},new DataMatchRecord{home=true,gf=1,ga=1}};
            var h=SeasonTrends.Split(recs,true);var a=SeasonTrends.Split(recs,false);Assert.AreEqual(2,h.matches);Assert.AreEqual(4,h.points);Assert.AreEqual(1,a.matches);Assert.AreEqual(0,a.points);Assert.AreEqual(0f,new HomeAwaySplit().Ppg);
        }
        [Test] public void ProjectionIsEmptyWithoutWorld(){Assert.IsFalse(new Career().BuildSeasonProjection().available);}

        // Le tableau de bord se redessine (dépliage du Fold) sans monde de carrière chargé : le budget de transferts vaut 0 au lieu de lever une exception.
        [Test] public void TransferBudgetIsZeroWithoutLifeOrWorld()
        {
            Assert.AreEqual(0L,new Career().TransferBudget);
            c.world=null;Assert.AreEqual(0L,c.TransferBudget);
        }
    }
}
