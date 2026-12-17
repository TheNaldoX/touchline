using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Touchline.Core;

namespace Touchline.Tests
{
    // Réseau, négociations, rumeurs, analyse de données et personnalité des agents.
    public class RecruitmentIntelligenceTests
    {
        Database db; Career c;
        [SetUp] public void Setup()
        {
            db = new Database{leagues = new[]{new LeagueData{id = "fra.1", name = "L1", country = "France"}, new LeagueData{id = "esp.1", name = "L2", country = "Espagne"}},
                clubs = Enumerable.Range(0, 8).Select(i => new ClubData{id = "c" + i, name = "Club " + i, league = i < 4 ? "fra.1" : "esp.1", playable = i < 4, annualRevenue = 20000000 + i * 1000000}).ToArray(),
                players = Enumerable.Range(0, 8 * 24).Select(i => new PlayerData{id = "p" + i, name = "Alex Nom" + i, team = "c" + (i / 24), age = 24, nationality = i / 24 < 4 ? "France" : "Espagne",
                    position = i % 24 == 0 || i % 24 == 12 ? "GB" : i % 24 < 8 ? "DEF" : i % 24 < 16 ? "MIL" : "ATT",
                    positions = new[]{i % 24 == 0 || i % 24 == 12 ? "GK" : i % 24 < 8 ? "CB" : i % 24 < 16 ? "CM" : "ST"}, rating = 65, potential = 70, value = 1000000 + i * 10000, wage = 500, fitness = 100, morale = 75,
                    attributes = new[]{new AttributeValue{key = "standingTackle", value = 80}, new AttributeValue{key = "shortPassing", value = 65}, new AttributeValue{key = "sprintSpeed", value = 45},
                        new AttributeValue{key = "headingAccuracy", value = 70}, new AttributeValue{key = "finishing", value = 50}, new AttributeValue{key = "dribbling", value = 60}}}).ToArray()};
            c = new Career{club = "c0"}; c.lineup = Career.Select(db, c.club, c.tactic); c.EnsureWorld(db);
        }
        void Days(int count){for (int i = 0; i < count; i++){var f = c.NextFixture(); if (f != null && f.day <= c.life.day){c.PrepareLineup(db); var sim = MatchSimulation.Create(db, c, f.home == c.club ? f.away : f.home); c.match = sim.State; c.world.activeFixture = f.id; c.ApplyMatchContext(sim); sim.State.finished = true; sim.State.clock = 720; c.RecordMatch(db); c.match = null;} c.AdvanceDay(db);}}

        [Test] public void AgentPersonalityIsStableAndSpansTypes()
        {
            Assert.AreSame(c.AgentFor("p30"), c.AgentFor("p30"));
            var kinds = Enumerable.Range(0, 200).Select(i => c.AgentFor("p" + i).key).Distinct().Count();
            Assert.AreEqual(4, kinds, "les quatre personnalités existent");
            Assert.That(c.AgentFor("p1").counterFactor, Is.InRange(.9f, 1.1f));
        }

        [Test] public void CoverageAndFocusesStartEmptyButListHome()
        {
            var rows = c.NetworkCoverage(db); Assert.IsTrue(rows.Count >= 1); Assert.IsTrue(rows[0].home); Assert.AreEqual("France", rows[0].country);
            Assert.AreEqual(0, c.ActiveFocuses(db).Count);
        }

        [Test] public void CoverageCountsCompletedReportsByTerritory()
        {
            c.ToggleShortlist("p150"); c.Scout(db, "p150"); Days(25);
            var spain = c.NetworkCoverage(db).FirstOrDefault(r => r.country == "Espagne");
            Assert.IsNotNull(spain); Assert.GreaterOrEqual(spain.reports, 1);
        }

        [Test] public void RumoursAndNegotiationsOnlyConcernFollowedTargets()
        {
            Assert.AreEqual(0, c.Rumours(db).Count); Assert.AreEqual(0, c.Negotiations(db).Count);
            db.Find("p31").team = "free"; c.ToggleShortlist("p31");
            var rumours = c.Rumours(db); Assert.AreEqual(1, rumours.Count); StringAssert.Contains("libre", rumours[0].text);
            c.rivalBids.Add(new RivalBid{player = "p40", club = "c5", seller = "c1", status = "open", decision = c.life.day + 5, fee = 2000000, wage = 900}); c.ToggleShortlist("p40");
            var negotiations = c.Negotiations(db); Assert.AreEqual(1, negotiations.Count); Assert.AreEqual("Offre rivale", negotiations[0].kind);
        }

        [Test] public void DataSearchUsesObservedPlayersOnly()
        {
            Assert.AreEqual(0, c.UndervaluedTargets(db).Count); Assert.AreEqual(0, c.SearchByAttribute(db, "standingTackle", 1).Count);
            c.Scout(db, "p30"); Days(25);
            var found = c.SearchByAttribute(db, "standingTackle", 1, "Tous"); Assert.IsTrue(found.Any(p => p.id == "p30") || c.Knowledge("p30") < 40);
            Assert.IsTrue(c.SearchByAttribute(db, "standingTackle", 20).Count == 0);
            foreach (var t in c.UndervaluedTargets(db)) Assert.AreNotEqual("c0", t.player.team);
        }

        [Test] public void SaveRestoreKeepsRecruitmentViews()
        {
            c.ToggleShortlist("p31"); db.Find("p31").team = "free";
            var before = c.Rumours(db).Select(r => r.text).ToArray();
            var ms = new MemoryStream(); SaveFile.Write(ms, "{}", c.CaptureSaveSnapshot()); var copy = SaveFile.Read(new MemoryStream(ms.ToArray()), out _); Assert.AreEqual(before, copy.Rumours(db).Select(r => r.text).ToArray());
            Assert.AreEqual(c.AgentFor("p31").key, copy.AgentFor("p31").key);
        }
    }
}
