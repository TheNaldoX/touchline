using System;
using System.Linq;
using NUnit.Framework;
using Touchline.Core;
using UnityEngine;

namespace Touchline.Tests
{
    public sealed class TacticsDepthTests
    {
        static readonly string[] KnownRoles={"GK","LB","CB","RB","DM","CM","AM","LM","RM","LW","RW","ST"};

        [Test] public void EveryFormationHasElevenCoherentSlots()
        {foreach(var shape in Formations.All)Check(shape);}
        static void Check(string shape)
        {
            var t=new Tactic();t.SetFormation(shape);
            Assert.AreEqual(shape,t.formation);Assert.AreEqual(11,t.withoutBall.Length);Assert.AreEqual(11,t.withBall.Length);
            Assert.AreEqual("GK",t.withoutBall[0].role);Assert.AreEqual(1,t.withoutBall.Count(s=>s.role=="GK"));
            Assert.IsTrue(t.withoutBall.All(s=>KnownRoles.Contains(s.role)&&s.x>=0&&s.x<=100&&s.y>=0&&s.y<=95));
            Assert.AreEqual(11,t.withoutBall.Select(s=>(s.x,s.y)).Distinct().Count(),"two players on the same spot");
            var (d,m,a)=Formations.Lines(shape);Assert.AreEqual(10,d+m+a);
            Assert.AreEqual(d,t.withoutBall.Count(s=>s.role=="CB"||s.role=="LB"||s.role=="RB"),shape+" defenders");
            for(int i=0;i<11;i++){var p=t.Position(i,false,0);Assert.IsTrue(p.x>=-49&&p.x<=48&&Math.Abs(p.z)<=40);}
        }
        public static string[] Shapes=>Formations.All;

        [Test] public void CatalogueHasThirteenShapesAndKeepsHistoricOnes()
        {
            Assert.AreEqual(13,Formations.All.Length);Assert.AreEqual(13,Formations.All.Distinct().Count());
            foreach(var h in Formations.Historic)CollectionAssert.Contains(Formations.All,h);
            var t=new Tactic();t.SetFormation("3-4-2-1");Assert.AreEqual("AM",t.withoutBall[8].role); // inchangé
        }

        [Test] public void ShapeMatchingIsAPermutationKeepingTheGoalkeeper()
        {
            foreach(var a in Formations.All)foreach(var b in Formations.All){
                var map=Formations.MatchShapes(Formations.WithoutBall(a),Formations.WithoutBall(b));
                Assert.AreEqual(0,map[0]);CollectionAssert.AreEquivalent(Enumerable.Range(0,11),map,a+"->"+b);}
            var same=Formations.MatchShapes(Formations.WithoutBall("4-3-3"),Formations.WithoutBall("4-3-3"));CollectionAssert.AreEqual(Enumerable.Range(0,11),same);
        }

        [Test] public void DefensiveShapeOnlyChangesPositionsWithoutTheBall()
        {
            var t=new Tactic();var before=Enumerable.Range(0,11).Select(i=>t.Position(i,false,0)).ToArray();var attack=Enumerable.Range(0,11).Select(i=>t.Position(i,true,0)).ToArray();
            t.SetDefensiveFormation("5-4-1");
            Assert.AreEqual("5-4-1",t.defensiveFormation);Assert.AreEqual(11,t.defensiveSlots.Length);
            for(int i=0;i<11;i++){Assert.AreEqual(attack[i].x,t.Position(i,true,0).x,1e-4f);Assert.AreEqual(attack[i].z,t.Position(i,true,0).z,1e-4f);}
            Assert.IsTrue(Enumerable.Range(1,10).Any(i=>Math.Abs(t.Position(i,false,0).z-before[i].z)>1f||Math.Abs(t.Position(i,false,0).x-before[i].x)>1f));
            var copy=t.Copy();copy.defensiveSlots[3].x=1;Assert.AreNotEqual(1,t.defensiveSlots[3].x);
            t.SetDefensiveFormation("");Assert.IsNull(t.defensiveSlots);for(int i=0;i<11;i++)Assert.AreEqual(before[i].z,t.Position(i,false,0).z,1e-4f);
            t.SetDefensiveFormation("4-1-4-1");t.SetFormation("4-1-4-1");Assert.AreEqual("",t.defensiveFormation,"same shape cancels the second one");
        }

