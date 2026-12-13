using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Touchline.Core;

namespace Touchline.Tests
{
    // Coupes nationales : exemptions des meilleurs, reception du plus petit, matchs rejoues, annonce du tirage.
    public class CupDrawTests
    {
        Database db;Career c;
        [SetUp] public void Setup()
        {
            db=ManagementTestKit.NewDatabase();c=ManagementTestKit.NewCareer(db);c.EnsureWorld(db);c.world.divisions.Clear();
            c.world.divisions.Add(new Division{id="fra.1",clubs=new List<string>{"c0","c1"}});c.world.divisions.Add(new Division{id="fra.2",clubs=new List<string>{"c2","c3"}});
        }
        [Test] public void TopDivisionClubsGetByesWhenTheFieldIsNotAPowerOfTwo()
        {
            var top=new[]{"t1","t2","t3","t4"};var low=Enumerable.Range(0,8).Select(i=>"l"+i).ToArray();
            c.world.divisions[0].clubs=top.ToList();c.world.divisions[1].clubs=low.ToList();
            var order=c.CupDrawOrderForTests(low.Concat(top).ToList());   // 12 clubs : 4 matchs, 4 exemptions
            CollectionAssert.AreEquivalent(top,order.Skip(4).Take(4));Assert.AreEqual(12,order.Count);
            var even=c.CupDrawOrderForTests(low.ToList());CollectionAssert.AreEqual(low,even);   // 8 clubs : pas d'exemption
        }
        [Test] public void LowerDivisionHostsAndDrawIsAnnounced()
        {
            c.world.year=2026;c.GenerateSeasonForTests(db);
            var cup=c.world.cups.First(x=>x.id=="cup-fra");var ties=c.world.fixtures.Where(f=>f.league==cup.id&&f.round==0).ToList();
            Assert.AreEqual(2,ties.Count);foreach(var f in ties)Assert.GreaterOrEqual(c.ClubTier(f.home),c.ClubTier(f.away));
            Assert.IsTrue(c.life.messages.Any(m=>m.subject.StartsWith("Tirage au sort")));
        }
        [Test] public void ScottishCupDrawIsReplayedOthersGoToPenalties()
        {
            Assert.IsTrue(Career.CupReplayCountry("sco"));Assert.IsFalse(Career.CupReplayCountry("fra"));
            var f=new Fixture{id="s1",league="cup-sco",home="c2",away="c3",day=100,round=1,knockout=true,tie="cup-sco-1-0"};c.world.fixtures.Add(f);
            c.CommitFixture(f,1,1);var replay=c.world.fixtures.Single(x=>x.replay);
            Assert.IsNull(f.winner);Assert.AreEqual("c3",replay.home);Assert.AreEqual(104,replay.day);
            c.CommitFixture(replay,0,2);Assert.AreEqual("c2",replay.winner);
            var g=new Fixture{id="f1",league="cup-fra",home="c2",away="c3",day=100,round=1,knockout=true,tie="cup-fra-1-0"};c.world.fixtures.Add(g);
            c.CommitFixture(g,1,1);Assert.IsNotNull(g.winner);Assert.AreEqual(1,c.world.fixtures.Count(x=>x.replay));
        }
    }
}
