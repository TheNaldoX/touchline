using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Touchline.Core;

namespace Touchline.Tests
{
    public class TrainingDepthTests
    {
        Database db;Career c;
        [SetUp] public void Setup(){db=ManagementTestKit.NewDatabase();c=ManagementTestKit.NewCareer(db);c.EnsureManagement();}

        [Test] public void IntensityScalesFatigueAndInjuryRisk()
        {
            var light=TrainingSessions.Get(TrainingSessions.Physical,0);var high=TrainingSessions.Get(TrainingSessions.Physical,2);
            Assert.Less(high.fitness,light.fitness);Assert.Greater(high.injury,light.injury);Assert.Greater(light.injury,1);
            Assert.Less(TrainingSessions.Get(TrainingSessions.Recovery,1).injury,1);Assert.Greater(TrainingSessions.Get(TrainingSessions.Recovery,1).fitness,0);
        }
        [Test] public void DefaultWeekHasSevenSlotsAndIsSerializable()
        {
            Assert.AreEqual(7,c.management.week.Count);
            var json=JsonUtility.ToJson(c.management);var back=JsonUtility.FromJson<ManagementState>(json);Assert.AreEqual(7,back.week.Count);
        }
        [Test] public void SessionsReachTheLegacyFocusHooksOnlyWhenTheScheduleIsOn()
        {
            c.SetTrainingFocus("recovery");float legacy=c.FocusRecoveryBonus();Assert.AreEqual(Career.RecoveryFocusFitness,legacy);
            c.SetTrainingSchedule(true);c.SetTrainingSlot(Career.WeekdayOf(c.life.day),TrainingSessions.Physical,2);
            Assert.Less(c.FocusRecoveryBonus(),0);Assert.Greater(c.FocusInjuryFactor(),1.3f);
            c.SetTrainingSchedule(false);Assert.AreEqual(legacy,c.FocusRecoveryBonus());
        }
        [Test] public void PhysicalWeekLowersConditionAndRaisesInjuryRiskVersusRecoveryWeek()
        {
            c.SetTrainingSchedule(true);
            for(int d=0;d<7;d++)c.SetTrainingSlot(d,TrainingSessions.Physical,2);float hard=c.WeekInjuryFactor(),hardFit=c.WeekFitnessBalance();
            for(int d=0;d<7;d++)c.SetTrainingSlot(d,TrainingSessions.Recovery,1);
            Assert.Less(c.WeekInjuryFactor(),hard);Assert.Greater(c.WeekFitnessBalance(),hardFit);
        }
        [Test] public void TacticalSessionsBuildFamiliarityFasterThanTechnicalOnes()
        {
            c.SetTrainingSchedule(true);for(int d=0;d<7;d++)c.SetTrainingSlot(d,TrainingSessions.Technical,1);
            c.TrackPreparation();float before=c.FormationFamiliarityValue(c.tactic.formation);c.PreparationDay();float technical=c.FormationFamiliarityValue(c.tactic.formation)-before;
            for(int d=0;d<7;d++)c.SetTrainingSlot(d,TrainingSessions.Tactical,2);before=c.FormationFamiliarityValue(c.tactic.formation);c.PreparationDay();
            Assert.Greater(c.FormationFamiliarityValue(c.tactic.formation)-before,technical);
        }
        [Test] public void YoungPlayersAccrueMoreThanVeteransAndGainsApplyAtSeasonEnd()
        {
            c.SetTrainingSchedule(true);for(int d=0;d<7;d++)c.SetTrainingSlot(d,TrainingSessions.Physical,1);
            ManagementTestKit.Days(c,db,60);
            string young=c.life.players.First(p=>db.Find(p.id).age<=21).id,old=c.life.players.First(p=>db.Find(p.id).age>30).id;
            Assert.Greater(c.ProgressOf(young).physical,c.ProgressOf(old).physical);
            Assert.Greater(c.ProgressOf(young).physical,0);
            float before=db.Find(young).Attribute("sprintSpeed");
            c.ApplyAnnualProgress(db);
            Assert.Greater(db.Find(young).Attribute("sprintSpeed"),before);
            Assert.AreEqual(0,c.ProgressOf(young).physical);
        }
        [Test] public void IndividualFocusFeedsItsCategory()
        {
            c.SetTrainingSchedule(true);for(int d=0;d<7;d++)c.SetTrainingSlot(d,TrainingSessions.Recovery,1);
            string id=c.life.players.First(p=>db.Find(p.id).age<=21).id;c.SetIndividualTraining(id,"defending");
            ManagementTestKit.Days(c,db,20);Assert.AreEqual(0,c.ProgressOf(c.life.players.First(p=>p.id!=id&&db.Find(p.id).age<=21).id).defending);
            Assert.Greater(c.ProgressOf(id).defending,0);
        }
        [Test] public void ProgressSnapshotsFeedTheTrendAndOldSavesLoad()
        {
            c.SetTrainingSchedule(true);ManagementTestKit.Days(c,db,65);
            string id=c.life.players.First().id;Assert.GreaterOrEqual(c.ProgressOf(id).points.Count,2);
            var data=db.Find(id);foreach(var a in data.attributes)if(a.key=="stamina")a.value+=3;
            Assert.Greater(c.ProgressDelta(db,id,"physical"),0);Assert.AreEqual("+",Career.TrendSymbol(1));Assert.AreEqual("=",Career.TrendSymbol(0));
            var old=new Career{club="c0"};Assert.IsNull(old.management);Assert.IsNotNull(old.EnsureManagement());
        }
    }
}
