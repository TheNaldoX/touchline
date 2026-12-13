using System.Linq;
using NUnit.Framework;
using Touchline.Core;

namespace Touchline.Tests
{
    // Suspensions des clubs IA et rechutes de blessure typees.
    public class DisciplineAndRelapseTests
    {
        Database db;Career c;
        [SetUp] public void Setup(){db=ManagementTestKit.NewDatabase();c=ManagementTestKit.NewCareer(db);c.EnsureWorld(db);if(!c.world.divisions.Any(d=>d.id=="fra.1"))c.world.divisions.Add(new Division{id="fra.1"});}
        PlayerMatchLine Line(string id,int y,int r)=>new PlayerMatchLine{id=id,minutes=90,yellows=y,reds=r,rating=6f};

        [Test] public void AiRedCardAndFifthYellowSuspendThePlayer()
        {
            var red=db.players.First(p=>p.team=="c1");c.AiAddLinesForTests(db,new[]{Line(red.id,0,1)},"c1",true);
            Assert.AreEqual(Career.AiBanDaysPerMatch,red.unavailableDays);Assert.IsTrue(c.world.aiDepth.injuries.Any(i=>i.player==red.id&&i.kind=="ban"));
            var y=db.players.Where(p=>p.team=="c1").Skip(3).First();
            for(int i=0;i<4;i++)c.AiAddLinesForTests(db,new[]{Line(y.id,1,0)},"c1",true);Assert.AreEqual(0,y.unavailableDays);
            c.AiAddLinesForTests(db,new[]{Line(y.id,1,0)},"c1",true);Assert.AreEqual(Career.AiBanDaysPerMatch,y.unavailableDays);
        }
        [Test] public void AiCupCardsDoNotSuspend(){var p=db.players.First(x=>x.team=="c2");c.AiAddLinesForTests(db,new[]{Line(p.id,0,1)},"c2",false);Assert.AreEqual(0,p.unavailableDays);}
        [Test] public void RelapseRiskDecaysWithinTheTypeWindow()
        {
            Assert.AreEqual(1f+Career.RelapseExtraMuscle,Career.RelapseMultiplier("muscle",0),1e-4);
            Assert.Greater(Career.RelapseMultiplier("muscle",3),Career.RelapseMultiplier("muscle",20));
            Assert.AreEqual(1f,Career.RelapseMultiplier("muscle",Career.RelapseWindowMuscle));Assert.AreEqual(1f,Career.RelapseMultiplier("unknown",1));
            Assert.Greater(Career.RelapseWindow("ligament"),Career.RelapseWindow("bruise"));
        }
        [Test] public void InjuryAfterRecoveryIsARecurrenceOfTheSameType()
        {
            var id=c.life.players[0].id;var first=c.OpenInjury(db,id,"muscle");Assert.AreEqual("muscle",first.type);Assert.IsFalse(first.recurrence);Assert.AreEqual(1f,c.RelapseFactor(id));
            first.closed=c.life.day;Assert.Greater(c.RelapseFactor(id),1f);
            var again=c.OpenInjury(db,id,"muscle");Assert.IsTrue(again.recurrence);StringAssert.StartsWith("Rechute",again.diagnosis);
            again.closed=c.life.day-Career.RelapseWindowMuscle-1;first.closed=again.closed;Assert.AreEqual(1f,c.RelapseFactor(id));
        }
        [Test] public void AiInjuriesAreTypedAndRelapseIsTracked()
        {
            var p=db.players.First(x=>x.team=="c3");var d=c.world.aiDepth;d.injuries.Add(new AiInjury{player=p.id,type="muscle",until=c.life.day+1});p.unavailableDays=1;
            c.life.day+=2;c.AiInjuryWeekForTests(db);Assert.IsTrue(d.recent.Any(r=>r.player==p.id&&r.type=="muscle"));
            c.life.day+=Career.RelapseWindowMuscle+1;c.AiInjuryWeekForTests(db);Assert.IsFalse(d.recent.Any(r=>r.player==p.id));
        }
    }
}
