using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Touchline.Core;

namespace Touchline.Tests
{
    public class ClubInvestmentTests
    {
        Database db;Career c;
        [SetUp] public void Setup(){db=ManagementTestKit.NewDatabase();c=ManagementTestKit.NewCareer(db);c.EnsureManagement();c.EnsureStaffMarket(db);}
        StaffMember HireAnalyst(int skill)
        {
            var m=c.staffMarket.First(s=>s.role==StaffRoles.Analyst&&s.club==null);m.analysis=skill;m.club=c.club;m.until=c.life.day+365;c.life.staff.members.Add(m);return m;
        }
        void SetNext(int days){c.life.nextFixture=c.life.day+days;var f=c.NextFixture();if(f!=null)f.day=c.life.day+days;}
        [Test] public void AnalystCandidatesExistAndReportDepthGrows()
        {
            Assert.AreEqual(Career.SpecialistCandidates,c.staffMarket.Count(s=>s.role==StaffRoles.Analyst));
            Assert.AreEqual(2,c.OpponentReportDepth());HireAnalyst(12);Assert.AreEqual(3,c.OpponentReportDepth());
            c.life.staff.members.Clear();HireAnalyst(18);Assert.AreEqual(4,c.OpponentReportDepth());
        }
        [Test] public void AnalystBoostsMatchPrepFamiliarityOnlyBeforeAMatch()
        {
            c.SetTrainingSchedule(true);int wd=Career.WeekdayOf(c.life.day);c.SetTrainingSlot(wd,TrainingSessions.MatchPrep,1);
            SetNext(2);Assert.AreEqual(1f,c.OpponentPrepFactor());
            HireAnalyst(20);Assert.AreEqual(1+Career.OpponentPrepMaxBonus,c.OpponentPrepFactor(),.001f);
            SetNext(Career.OpponentPrepWindowDays+3);Assert.AreEqual(1f,c.OpponentPrepFactor());
        }
        [Test] public void TrainingCentreLevelRaisesGrowthAndStadiumAddsSeats()
        {
            c.life.facilities.First(f=>f.kind=="training").level=1;Assert.AreEqual(1f,c.TrainingFacilityGrowth());
            c.life.facilities.First(f=>f.kind=="training").level=5;Assert.AreEqual(1+4*Career.TrainingGrowthPerLevel,c.TrainingFacilityGrowth(),.001f);
            if(c.world!=null){int before=c.StadiumSeats();c.life.facilities.First(f=>f.kind=="stadium").level=System.Math.Min(5,c.Level("stadium")+1);Assert.GreaterOrEqual(c.StadiumSeats(),before);}
        }
        [Test] public void AnalystSurvivesSaveRestore()
        {
            HireAnalyst(15);var restored=JsonUtility.FromJson<Career>(JsonUtility.ToJson(c));
            Assert.AreEqual(15,restored.StaffSkill(StaffRoles.Analyst));Assert.AreEqual(3,restored.OpponentReportDepth());
        }
    }
}
