using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Journées de détection : le club invite des jeunes de 15 à 17 ans d'un territoire, le recruteur
    // les juge (fourchettes selon son jugement) et le manager en signe au plus trois au centre de formation.
    [Serializable] public class YouthTrialist
    {
        public string id, name, role, nationality, foot, status = "trial"; public int age, abilityLow, abilityHigh, potentialLow, potentialHigh; public float rating, potential;
    }
    [Serializable] public class YouthTrialDay
    {
        public string id, club, country, status = "planned"; public int organised, day, closes, signed; public long cost;
        public List<YouthTrialist> trialists = new List<YouthTrialist>();
    }
    public partial class Career
    {
        public List<YouthTrialDay> youthTrials = new List<YouthTrialDay>();

        const int TrialLeadDays = 7;            // délai d'organisation (jours)
        const int TrialDecisionDays = 21;       // jours pour signer après la journée
        const int TrialCooldownDays = 60;       // une journée tous les deux mois au plus
        const long TrialCostHome = 12000;       // € (terrain, encadrement, déplacements des familles)
        const float TrialAbroadCostFactor = 2f; // une journée à l'étranger coûte le double
        const int TrialistsBase = 5, TrialistsMax = 8;
        public const int TrialMaxSignings = 3;
        const int TrialMinAge = 15, TrialAgeSpan = 3;
        const float TrialRatingBelowSquad = 38, TrialRatingSpread = 15, TrialRatingMin = 22, TrialRatingMax = 60; // points de note (1–99)
        const float TrialPotentialMargin = 10, TrialPotentialSpread = 26, TrialPotentialMax = 90;
        const float TrialRangeBase = 2, TrialRangePerJudging = .45f; // largeur des fourchettes, points par point de jugement manquant (20 − jugement)
        const long TrialistWage = 150, TrialistValue = 50000;        // contrat de stagiaire, comme la promotion annuelle

        public string HomeCountry(Database db) => HomeTerritory(db);
        public YouthTrialDay ActiveYouthTrial => youthTrials?.LastOrDefault(t => t.club == club && t.status != "closed");
        public int YouthTrialCooldown => Math.Max(0, (youthTrials?.Where(t => t.club == club).Select(t => t.organised + TrialCooldownDays).DefaultIfEmpty(0).Max() ?? 0) - life.day);
        public long YouthTrialCost(Database db, string country) => (long)(TrialCostHome * (country != null && country != HomeTerritory(db) ? TrialAbroadCostFactor : 1));

        public YouthTrialDay OrganiseYouthTrial(Database db, string country)
        {
            OffPitch(); youthTrials ??= new List<YouthTrialDay>();
            if (string.IsNullOrEmpty(country) || country == "Tous") country = HomeTerritory(db) ?? "France";
            if (ActiveYouthTrial != null) throw new InvalidOperationException("Une journée de détection est déjà programmée ou en cours.");
            if (YouthTrialCooldown > 0) throw new InvalidOperationException("Prochaine journée possible dans " + YouthTrialCooldown + " jours.");
            long cost = YouthTrialCost(db, country); Charge(cost, "Journée de détection · " + country);
            var t = new YouthTrialDay { id = "trial-" + club + "-" + life.day, club = club, country = country, organised = life.day, day = life.day + TrialLeadDays, cost = cost };
            youthTrials.Add(t);
            Mail("Formation", "Journée de détection programmée", "Les jeunes de " + country + " seront accueillis le " + Epoch.AddDays(t.day).ToString("dd/MM") + ". Le recruteur vous transmettra ses impressions après la séance.", null, "academy");
            return t;
        }

        /// <summary>Quotidien : tient la journée prévue, puis clôt les essais à l'échéance.</summary>
        public void YouthTrialsDay(Database db)
        {
            if (youthTrials == null) return;
            foreach (var t in youthTrials.Where(t => t.club == club).ToArray())
            {
                if (t.status == "planned" && life.day >= t.day) HoldYouthTrial(db, t);
                else if (t.status == "held" && life.day >= t.closes)
                {
                    t.status = "closed"; foreach (var y in t.trialists.Where(y => y.status == "trial")) y.status = "released";
                }
            }
        }

        void HoldYouthTrial(Database db, YouthTrialDay t)
        {
            var clubIds = new HashSet<string>(ScoutingGeography.ClubIds(db, t.country));
            var locals = db.players.Where(p => clubIds.Contains(p.team) && !string.IsNullOrWhiteSpace(p.nationality)).ToArray();
            string nationality = locals.GroupBy(p => p.nationality).OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal).FirstOrDefault()?.Key ?? t.country;
            var names = locals.Where(p => p.nationality == nationality && !p.id.StartsWith("gen-", StringComparison.Ordinal) && !p.id.StartsWith("regen-", StringComparison.Ordinal) && p.name.Contains(' ')).Select(p => p.name).Distinct().ToArray();
            string[] first = names.Length > 0 ? names.Select(n => n.Split(' ')[0]).Distinct().ToArray() : new[] { "Alex", "Noah", "Elias", "Adam", "Sacha", "Léo" };
            string[] last = names.Length > 0 ? names.Select(n => n.Split(' ').Last()).Distinct().ToArray() : new[] { "Martin", "Morel", "Diallo", "Laurent", "Perrin", "Garcia" };
            float squad = Strength(db, club); int count = Math.Min(TrialistsMax, TrialistsBase + Level("academy") / 2);
            var scout = Staff("scout"); int judging = Math.Max(1, scout.judging), potentialJudging = ScoutPotentialJudging(scout);
            string[] roles = { "GK", "CB", "LB", "RB", "DM", "CM", "AM", "LW", "RW", "ST" };
            for (int i = 0; i < count; i++)
            {
                float rating = Mathx.Clamp(squad - TrialRatingBelowSquad + Roll() * TrialRatingSpread, TrialRatingMin, TrialRatingMax);
                float potential = Mathx.Clamp(rating + TrialPotentialMargin + Roll() * TrialPotentialSpread + Level("academy"), rating, TrialPotentialMax);
                var y = new YouthTrialist { id = t.id + "-" + i, name = first[(int)(Roll() * first.Length)] + " " + last[(int)(Roll() * last.Length)], role = roles[(int)(Roll() * roles.Length)], nationality = nationality, foot = Roll() < .2f ? "Left" : "Right", age = TrialMinAge + (int)(Roll() * TrialAgeSpan), rating = rating, potential = potential };
                (y.abilityLow, y.abilityHigh) = TrialRange(y.id, "ability", rating, judging);
                (y.potentialLow, y.potentialHigh) = TrialRange(y.id, "potential", potential, potentialJudging);
                t.trialists.Add(y);
            }
            t.status = "held"; t.closes = life.day + TrialDecisionDays;
            var best = t.trialists.OrderByDescending(y => y.potentialHigh + y.potentialLow).First();
            Mail(scout.wage > 0 ? scout.name : "Formation", "Journée de détection : " + count + " jeunes à l’essai", "Séance terminée (" + t.country + "). Le profil le plus prometteur selon nous : " + best.name + " (" + best.age + " ans). Vous avez jusqu’au " + Epoch.AddDays(t.closes).ToString("dd/MM") + " pour proposer un contrat de stagiaire (" + TrialMaxSignings + " au plus).", null, "academy");
        }

        // Fourchette juste (la vraie valeur reste dedans) mais décentrée selon le jugement du recruteur.
        static (int, int) TrialRange(string id, string key, float value, int judging)
        {
            float width = TrialRangeBase + (20 - judging) * TrialRangePerJudging;
            float center = value + AssessmentBias(id, key, 0) * width * CardCenterBias;
            return ((int)Math.Round(Math.Max(1, Math.Min(value, center - width))), (int)Math.Round(Math.Min(99, Math.Max(value, center + width))));
        }

        public PlayerData SignTrialist(Database db, string trialistId)
        {
            OffPitch(); var t = ActiveYouthTrial; var y = t?.trialists.FirstOrDefault(x => x.id == trialistId);
            if (t == null || t.status != "held" || y == null || y.status != "trial") throw new InvalidOperationException("Ce jeune n’est plus à l’essai.");
            if (t.signed >= TrialMaxSignings) throw new InvalidOperationException("Trois contrats de stagiaire au plus par journée de détection.");
            string role = y.role; var sample = db.Squad(club).FirstOrDefault(x => x.attributes?.Length > 0);
            var p = new PlayerData { id = "gen-" + y.id, name = y.name, team = "academy-" + club, age = y.age, number = 80 + t.signed, positions = new[] { role }, nationality = y.nationality, rating = y.rating, potential = y.potential, fitness = 100, morale = 80, wage = TrialistWage, value = TrialistValue, preferredFoot = y.foot,
                position = role == "GK" ? "GB" : new[] { "CB", "LB", "RB" }.Contains(role) ? "DEF" : new[] { "CM", "DM", "AM" }.Contains(role) ? "MIL" : "ATT" };
            if (db.Find(p.id) != null) throw new InvalidOperationException("Ce jeune a déjà signé.");
            p.attributes = (sample?.attributes ?? new[] { new AttributeValue { key = "shortPassing" }, new AttributeValue { key = "sprintSpeed" }, new AttributeValue { key = "finishing" } }).Select(a => new AttributeValue { key = a.key, value = Mathx.Clamp(y.rating + (Roll() - .5f) * 18, 10, 85) }).ToArray();
            db.players = db.players.Concat(new[] { p }).ToArray(); SavePlayer(p); world.youth.Add(new YouthPath { player = p.id, lastAcademyDay = life.day });
            y.status = "signed"; t.signed++;
            Mail("Formation", "Stagiaire recruté", p.name + " (" + p.age + " ans) rejoint le centre de formation après sa journée de détection.", p.id, "academy");
            return p;
        }
        public void ReleaseTrialist(string trialistId)
        {
            var y = ActiveYouthTrial?.trialists.FirstOrDefault(x => x.id == trialistId && x.status == "trial"); if (y != null) y.status = "released";
        }
    }
}
