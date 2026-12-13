using System.Linq;
using NUnit.Framework;
using Touchline.Core;

namespace Touchline.Tests
{
    // Treves internationales : convocations par nationalite, indisponibilite, retour fatigue, compatibilite des sauvegardes.
    public class InternationalDutyTests
    {
        Database db;Career c;
        [SetUp] public void Setup()
        {
            db=ManagementTestKit.NewDatabase();c=ManagementTestKit.NewCareer(db);c.EnsureWorld(db);
            foreach(var p in db.players)p.nationality=p.team=="c0"||p.team=="c1"?"fra":"esp";   // 48 joueurs par nation
        }
        int Start()=>c.InternationalWindowStarts().First();

        [Test] public void FourWindowsPerSeasonOfFixedLength()
        {
            var starts=c.InternationalWindowStarts().ToArray();Assert.AreEqual(4,starts.Length);
            foreach(var s in starts){Assert.AreEqual(s,c.ActiveInternationalWindow(s));Assert.AreEqual(s,c.ActiveInternationalWindow(s+Career.InternationalWindowDays-1));
                Assert.AreEqual(-1,c.ActiveInternationalWindow(s+Career.InternationalWindowDays));Assert.AreEqual(-1,c.ActiveInternationalWindow(s-1));}
        }
        [Test] public void BestPlayersOfEachNationAreCalledUpAndUnavailable()
        {
            c.life.day=Start();c.InternationalDayForTests(db);
            var called=db.players.Where(p=>c.OnInternationalDuty(p.id)).ToList();
            Assert.AreEqual(2*Career.NationalSquadSize,called.Count);Assert.AreEqual(Career.NationalSquadSize,called.Count(p=>p.nationality=="fra"));
            Assert.IsTrue(c.life.players.Where(p=>c.OnInternationalDuty(p.id)).All(p=>!c.Available(p.id)));
            Assert.IsTrue(called.Where(p=>p.team!="c0").All(p=>p.unavailableDays>0));
            Assert.IsTrue(c.life.messages.Any(m=>m.subject.StartsWith("Trêve internationale")));
        }
        [Test] public void LowRatedAndInjuredPlayersAreNotCalled()
        {
            foreach(var p in db.players.Where(p=>p.team=="c2"))p.rating=Career.MinCallUpRating-1;
            var hurt=db.players.First(p=>p.team=="c1");hurt.unavailableDays=10;
            c.life.day=Start();c.InternationalDayForTests(db);
            Assert.IsFalse(c.OnInternationalDuty(hurt.id));Assert.IsTrue(db.players.Where(p=>p.team=="c2").All(p=>!c.OnInternationalDuty(p.id)));
        }
        [Test] public void PlayersReturnWithCapsAndFatigueAndStateClears()
        {
            c.life.day=Start();c.InternationalDayForTests(db);
            var mine=c.life.players.First(p=>c.OnInternationalDuty(p.id));float fitness=mine.fitness;int caps=db.Find(mine.id).caps;
            c.life.day=Start()+Career.InternationalWindowDays;c.InternationalDayForTests(db);
            Assert.AreEqual(-1,c.world.aiDepth.duty.window);Assert.IsFalse(c.OnInternationalDuty(mine.id));
            Assert.AreEqual(caps+1,db.Find(mine.id).caps);Assert.Less(mine.fitness,fitness);Assert.LessOrEqual(mine.dutyUntil,c.life.day);
            Assert.IsTrue(db.players.Where(p=>p.team!="c0"&&c.world.aiDepth.injuries.All(i=>i.player!=p.id)).All(p=>p.unavailableDays==0));
        }
        [Test] public void DutyIsRestoredAfterSaveRoundTripAndOldSavesHaveNoDuty()
        {
            Assert.AreEqual(-1,new AiDepthState().duty.window);
            c.life.day=Start();c.InternationalDayForTests(db);
            var copy=UnityEngine.JsonUtility.FromJson<AiDepthState>(UnityEngine.JsonUtility.ToJson(c.world.aiDepth));
            Assert.AreEqual(c.world.aiDepth.duty.called,copy.duty.called);Assert.AreEqual(Start(),copy.duty.window);
        }
        [Test] public void SameDayTwiceIsIdempotent()
        {
            c.life.day=Start();c.InternationalDayForTests(db);var first=c.world.aiDepth.duty.called;c.InternationalDayForTests(db);
            Assert.AreEqual(first,c.world.aiDepth.duty.called);
        }
        [Test] public void LeagueFixturesAvoidBreaksFromTheSecondSeason()
        {
            c.world.year=Career.FirstBreakSeason;c.world.divisions.Clear();c.world.divisions.Add(new Division{id="fra.1",clubs=new System.Collections.Generic.List<string>{"c0","c1","c2","c3"}});
            c.GenerateSeasonForTests(db);
            Assert.Greater(c.world.fixtures.Count(f=>f.league=="fra.1"),0);
            foreach(var f in c.world.fixtures.Where(f=>f.league!="friendly"))Assert.AreEqual(-1,c.ActiveInternationalWindow(f.day),f.league+" jour "+f.day);
        }
    }
}
