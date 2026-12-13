using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Touchline.Core;

namespace Touchline.Tests
{
    // Limogeages IA, postes vacants, reputation du manager, histoire du club.
    public class ManagersAndHistoryTests
    {
        Database db;Career c;
        [SetUp] public void Setup(){db=ManagementTestKit.NewDatabase();c=ManagementTestKit.NewCareer(db);c.EnsureWorld(db);}

        [Test] public void SackChanceOnlyForClearUnderperformance()
        {
            Assert.AreEqual(0f,Career.SackChance(0f));Assert.AreEqual(0f,Career.SackChance(-.5f));
            Assert.AreEqual(Career.SackChanceBase,Career.SackChance(-.8f));Assert.AreEqual(Career.SackChanceExtreme,Career.SackChance(-1f));
        }
        [Test] public void VacancyBecomesAnAppointmentAfterThreeWeeksAndExpiresApproaches()
        {
            var d=c.world.aiDepth;c.life.day=300;d.lastManagerMonth=c.life.day/30-1;d.vacancies.Add(new AiVacancy{club="c1",since=300-Career.VacancyDays});
            c.approaches.Add(new JobApproach{club="c1",offered=290,until=320});
            c.AiManagersDayForTests(db);
            Assert.IsFalse(c.HasVacancy("c1"));Assert.IsTrue(d.appointments.Any(a=>a.club=="c1"));Assert.AreEqual("expired",c.approaches[0].status);
        }
        [Test] public void VacantClubOfMatchingReputationApproachesTheManager()
        {
            var d=c.world.aiDepth;c.life.day=300;d.lastManagerMonth=c.life.day/30-1;c.approaches.Clear();
            var target=db.clubs.First(x=>x.id=="c2");c.life.reputation=Career.AiClubReputation(target.annualRevenue);
            d.vacancies.Add(new AiVacancy{club="c2",since=295});c.AiManagersDayForTests(db);
            Assert.AreEqual(1,c.approaches.Count(o=>o.club=="c2"&&o.status=="open"));Assert.IsTrue(c.life.messages.Any(m=>m.subject.StartsWith("Poste vacant")));
            c.life.day=330;d.lastManagerMonth=-2;c.approaches.Clear();c.life.reputation=5;d.vacancies.Clear();d.vacancies.Add(new AiVacancy{club="c2",since=325});
            c.AiManagersDayForTests(db);Assert.AreEqual(0,c.approaches.Count);   // trop prestigieux pour sa reputation
        }
        [Test] public void SeasonReputationDelta()
        {
            Assert.AreEqual(Career.ReputationTitle+Career.ReputationTopTierBonus,Career.SeasonReputationDelta(1,20,1,false));
            Assert.AreEqual(Career.ReputationTitle,Career.SeasonReputationDelta(1,20,2,false));
            Assert.AreEqual(Career.ReputationRelegation,Career.SeasonReputationDelta(19,20,1,false));
            Assert.AreEqual(0f,Career.SeasonReputationDelta(10,20,1,false));Assert.AreEqual(Career.ReputationCup,Career.SeasonReputationDelta(10,20,2,true));
        }
        [Test] public void RecordsTrackBiggestResultsAttendanceAndScorers()
        {
            var me=db.players.First(p=>p.team==c.club);
            Fixture Fx(string h,string a,int hg,int ag)=>new Fixture{id="r"+hg+ag+h,league="fra.1",home=h,away=a,hg=hg,ag=ag,played=true};
            c.RecordClubMatch(db,Fx("c0","c1",2,0),new List<PlayerMatchLine>{new PlayerMatchLine{id=me.id,goals=2,minutes=90}});
            c.RecordClubMatch(db,Fx("c2","c0",1,4),new List<PlayerMatchLine>{new PlayerMatchLine{id=me.id,goals=1,minutes=90}});
            c.RecordClubMatch(db,Fx("c0","c3",0,3),null);c.RecordClubMatch(db,Fx("c0","c1",1,0),null);
            var b=c.RecordBook(c.club);Assert.AreEqual(3,b.biggestWin.gf-b.biggestWin.ga);Assert.AreEqual("c2",b.biggestWin.opponent);Assert.AreEqual(3,b.biggestDefeat.ga-b.biggestDefeat.gf);
            var top=c.AllTimeScorers(c.club,3);Assert.AreEqual(3,top[0].goals);Assert.AreEqual(2,top[0].apps);
            Assert.IsNull(new CareerWorld().clubHistory.books.FirstOrDefault());   // anciennes sauvegardes : instance vide
        }
        [Test] public void FriendliesAndOtherClubsAreNotRecorded()
        {
            c.RecordClubMatch(db,new Fixture{league="friendly",home="c0",away="c1",hg=9,ag=0,played=true},null);c.RecordClubMatch(db,new Fixture{league="fra.1",home="c1",away="c2",hg=9,ag=0,played=true},null);
            Assert.IsNull(c.RecordBook(c.club).biggestWin);
        }
        [Test] public void SeasonFinishIsRecordedWithRank()
        {
            c.world.divisions.Clear();c.world.divisions.Add(new Division{id="fra.1",clubs=new List<string>{"c0","c1","c2","c3"}});c.world.fixtures.Clear();
            c.world.fixtures.Add(new Fixture{id="a",league="fra.1",home="c0",away="c1",hg=3,ag=0,played=true,day=1});
            c.RecordClubSeasonForTests(db);var s=c.RecordBook(c.club).seasons.Single();Assert.AreEqual(1,s.rank);Assert.AreEqual(4,s.teams);Assert.AreEqual(3,s.points);
            c.RecordClubSeasonForTests(db);Assert.AreEqual(1,c.RecordBook(c.club).seasons.Count);   // idempotent
        }
    }
}
