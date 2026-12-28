using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Touchline.Core;

namespace Touchline.Tests
{
    // Centre des données, lot saison : classement mérité, projections de championnat, risque de blessure à venir.
    public class SeasonOutlookTests
    {
        Database db;Career c;
        [SetUp] public void Setup(){db=ManagementTestKit.NewDatabase();c=ManagementTestKit.NewCareer(db);}

        void Play(int n){foreach(var f in c.world.fixtures.Where(f=>f.league=="fra.1"&&!f.played&&!f.knockout).OrderBy(f=>f.day).ThenBy(f=>f.id,System.StringComparer.Ordinal).Take(n).ToList())c.SimulateFixture(db,f);}
        static Standing S(string club,int played,int points,int gf=0,int ga=0)=>new Standing{club=club,played=played,points=points,gf=gf,ga=ga};

        [Test] public void ExpectedPointsFollowTheGoalExpectations()
        {
            float even=SeasonOutlook.ExpectedPoints(1.3f,1.3f),strong=SeasonOutlook.ExpectedPoints(2.4f,.6f),weak=SeasonOutlook.ExpectedPoints(.6f,2.4f);
            Assert.Greater(even,1f);Assert.Less(even,1.5f);Assert.Greater(strong,2.2f);Assert.Less(weak,.6f);
            Assert.LessOrEqual(strong+weak,3.0001f);Assert.Greater(strong+weak,2f);
        }
        [Test] public void SimulatedLeagueFixturesFeedTheDeservedTableWithoutMissingAMatch()
        {
            Play(8);var t=c.BuildDeservedTable();var table=c.Table("fra.1");
            Assert.AreEqual(table.Count,t.rows.Count);Assert.AreEqual(16,t.played);Assert.IsTrue(t.Complete);
            foreach(var r in t.rows){
                var s=table.First(x=>x.club==r.club);
                Assert.AreEqual(s.played,r.matches);Assert.AreEqual(s.points,r.coveredPoints);Assert.AreEqual(s.gf,r.gf);Assert.AreEqual(0,r.engine);
                Assert.GreaterOrEqual(r.xgF,.25f*r.matches-1e-3f);Assert.LessOrEqual(r.xgF,3.4f*r.matches+1e-3f);
                Assert.Greater(r.xPts,0f);Assert.Less(r.xPts,3f*r.matches);
            }
            CollectionAssert.AreEquivalent(Enumerable.Range(1,table.Count),t.rows.Select(r=>r.deservedRank));
        }
        [Test] public void OtherDivisionsAndCupTiesAreNotTracked()
        {
            int before=c.DataState().clubs.Sum(x=>x.matches);
            var cup=new Fixture{id="k1",league="fra.1",home="c1",away="c2",day=1,knockout=true,tie="t"};c.world.fixtures.Add(cup);c.SimulateFixture(db,cup);
            var other=new Fixture{id="o1",league="eng.1",home="c1",away="c2",day=1};c.world.fixtures.Add(other);c.SimulateFixture(db,other);
            Assert.AreEqual(before,c.DataState().clubs.Sum(x=>x.matches));
            var league=new Fixture{id="l1",league="fra.1",home="c1",away="c2",day=1};c.world.fixtures.Add(league);c.SimulateFixture(db,league);
            Assert.AreEqual(before+2,c.DataState().clubs.Sum(x=>x.matches));
        }
        [Test] public void DeservedRankOrdersByExpectedPoints()
        {
            var table=new List<Standing>{S("a",10,25),S("b",10,20),S("c",10,8)};
            var clubs=new List<DataClubSeason>{
                new DataClubSeason{club="a",season=2026,matches=10,points=25,xPts=14f,xgF=12,xgA=11},
                new DataClubSeason{club="b",season=2026,matches=10,points=20,xPts=21f,xgF=18,xgA=8},
                new DataClubSeason{club="c",season=2026,matches=6,points=5,xPts=9f,xgF=7,xgA=9},
                new DataClubSeason{club="a",season=2025,matches=30,points=90,xPts=80f}};
            var t=SeasonOutlook.Deserved(table,clubs,2026);
            Assert.AreEqual(2,t.rows[0].deservedRank);Assert.AreEqual(1,t.rows[1].deservedRank);Assert.AreEqual(3,t.rows[2].deservedRank);
            Assert.AreEqual(11f,t.rows[0].Luck,1e-4f);Assert.AreEqual(1,t.rows[0].RankGap);Assert.AreEqual(-4f,t.rows[2].Luck,1e-4f);
            Assert.IsFalse(t.Complete);Assert.AreEqual(30,t.played);Assert.AreEqual(26,t.covered);
        }
        [Test] public void FinishedSeasonGivesCertainties()
        {
            var table=new List<Standing>{S("a",4,9),S("b",4,7),S("c",4,3),S("d",4,1)};
            var p=SeasonOutlook.Simulate(table,new List<ProjectionFixture>(),null,null,2,1,0,7u,50);
            Assert.IsTrue(p.available);Assert.AreEqual(1f,p.rows[0].title);Assert.AreEqual(0f,p.rows[1].title);
            Assert.AreEqual(1f,p.rows[1].europe);Assert.AreEqual(0f,p.rows[2].europe);Assert.AreEqual(1f,p.rows[3].relegation);Assert.AreEqual(0f,p.rows[2].relegation);
            Assert.AreEqual(9f,p.rows[0].meanPoints);Assert.AreEqual(4,p.rows[3].bestRank);
        }
        [Test] public void ProjectionIsRepeatableAndFavoursTheStrongerSide()
        {
            var table=new List<Standing>{S("a",0,0),S("b",0,0),S("c",0,0),S("d",0,0)};var fixtures=new List<ProjectionFixture>();
            float[] level={2.2f,1.4f,1.4f,.7f};
            for(int h=0;h<4;h++)for(int a=0;a<4;a++)if(h!=a)fixtures.Add(new ProjectionFixture{home=h,away=a,homeGoals=level[h],awayGoals=level[a]});
            var p=SeasonOutlook.Simulate(table,fixtures,null,null,2,1,0,11u,800);var q=SeasonOutlook.Simulate(table,fixtures,null,null,2,1,0,11u,800);
            for(int i=0;i<4;i++){Assert.AreEqual(p.rows[i].title,q.rows[i].title);Assert.AreEqual(p.rows[i].meanPoints,q.rows[i].meanPoints);}
            Assert.AreEqual(1f,p.rows.Sum(r=>r.title),1e-4f);Assert.AreEqual(2f,p.rows.Sum(r=>r.europe),1e-4f);Assert.AreEqual(1f,p.rows.Sum(r=>r.relegation),1e-4f);
            Assert.Greater(p.rows[0].title,.5f);Assert.Greater(p.rows[3].relegation,.5f);Assert.Greater(p.rows[0].meanPoints,p.rows[3].meanPoints);
            Assert.AreEqual(12,p.remaining);
        }
        [Test] public void SimulatedProbabilitiesAreNeverShownAsCertain()
        {
            Assert.AreEqual("<1 %",SeasonOutlook.Percent(0f,false));Assert.AreEqual(">99 %",SeasonOutlook.Percent(1f,false));Assert.AreEqual("37 %",SeasonOutlook.Percent(.372f,false));
            Assert.AreEqual("0 %",SeasonOutlook.Percent(0f,true));Assert.AreEqual("100 %",SeasonOutlook.Percent(1f,true));
            Assert.AreEqual("1er",SeasonOutlook.Ordinal(1));Assert.AreEqual("12e",SeasonOutlook.Ordinal(12));
        }
        [Test] public void SplitGroupsAndReservesFollowTheGameOrder()
        {
            var table=new List<Standing>{S("a",4,3),S("b",4,9),S("c",4,5)};
            // b a plus de points mais joue le groupe du bas : il ne peut pas finir premier.
            var p=SeasonOutlook.Simulate(table,new List<ProjectionFixture>(),new[]{0,1,1},new[]{false,true,true},0,0,1,3u,20);
            Assert.AreEqual(1f,p.rows[0].title);Assert.AreEqual(0f,p.rows[0].promotion,"une réserve ne monte pas");Assert.AreEqual(1f,p.rows[1].promotion);
        }
        [Test] public void GuaranteedEuropeanPlacesComeFromTheQualificationList()
        {
            Assert.AreEqual(3,SeasonOutlook.GuaranteedPlaces(Enumerable.Repeat(18,30),108));
            Assert.AreEqual(5,SeasonOutlook.GuaranteedPlaces(Enumerable.Repeat(20,20),108));
            Assert.AreEqual(0,SeasonOutlook.GuaranteedPlaces(Enumerable.Repeat(18,120),108));
            Assert.AreEqual(4,SeasonOutlook.GuaranteedPlaces(new[]{4,4},108));
        }
        [Test] public void CareerProjectionUsesTheRemainingCalendar()
        {
            Play(3);var p=c.BuildLeagueProjection(db,200);
            Assert.IsTrue(p.available);Assert.AreEqual(4,p.rows.Count);Assert.AreEqual(1f,p.rows.Sum(r=>r.title),1e-3f);
            Assert.AreEqual(c.world.fixtures.Count(f=>f.league=="fra.1"&&!f.played&&!f.knockout),p.remaining);
            Assert.AreEqual(0,p.europePlaces);Assert.AreEqual(0,p.relegationPlaces);   // base de test : quatre clubs, une seule division
            var again=c.BuildLeagueProjection(db,200);
            Assert.AreEqual(p.rows[0].title,again.rows[0].title,"même jour, même projection, sans le générateur de la carrière");
        }
        [Test] public void ProjectionAndOutlookLeaveTheCareerGeneratorAlone()
        {
            var seed=c.life.seed;string table=string.Join(";",c.Table("fra.1").Select(t=>t.club+t.points+"/"+t.gf+"/"+t.ga));
            c.BuildLeagueProjection(db,100);c.BuildInjuryOutlook(db);c.BuildDeservedTable();
            Assert.AreEqual(seed,c.life.seed);Assert.AreEqual(table,string.Join(";",c.Table("fra.1").Select(t=>t.club+t.points+"/"+t.gf+"/"+t.ga)));
        }
        [Test] public void InjuryRiskFollowsTheMatchRule()
        {
            // Un match complet à 100 de condition : fin de match estimée à 100 - 90 x 0,18 = 83,8 ; risque 0,9 % x (1 + 16,2 / 35).
            float one=SeasonOutlook.InjuryRisk(100,new[]{0f},new[]{1f},1f,90f,out float end);
            Assert.AreEqual(100f*.009f*(1+16.2f/35f),one,1e-3f);Assert.AreEqual(83.8f,end,1e-3f);
            Assert.AreEqual(0f,SeasonOutlook.InjuryRisk(100,new[]{0f},new[]{1f},0f,90f,out _),1e-6f);
            float congested=SeasonOutlook.InjuryRisk(100,new[]{0f,3f,3f},new[]{1f,1f,1f},1f,90f,out _),rested=SeasonOutlook.InjuryRisk(100,new[]{0f,30f,30f},new[]{1f,1f,1f},1f,90f,out _);
            Assert.Greater(congested,rested,"moins de récupération entre les matchs, plus de risque");
            Assert.Greater(rested,one);
            Assert.Less(SeasonOutlook.InjuryRisk(100,new[]{0f,3f,3f},new[]{1f,1f,1f},.5f,60f,out _),congested);
            Assert.Greater(SeasonOutlook.InjuryRisk(100,new[]{0f},new[]{2.5f},1f,90f,out _),2f*one);
        }
        [Test] public void RecoveryConstantsMatchADayReallyAdvanced()
        {
            c.world.fixtures.RemoveAll(f=>f.home==c.club||f.away==c.club);
            foreach(var mode in new[]{("balanced",Career.NormalDayRecovery),("heavy",Career.HeavyDayRecovery),("rest",Career.RestDayRecovery)}){
                c.life.training=mode.Item1;foreach(var p in c.life.players)p.fitness=50;
                ManagementTestKit.Days(c,db,1);
                float expected=50+mode.Item2+c.FocusRecoveryBonus()+c.Level("medical")*Career.MedicalRecoveryPerLevel;
                int same=c.life.players.Count(p=>Mathf.Abs(p.fitness-expected)<1e-3f);
                Assert.GreaterOrEqual(same,c.life.players.Count-2,mode.Item1+" : attendu "+expected+", lu "+c.life.players[0].fitness);
            }
        }
        [Test] public void InjuryOutlookCoversTheSquadAndTheNextMatches()
        {
            var o=c.BuildInjuryOutlook(db);
            Assert.AreEqual(db.Squad(c.club).Count,o.rows.Count);Assert.Greater(o.matches,0);Assert.LessOrEqual(o.matches,SeasonOutlook.InjuryHorizonMatches);
            foreach(var r in o.rows.Where(r=>!r.injured)){
                Assert.Greater(r.fullPct,0f);Assert.Less(r.fullPct,60f);
                if(r.share>=0)Assert.LessOrEqual(r.usualPct,r.fullPct+1e-3f);
            }
        }
        [Test] public void ClubTotalsSurviveASaveAndOldSavesStillLoad()
        {
            Play(4);int rows=c.DataState().clubs.Count;Assert.Greater(rows,0);
            var json=JsonUtility.ToJson(c.world);var back=JsonUtility.FromJson<CareerWorld>(json);
            Assert.AreEqual(rows,back.dataCenter.clubs.Count);Assert.AreEqual(c.DataState().clubs[0].xPts,back.dataCenter.clubs[0].xPts,1e-4f);
            var old=JsonUtility.FromJson<CareerWorld>(json.Replace("\"clubs\":[{\"club\"","\"formerField\":[{\"club\""));
            Assert.IsNotNull(old.dataCenter.clubs);Assert.AreEqual(0,old.dataCenter.clubs.Count);
            var state=new DataCenterState();SeasonOutlook.Record(state,2026,"a","b",1.5f,1f,2,0,false);SeasonOutlook.Record(state,2027,"a","c",1.5f,1f,1,1,true);
            Assert.AreEqual(2,state.clubs.Count,"une nouvelle saison efface la précédente");Assert.IsTrue(state.clubs.All(x=>x.season==2027));Assert.AreEqual(1,state.clubs.First(x=>x.club=="a").engine);
            DataCenter.Prune(c.DataState(),c.world.year+1);Assert.AreEqual(0,c.DataState().clubs.Count,"seule la saison en cours est gardée");
        }
    }
}
