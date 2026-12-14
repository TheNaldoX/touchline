using System;
using System.Linq;
using NUnit.Framework;
using Touchline.Core;

namespace Touchline.Tests
{
    // Suivi de la sélection, pépites, journées de détection et radar d'attributs.
    public class ScoutingWatchTests
    {
        Database db; Career c;
        [SetUp] public void Setup()
        {
            db = new Database{leagues = new[]{new LeagueData{id = "fra.1", name = "L1", country = "France"}, new LeagueData{id = "esp.1", name = "L2", country = "Espagne"}},
                clubs = Enumerable.Range(0, 8).Select(i => new ClubData{id = "c" + i, name = "Club " + i, league = i < 4 ? "fra.1" : "esp.1", playable = i < 4, annualRevenue = 20000000 + i * 1000000}).ToArray(),
                players = Enumerable.Range(0, 8 * 24).Select(i => new PlayerData{id = "p" + i, name = "Alex Nom" + i, team = "c" + (i / 24), age = 24, nationality = i / 24 < 4 ? "France" : "Espagne",
                    position = i % 24 == 0 || i % 24 == 12 ? "GB" : i % 24 < 8 ? "DEF" : i % 24 < 16 ? "MIL" : "ATT",
                    positions = new[]{i % 24 == 0 || i % 24 == 12 ? "GK" : i % 24 < 8 ? "CB" : i % 24 < 16 ? "CM" : "ST"}, rating = 65, potential = 70, value = 1000000, wage = 500, fitness = 100, morale = 75,
                    attributes = new[]{new AttributeValue{key = "standingTackle", value = 80}, new AttributeValue{key = "shortPassing", value = 65}, new AttributeValue{key = "sprintSpeed", value = 45},
                        new AttributeValue{key = "headingAccuracy", value = 70}, new AttributeValue{key = "finishing", value = 50}, new AttributeValue{key = "dribbling", value = 60}}}).ToArray()};
            c = new Career{club = "c0"}; c.lineup = Career.Select(db, c.club, c.tactic); c.EnsureWorld(db);
        }
        void Finish(){var f = c.NextFixture(); if (f == null || f.day > c.life.day) return; c.PrepareLineup(db); var sim = MatchSimulation.Create(db, c, f.home == c.club ? f.away : f.home); c.match = sim.State; c.world.activeFixture = f.id; c.ApplyMatchContext(sim); sim.State.finished = true; sim.State.clock = 720; sim.State.score[0] = 1; sim.State.score[1] = 1; c.RecordMatch(db); c.match = null;}
        void Days(int count){for (int i = 0; i < count; i++){Finish(); c.AdvanceDay(db);}}
        bool Mailed(string subject, int from) => c.life.messages.Skip(from).Any(m => m.subject == subject);

        [Test] public void ShortlistWatchAlertsOnTransferReleaseAndValue()
        {
            c.ToggleShortlist("p30"); c.ToggleShortlist("p31"); c.ToggleShortlist("p32"); c.ScoutingWatchDay(db);
            int before = c.life.messages.Count;
            db.Find("p30").team = "c5"; db.Find("p31").team = "free"; db.Find("p32").value = 1400000;
            c.ScoutingWatchDay(db);
            Assert.IsTrue(Mailed("Transfert d’une cible", before)); Assert.IsTrue(Mailed("Cible libre de tout contrat", before)); Assert.IsTrue(Mailed("Valeur en hausse", before));
            int after = c.life.messages.Count; c.ScoutingWatchDay(db); Assert.AreEqual(after, c.life.messages.Count, "une alerte n'est envoyée qu'une fois");
            var rows = c.ShortlistTracking(db);
            Assert.AreEqual(3, rows.Count); Assert.AreEqual("p31", rows[0].player.id, "un joueur libre passe en tête du suivi");
            CollectionAssert.Contains(rows.First(r => r.player.id == "p30").badges, "Transféré");
            CollectionAssert.Contains(rows.First(r => r.player.id == "p32").badges, "Valeur ↑");
            Assert.AreEqual(.4f, rows.First(r => r.player.id == "p32").valueChange, 1e-4);
            c.ToggleShortlist("p32"); Assert.IsFalse(c.ShortlistTracking(db).Any(r => r.player.id == "p32"));
        }

        [Test] public void GemsNeedAnObservedYoungHighPotential()
        {
            var gem = db.Find("p30"); gem.age = 18; gem.potential = 96; var plain = db.Find("p31"); plain.age = 18; plain.potential = 66;
            Assert.AreEqual(0, c.Gems(db).Count, "rien n'est révélé sans rapport");
            c.Scout(db, "p30"); c.Scout(db, "p31"); Days(25);
            var gems = c.Gems(db); Assert.AreEqual(1, gems.Count); Assert.AreEqual("p30", gems[0].player.id);
            Assert.GreaterOrEqual(gems[0].potentialStars, Career.GemMinStars);
        }

        [Test] public void YouthTrialHoldsSignsAndCloses()
        {
            long cash = c.life.cash; var t = c.OrganiseYouthTrial(db, "France");
            Assert.Less(c.life.cash, cash); Assert.Throws<InvalidOperationException>(() => c.OrganiseYouthTrial(db, "France"));
            Days(8); Assert.AreEqual("held", t.status); Assert.GreaterOrEqual(t.trialists.Count, 5);
            foreach (var y in t.trialists)
            {
                Assert.That(y.age, Is.InRange(15, 17)); Assert.AreEqual("France", y.nationality);
                Assert.That(y.rating, Is.InRange((float)y.abilityLow - .5f, y.abilityHigh + .5f)); Assert.That(y.potential, Is.InRange((float)y.potentialLow - .5f, y.potentialHigh + .5f));
            }
            for (int i = 0; i < 3; i++) Assert.AreEqual("academy-c0", c.SignTrialist(db, t.trialists[i].id).team);
            Assert.Throws<InvalidOperationException>(() => c.SignTrialist(db, t.trialists[3].id));
            Assert.AreEqual(3, c.world.youth.Count(y => y.player.StartsWith("gen-" + t.id, StringComparison.Ordinal)));
            Days(22); Assert.AreEqual("closed", t.status); Assert.IsTrue(t.trialists.Skip(3).All(y => y.status == "released"));
            Assert.Throws<InvalidOperationException>(() => c.OrganiseYouthTrial(db, "France"), "délai entre deux journées");
        }

        [Test] public void RadarShowsOnlyAssessedAttributes()
        {
            var own = c.PlayerRadar(db, "p1"); Assert.AreEqual(8, own.Count);
            var defence = own.First(a => a.label == "Défense"); Assert.IsTrue(defence.known); Assert.AreEqual(16, defence.low, 1e-4); Assert.AreEqual(16, defence.high, 1e-4);
            Assert.IsFalse(own.First(a => a.label == "Mental").known, "aucun attribut mental dans la base de test");
            Assert.IsTrue(c.PlayerRadar(db, "p30").All(a => !a.known), "joueur extérieur non observé");
            Assert.AreEqual("Plongeon", c.PlayerRadar(db, "p0")[0].label);
        }
    }
}