        [Test] public void NeutralPhaseSettingsKeepHistoricPositions()
        {
            var t=new Tactic();var u=new Tactic{pressHeight=.5f,offsideTrap=false};
            for(int i=0;i<11;i++){Assert.AreEqual(t.Position(i,false,5).x,u.Position(i,false,5).x,1e-5f);}
            var high=new Tactic{pressHeight=1f};var trap=new Tactic{offsideTrap=true};
            Assert.Greater(high.Position(9,false,0).x,t.Position(9,false,0).x);                        // attaquant : bloc plus haut
            Assert.AreEqual(t.Position(2,false,0).x,high.Position(2,false,0).x,1e-4f);                 // la ligne arrière suit la ligne, pas le pressing
            Assert.Greater(trap.Position(2,false,0).x,t.Position(2,false,0).x);                        // piège : la ligne monte
        }

        [Test] public void FormationRecordsAccumulateResultsAndIgnoreUnknownShapes()
        {
            var c=StaffTrainingLifecycleTests.Fixture(out var db);
            Assert.IsNull(c.RecordOfFormation("4-4-2"));
            c.RecordFormationMatch("4-4-2",2,1,1.4f);c.RecordFormationMatch("4-4-2",0,0,.5f);c.RecordFormationMatch("4-4-2",0,3,.2f);var r=c.RecordOfFormation("4-4-2");
            Assert.AreEqual((3,1,1,1,2,4),(r.matches,r.wins,r.draws,r.losses,r.goalsFor,r.goalsAgainst));Assert.AreEqual(2.1f,r.xg,1e-4f);Assert.AreEqual(4,r.Points);
            c.RecordFormationMatch("9-9-9",1,0,0);Assert.IsNull(c.RecordOfFormation("9-9-9"));
        }
        [Test] public void FormationRecordsSurviveSaveAndOldSavesStartEmpty()
        {
            var c=new Career();c.RecordFormationMatch("3-5-2",1,0,.8f);
            var back=JsonUtility.FromJson<Career>(JsonUtility.ToJson(c));Assert.AreEqual(1,back.formationRecords.Count);Assert.AreEqual("3-5-2",back.formationRecords[0].formation);Assert.AreEqual(.8f,back.formationRecords[0].xg,1e-4f);
            var legacy=JsonUtility.FromJson<Career>("{\"club\":\"c0\"}");Assert.IsNotNull(legacy.formationRecords);Assert.AreEqual(0,legacy.formationRecords.Count);Assert.AreEqual("",legacy.tactic.defensiveFormation);Assert.AreEqual("mixed",legacy.tactic.keeperDistribution);Assert.AreEqual(.5f,legacy.tactic.pressHeight);
        }

        [Test] public void NewFormationsAreAcceptedAndKeepTheEleven()
        {
            var c=StaffTrainingLifecycleTests.Fixture(out var db);var before=c.lineup.ToArray();
            foreach(var shape in Formations.All){c.ChangeTacticalFormation(db,shape);Assert.AreEqual(shape,c.tactic.formation);CollectionAssert.AreEquivalent(before,c.lineup);}
        }

        [Test] public void PresetsStayInRangeAndNeverTouchTheShape()
        {
            Assert.AreEqual(6,TacticPreset.All.Length);Assert.AreEqual(6,TacticPreset.All.Select(p=>p.code).Distinct().Count());
            foreach(var p in TacticPreset.All){
                var t=new Tactic();t.SetFormation("4-2-3-1");t.withoutBall[3].playerRole="x";p.ApplyTo(t);
                Assert.AreEqual("4-2-3-1",t.formation);Assert.AreEqual("x",t.withoutBall[3].playerRole);Assert.IsTrue(p.Matches(t));
                foreach(var v in new[]{t.width,t.line,t.tempo,t.pressing,t.directness,t.defensiveWidth,t.mentality,t.pressHeight})Assert.IsTrue(v>=0&&v<=1,p.code);
                CollectionAssert.Contains(new[]{"mixed","short","long"},t.keeperDistribution);}
            var high=new Tactic();TacticPreset.Find("highPress").ApplyTo(high);var low=new Tactic();TacticPreset.Find("lowBlock").ApplyTo(low);
            Assert.Greater(high.pressing,low.pressing);Assert.Greater(high.line,low.line);Assert.IsTrue(high.offsideTrap);Assert.IsTrue(TacticPreset.Find("counter").counterAttack);
            var c=StaffTrainingLifecycleTests.Fixture(out var db);c.ApplyTacticPreset("possession");Assert.AreEqual("possession",c.ActivePreset().code);c.tactic.tempo=.9f;Assert.IsNull(c.ActivePreset());
            Assert.Throws<ArgumentException>(()=>c.ApplyTacticPreset("nope"));
        }

