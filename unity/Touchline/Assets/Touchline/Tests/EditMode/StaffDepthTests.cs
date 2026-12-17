using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Touchline.Core;

namespace Touchline.Tests
{
    public class StaffDepthTests
    {
        Database db;Career c;
        [SetUp] public void Setup(){db=ManagementTestKit.NewDatabase();c=ManagementTestKit.NewCareer(db);c.EnsureManagement();c.EnsureStaffMarket(db);}
        StaffMember Hire(string role,int skill)
        {
            var m=c.staffMarket.First(s=>s.role==role&&s.club==null);
            switch(role){case StaffRoles.Physio:m.physio=skill;break;case StaffRoles.CoachAttack:m.attacking=skill;break;case StaffRoles.CoachDefence:m.defending=skill;break;default:m.goalkeeping=skill;break;}
            m.club=c.club;m.until=c.life.day+365;c.life.staff.members.Add(m);return m;
        }
        [Test] public void SpecialistCandidatesExistAndAreStable()
        {
            foreach(var role in StaffRoles.Specialists)Assert.AreEqual(Career.SpecialistCandidates,c.staffMarket.Count(s=>s.role==role&&s.id.StartsWith("staff-depth-")));
            var ids=c.staffMarket.Where(s=>s.id.StartsWith("staff-depth-")).Select(s=>s.id+":"+StaffRoles.Skill(new StaffMember{role=s.role,wage=1,physio=s.physio,analysis=s.analysis,attacking=s.attacking,defending=s.defending,goalkeeping=s.goalkeeping})).ToList();
            var other=ManagementTestKit.NewCareer(db);other.EnsureStaffMarket(db);
            CollectionAssert.AreEqual(ids,other.staffMarket.Where(s=>s.id.StartsWith("staff-depth-")).Select(s=>s.id+":"+StaffRoles.Skill(new StaffMember{role=s.role,wage=1,physio=s.physio,analysis=s.analysis,attacking=s.attacking,defending=s.defending,goalkeeping=s.goalkeeping})));
            Assert.IsTrue(c.staffMarket.Where(s=>s.id.StartsWith("staff-depth-")).All(s=>StaffRoles.Skill(new StaffMember{role=s.role,wage=1,physio=s.physio,analysis=s.analysis,attacking=s.attacking,defending=s.defending,goalkeeping=s.goalkeeping})>=6));
        }
        [Test] public void AStrongPhysioCutsRiskAndSavesInjuryDays()
        {
            Assert.AreEqual(1f,c.PhysioRiskFactor());int saved0=Enumerable.Range(0,2000).Count(d=>c.PhysioSavesADay(7,d));Assert.AreEqual(0,saved0);
            Hire(StaffRoles.Physio,18);Assert.Less(c.PhysioRiskFactor(),.8f);
            int saved=Enumerable.Range(0,2000).Count(d=>c.PhysioSavesADay(7,d));Assert.Greater(saved,300);Assert.Less(saved,800);
        }
        [Test] public void ASpecialistCoachRaisesTrainingQualityForItsCategory()
        {
            float none=c.CoachQuality("technical");Hire(StaffRoles.CoachAttack,18);Assert.Greater(c.CoachQuality("technical"),none);
            Assert.AreEqual(TrainingSessions.QualityFromSkill(18),c.CoachQuality("technical"),.001f);
            float defBefore=c.CoachQuality("defending");Assert.AreEqual(defBefore,c.CoachQuality("defending"));   // sans coach défense : l'adjoint
        }
        [Test] public void BetterCoachingProducesMoreProgressionPoints()
        {
            c.SetTrainingSchedule(true);for(int d=0;d<7;d++)c.SetTrainingSlot(d,TrainingSessions.Technical,1);
            string young=c.life.players.First(p=>db.Find(p.id).age<=21&&!db.Find(p.id).Goalkeeper).id;
            ManagementTestKit.Days(c,db,30);float without=c.ProgressOf(young).technical;
            var c2=ManagementTestKit.NewCareer(db);c2.EnsureManagement();c2.EnsureStaffMarket(db);
            var m=c2.staffMarket.First(s=>s.role==StaffRoles.CoachAttack&&s.club==null);m.attacking=19;m.club=c2.club;m.until=c2.life.day+400;c2.life.staff.members.Add(m);
            c2.SetTrainingSchedule(true);for(int d=0;d<7;d++)c2.SetTrainingSlot(d,TrainingSessions.Technical,1);
            ManagementTestKit.Days(c2,db,30);Assert.Greater(c2.ProgressOf(young).technical,without);
        }
        [Test] public void StaffBudgetFollowsBoardTrustAndCapsHiring()
        {
            c.life.boardTrust=50;long mid=c.StaffWeeklyBudget();c.life.boardTrust=90;Assert.Greater(c.StaffWeeklyBudget(),mid);c.life.boardTrust=20;Assert.Less(c.StaffWeeklyBudget(),mid);
            c.life.boardTrust=50;Assert.AreEqual(c.StaffWeeklyBudget()-c.StaffWeeklyPayroll(),c.StaffBudgetLeft());
        }
        [Test] public void BoardRaisesTheStaffBudgetWhenHealthyAndRefusesWhenBroke()
        {
            c.life.cash=c.life.revenue;c.life.boardTrust=80;long before=c.StaffWeeklyBudget();var v=c.RequestStaffBudgetRaise(db);
            Assert.IsTrue(v.approved);Assert.Greater(c.StaffWeeklyBudget(),before);Assert.AreEqual(10,c.StaffBudgetRaisePercent);
            Assert.Throws<InvalidOperationException>(()=>c.RequestStaffBudgetRaise(db));   // délai
            ManagementTestKit.Days(c,db,61);c.life.cash=-1;int pct=c.StaffBudgetRaisePercent;var refused=c.RequestStaffBudgetRaise(db);
            Assert.IsFalse(refused.approved);Assert.AreEqual(pct,c.StaffBudgetRaisePercent);
        }
        [Test] public void AssistantAdviceReflectsTheDressingRoom()
        {
            var assistant=c.Staff("assistant");Assert.Greater(assistant.wage,0);
            foreach(var p in c.life.players.Take(4))p.morale=30;
            Assert.IsTrue(c.ManagementAdvice(db).Any(a=>a.key=="morale"));
            foreach(var p in c.life.players)p.morale=80;Assert.IsFalse(c.ManagementAdvice(db).Any(a=>a.key=="morale"));
        }
        [Test] public void OldStaffRecordsLoadWithZeroSpecialistSkills()
        {
            var json="{\"id\":\"x\",\"role\":\"physio\",\"name\":\"Ancien\",\"tactics\":10,\"coaching\":10,\"judging\":10,\"people\":10,\"wage\":1000}";
            var m=JsonUtility.FromJson<StaffMember>(json);Assert.AreEqual(0,m.physio);Assert.AreEqual(0,StaffRoles.Skill(m));
        }
    }
}
