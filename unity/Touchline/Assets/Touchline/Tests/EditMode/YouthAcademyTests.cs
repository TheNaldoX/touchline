using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Touchline.Core;

namespace Touchline.Tests
{
    // Centre de formation, 2e couche : réputation, affiliations, plans, tuteurs, moments, historique, suggestions, sauvegarde.
    public class YouthAcademyTests
    {
        Database db;Career c;
        void AddAcademy(int n)
        {
            var list=db.players.ToList();
            for(int i=0;i<n;i++)list.Add(new PlayerData{id="y"+i,name="Jeune "+i,team="academy-c0",age=16+(i%3),rating=45+i,potential=75+i,fitness=100,morale=75,wage=300,value=100000,position="MIL",positions=new[]{"CM"},attributes=ManagementTestKit.AttributeKeys.Select(k=>new AttributeValue{key=k,value=50}).ToArray()});
            db.players=list.ToArray();
        }
        [SetUp] public void Setup(){db=ManagementTestKit.NewDatabase();AddAcademy(14);c=ManagementTestKit.NewCareer(db);c.EnsureWorld(db);}

        [Test] public void ReputationIsBoundedAndGrowsWithClubTrainedProfessionals()
        {
            float before=c.AcademyReputationTarget(db);Assert.That(before,Is.InRange(0f,Career.AcademyRepMax));
            var pro=db.players.First(p=>p.team=="c0"&&!p.Goalkeeper);pro.id="gen-c0-2020-1";pro.rating=70;pro.potential=80;
            Assert.IsTrue(c.IsClubTrained(pro));Assert.AreEqual(1,c.HomegrownInSquad(db));
            Assert.AreEqual(before+Career.AcademyRepPerGraduate,c.AcademyReputationTarget(db),.01f);
            Assert.AreEqual("Discret",Career.ReputationLabel(10));Assert.AreEqual("Référence mondiale",Career.ReputationLabel(90));
        }
        [Test] public void AffiliatesCostMoneyAreCappedAndRaiseTheIntake()
        {
            c.life.cash=1000000;int bonus=c.AcademyIntakeCountBonus();long cash=c.life.cash;
            c.AddAffiliate(db,"c1");Assert.AreEqual(cash-Career.AffiliateAnnualFee,c.life.cash);Assert.AreEqual(bonus+Career.AffiliateIntakeBonus,c.AcademyIntakeCountBonus());
            StringAssert.Contains("déjà",c.AffiliateIssue(db,"c1"));c.AddAffiliate(db,"c2");c.AddAffiliate(db,"c3");
            Assert.IsNotNull(c.AffiliateIssue(db,"c0"));Assert.Throws<InvalidOperationException>(()=>c.AddAffiliate(db,"c1"));
            c.RemoveAffiliate("c3");Assert.AreEqual(2,c.AffiliateCount());
        }
        [Test] public void DevelopmentPlanKeepsAPositionAndAnAttributeAndRejectsUnknownOnes()
        {
            var y=c.AcademyPaths(db).First();c.SetYouthDevelopmentPlan(db,y.player,"ST","finishing");
            Assert.AreEqual("ST",y.targetPosition);Assert.AreEqual("finishing",y.targetAttribute);
            Assert.Throws<ArgumentException>(()=>c.SetYouthDevelopmentPlan(db,y.player,"ST","inconnu"));
            c.SetYouthDevelopmentPlan(db,y.player,"","");Assert.IsNull(y.targetAttribute);
        }
        [Test] public void TutorBonusRewardsExperienceAndVanishesWhenTheTutorIsUnavailable()
        {
            var y=c.AcademyPaths(db).First();var tutor=db.players.First(p=>p.team=="c0"&&p.age>=30&&!p.Goalkeeper);y.mentor=tutor.id;
            float b=c.TutorBonus(db,y.player);Assert.That(b,Is.InRange(Career.TutorBonusBase,Career.TutorBonusMax));
            tutor.rating=90;Assert.GreaterOrEqual(c.TutorBonus(db,y.player),b);
            tutor.unavailableDays=10;Assert.AreEqual(0,c.TutorBonus(db,y.player));y.mentor=null;Assert.AreEqual(0,c.TutorBonus(db,y.player));
        }
        [Test] public void FirstMatchContractAndJewelMomentsAreRecordedOnceAndUnlockTheAchievement()
        {
            var p=db.players.First(x=>x.team=="c0"&&!x.Goalkeeper);p.id="gen-c0-2024-3";p.age=19;p.rating=80;p.potential=88;
            var y=new YouthPath{player=p.id,group="senior",seniorMinutes=90};c.world.youth.Add(y);
            ManagementTestKit.Days(c,db,1);ManagementTestKit.Days(c,db,1);
            var kinds=c.Academy().moments.Where(m=>m.player==p.id).Select(m=>m.kind).ToList();
            CollectionAssert.Contains(kinds,YouthMoments.Debut);CollectionAssert.Contains(kinds,YouthMoments.Jewel);Assert.AreEqual(kinds.Count,kinds.Distinct().Count());
            Assert.IsTrue(c.AchievementOf(Achievements.AcademyJewel).Unlocked);
        }
        [Test] public void ProgressHistoryIsSnapshottedMonthlyAndCapped()
        {
            ManagementTestKit.Days(c,db,1);
            for(int i=0;i<Career.ProgressHistoryKept+6;i++)ManagementTestKit.Days(c,db,Career.ProgressSnapshotDays);
            var first=c.AcademyPaths(db).First().player;var h=c.YouthProgressOf(first);
            Assert.GreaterOrEqual(h.Count,2);Assert.LessOrEqual(h.Count,Career.ProgressHistoryKept);Assert.IsTrue(h.Zip(h.Skip(1),(a,b)=>a.day<b.day).All(x=>x));
        }
        [Test] public void StrongU19PlayersAreSuggestedForTheReserveAndSuggestionsApply()
        {
            foreach(var o in db.players.Where(p=>p.team=="academy-c0").Skip(8)){o.age=20;o.rating=45;}
            var young=db.players.First(p=>p.team=="academy-c0");young.age=18;young.rating=80;young.development=0;
            var s=c.DepthSuggestions(db).FirstOrDefault(x=>x.player==young.id);Assert.IsNotNull(s);Assert.AreEqual(DepthTeams.Reserve,s.to);
            c.ApplyDepthSuggestion(db,s);Assert.AreEqual(DepthTeams.Reserve,c.DepthTeamOf(db,young.id));
        }
        [Test] public void IntakeForecastIsCoherentAndTheYouthCoachIsASpecialistRole()
        {
            var f=c.IntakeForecastNow(db);Assert.Greater(f.count,0);Assert.Less(f.potentialLow,f.potentialHigh);Assert.Greater(f.day,c.life.day-1);
            CollectionAssert.Contains(StaffRoles.Specialists,StaffRoles.YouthCoach);Assert.AreEqual("Entraîneur des jeunes",StaffRoles.Label(StaffRoles.YouthCoach));
            Assert.AreEqual(1f,c.YouthCoachFactor(),.001f);
        }
        [Test] public void AcademyStateSurvivesSaveAndOldSavesGetAnEmptyOne()
        {
            var a=c.Academy();a.classes.Clear();a.started=true;a.reputation=61;a.affiliates.Add("c1");a.classes.Add(new YouthClassPreview{year=2026,count=5,golden=true,note="n",players=new List<string>{"y1"}});
            a.moments.Add(new YouthMoment{player="y1",kind=YouthMoments.Debut,day=3,text="t"});a.loanReports.Add(new DevLoanReport{player="y1",club="c2",day=28,minutes=300,rating=6.5f,verdict="v"});a.history.Add(new YouthProgressPoint{player="y1",day=28,level=50,potential=70});
            var json=JsonUtility.ToJson(c.world);var back=JsonUtility.FromJson<CareerWorld>(json);var b=back.clubDepth.academy;
            Assert.AreEqual(61,b.reputation,.01f);Assert.AreEqual("c1",b.affiliates[0]);Assert.IsTrue(b.classes[0].golden);Assert.AreEqual("y1",b.classes[0].players[0]);
            Assert.AreEqual(1,b.moments.Count);Assert.AreEqual(300,b.loanReports[0].minutes);Assert.AreEqual(70,b.history[0].potential,.01f);
            var old=JsonUtility.FromJson<CareerWorld>("{\"year\":2026}");Assert.IsNotNull(old.clubDepth.academy);Assert.AreEqual(0,old.clubDepth.academy.classes.Count);
        }
    }
}