        [Test] public void PlansKeepPhaseSettingsAndDefensiveShape()
        {
            var c=StaffTrainingLifecycleTests.Fixture(out var db);c.tactic.pressHeight=.9f;c.tactic.offsideTrap=true;c.tactic.keeperDistribution="short";c.tactic.SetDefensiveFormation("5-4-1");
            c.SaveTacticPlan(0,"A");c.tactic.pressHeight=.2f;c.tactic.offsideTrap=false;c.tactic.keeperDistribution="long";c.tactic.SetDefensiveFormation("");
            c.ApplyTacticPlan(db,0);Assert.AreEqual(.9f,c.tactic.pressHeight);Assert.IsTrue(c.tactic.offsideTrap);Assert.AreEqual("short",c.tactic.keeperDistribution);Assert.AreEqual("5-4-1",c.tactic.defensiveFormation);Assert.IsNotNull(c.tactic.defensiveSlots);
        }

        [Test] public void KeeperDistributionKeepsHistoricPreferenceWhenMixed()
        {
            var t=new Tactic();Assert.AreEqual(10+t.directness*22,MatchSimulation.KeeperPreferredDistance(t),1e-5f);
            t.keeperDistribution="short";Assert.Less(MatchSimulation.KeeperPreferredDistance(t),MatchSimulation.ShortDistributionMax);
            t.keeperDistribution="long";Assert.Greater(MatchSimulation.KeeperPreferredDistance(t),MatchSimulation.LongDistributionMin);
        }

        static PlayerData[] Eleven(Tactic t,int rating,Func<int,int> ratingOf=null)=>Enumerable.Range(0,11).Select(i=>new PlayerData{id="x"+i,name="X"+i,rating=ratingOf?.Invoke(i)??rating,position=t.withoutBall[i].role}).ToArray();

        [Test] public void SlowWingersInACounterStyleAreFlaggedAndAssistantQualityScalesTheReport()
        {
            var t=new Tactic();TacticPreset.Find("counter").ApplyTo(t);
            var xi=Eleven(t,70,i=>t.withoutBall[i].role=="LW"||t.withoutBall[i].role=="RW"?45:70);
            var good=TacticalAnalysis.Analyse(xi,t,20);var poor=TacticalAnalysis.Analyse(xi,t,2);
            Assert.IsTrue(good.Any(f=>!f.strength&&f.title.Contains("Ailiers")&&f.suggestion.Length>0));
            Assert.GreaterOrEqual(good.Count,poor.Count);Assert.GreaterOrEqual(poor.Count,TacticalAnalysis.MinimumFindings==0?0:1);
            CollectionAssert.AreEqual(good.Select(f=>f.title),TacticalAnalysis.Analyse(xi,t,20).Select(f=>f.title)); // déterministe
        }
        [Test] public void NoPlaymakerAndLowStaminaAreReported()
        {
            var t=new Tactic();TacticPreset.Find("possession").ApplyTo(t);t.pressing=.8f;
            var xi=Eleven(t,50);var found=TacticalAnalysis.Analyse(xi,t,20);
            Assert.IsTrue(found.Any(f=>f.title.Contains("créateur")));Assert.IsTrue(found.Any(f=>f.title.Contains("physiquement")));
            var strong=TacticalAnalysis.Analyse(Eleven(t,85),t,20);Assert.IsTrue(strong.Any(f=>f.strength));Assert.IsFalse(strong.Any(f=>!f.strength&&f.title.Contains("créateur")));
        }
        [Test] public void ZoneDuelsCompareFlanksCentreAndLines()
        {
            var a=new Tactic();var b=new Tactic();b.SetFormation("5-3-2");
            var duels=TacticalAnalysis.Duels(Eleven(a,80),a,Eleven(b,60),b);
            Assert.AreEqual(5,duels.Count);Assert.IsTrue(duels.All(d=>d.Verdict=="Avantage"),string.Join(",",duels.Select(d=>d.zone+d.Gap)));
            var reversed=TacticalAnalysis.Duels(Eleven(b,60),b,Eleven(a,80),a);Assert.IsTrue(reversed.All(d=>d.Verdict=="Danger"));
            Assert.AreEqual(0,TacticalAnalysis.Duels(null,a,null,b).Count);
        }
    }
}
