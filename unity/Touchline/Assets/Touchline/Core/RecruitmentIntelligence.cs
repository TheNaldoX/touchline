using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Personnalité d'un agent : dérivée de l'identité du joueur (stable, jamais sauvegardée).
    public sealed class AgentPersonality
    {
        public string key, label, description; public float counterFactor; // multiplicateur du salaire de contre-offre
    }
    public sealed class NetworkCoverageRow
    {
        public string country; public int knowledge, reports, scouts, active; public bool home;
    }
    public sealed class NegotiationRow
    {
        public string player, kind, state, tone, rival; public long fee, wage; public int dueIn = -1; public bool actionable;
    }
    public sealed class RumourRow { public string player, text, tone; }
    public sealed class ValueTarget { public PlayerData player; public ScoutReportCardData card; public float score; public string reason; }
    public sealed class SquadAttributeGap { public string key, label; public int target, squad; }

    // Couche d'analyse du recrutement : réseau, négociations, rumeurs, analyse de données. Lecture seule,
    // construite à partir des rapports déjà réalisés (aucun attribut caché n'est révélé).
    public partial class Career
    {
        static readonly AgentPersonality[] AgentPersonalities =
        {
            new AgentPersonality{key="greedy", label="Gourmand", description="Cherche la prime maximale : ses contre-offres sont plus élevées.", counterFactor=AgentGreedyFactor},
            new AgentPersonality{key="hardball", label="Intransigeant", description="Négocie dur et accepte peu de concessions.", counterFactor=AgentHardballFactor},
            new AgentPersonality{key="pragmatic", label="Pragmatique", description="Reste proche de la valeur de marché.", counterFactor=1f},
            new AgentPersonality{key="loyal", label="Loyal", description="Valorise le projet sportif : contre-offres plus modérées.", counterFactor=AgentLoyalFactor},
        };
        const float AgentGreedyFactor = 1.06f, AgentHardballFactor = 1.03f, AgentLoyalFactor = .96f; // × salaire de contre-offre
        const int AgentGreedyShare = 25, AgentHardballShare = 45, AgentPragmaticShare = 75;           // seuils cumulés (0–99)
        const int ValueTargetMinKnowledge = 40;       // connaissance (%) pour juger un joueur sous-évalué
        const float ValueTargetMinScore = .2f;        // écart minimal entre rang de niveau et rang de valeur (0–1)
        const int RumourMax = 8;
        const int NegotiationHorizonDays = 30;

        public AgentPersonality AgentFor(string playerId)
        {
            uint roll = StableIdentity("agent-personality/" + playerId) % 100;
            return roll < AgentGreedyShare ? AgentPersonalities[0] : roll < AgentHardballShare ? AgentPersonalities[1] : roll < AgentPragmaticShare ? AgentPersonalities[2] : AgentPersonalities[3];
        }

        /// <summary>Couverture du réseau par territoire : meilleure connaissance d'un recruteur en poste, rapports terminés, affectations.</summary>
        public List<NetworkCoverageRow> NetworkCoverage(Database db)
        {
            EnsureDepartment(db); var rows = new Dictionary<string, NetworkCoverageRow>(StringComparer.Ordinal);
            NetworkCoverageRow Row(string country) { if (!rows.TryGetValue(country, out var r)) rows[country] = r = new NetworkCoverageRow { country = country }; return r; }
            string home = HomeTerritory(db); if (home != null) Row(home).home = true;
            var keys = new HashSet<string>(DepartmentScouts().Select(ScoutKey));
            foreach (var k in scoutRegions.Where(k => keys.Contains(k.staff))) { var r = Row(k.country); r.knowledge = Math.Max(r.knowledge, k.level); }
            foreach (var rep in world.reports.Where(r => r.confidence >= 90 && (string.IsNullOrEmpty(r.club) || r.club == club)))
            { var t = PlayerTerritory(db, db.Find(rep.player)); if (t != null) Row(t).reports++; }
            foreach (var rep in world.reports.Where(r => r.confidence < 90 && (string.IsNullOrEmpty(r.club) || r.club == club)))
            { var t = PlayerTerritory(db, db.Find(rep.player)); if (t != null) Row(t).active++; }
            foreach (var a in scoutAssignments.Where(a => keys.Contains(a.staff) && a.country != "Tous")) Row(a.country).scouts++;
            return rows.Values.OrderByDescending(r => r.home).ThenByDescending(r => r.knowledge).ThenByDescending(r => r.reports).ThenBy(r => r.country, StringComparer.Ordinal).ToList();
        }

        /// <summary>Négociations ouvertes du club (achats, prêts, précontrats) et offres rivales sur ses cibles.</summary>
        public List<NegotiationRow> Negotiations(Database db)
        {
            var rows = new List<NegotiationRow>();
            foreach (var o in world.offers.Where(o => OfferForManagedClub(o) && !o.renewal && (o.status == "pending" || o.status == "counter" || o.status == "accepted" || o.status == "scheduled")))
            {
                var row = new NegotiationRow { player = o.player, fee = o.fee, wage = o.wage, rival = RecruitmentRivalStatus(db, o.player), kind = o.loan ? "Prêt" : o.precontract ? "Précontrat" : "Achat" };
                switch (o.status)
                {
                    case "pending": row.state = "Réponse attendue" + (o.due > life.day ? " sous " + (o.due - life.day) + " j" : ""); row.tone = "blue"; row.dueIn = Math.Max(0, o.due - life.day); break;
                    case "counter": row.state = "Contre-proposition à étudier"; row.tone = "orange"; row.actionable = true; break;
                    case "accepted": row.state = "Accord de principe · à signer"; row.tone = "lime"; row.actionable = true; row.dueIn = Math.Max(0, o.due + 7 - life.day); break;
                    default: row.state = "Signature programmée"; row.tone = "lime"; break;
                }
                if (row.rival != null && row.rival.StartsWith("Offre", StringComparison.Ordinal)) row.tone = "red";
                rows.Add(row);
            }
            foreach (var b in rivalBids.Where(b => b.status == "open" && shortlist.Contains(b.player) && !rows.Any(r => r.player == b.player)))
                rows.Add(new NegotiationRow { player = b.player, kind = "Offre rivale", state = ClubLabel(db, b.club) + " · décision vers le " + Epoch.AddDays(b.decision).ToString("dd/MM"), tone = "red", fee = b.fee, wage = b.wage, dueIn = Math.Max(0, b.decision - life.day) });
            return rows.OrderByDescending(r => r.actionable).ThenBy(r => r.dueIn < 0 ? int.MaxValue : r.dueIn).ThenBy(r => r.player, StringComparer.Ordinal).ToList();
        }

        /// <summary>Rumeurs du marché sur les cibles suivies : concurrents, joueurs hésitants, fins de contrat.</summary>
        public List<RumourRow> Rumours(Database db)
        {
            var rows = new List<RumourRow>(); var seen = new HashSet<string>();
            var targets = shortlist.Concat(world.offers.Where(o => OfferForManagedClub(o) && (o.status == "pending" || o.status == "counter") && !o.renewal).Select(o => o.player)).Distinct().ToArray();
            foreach (var id in targets)
            {
                var p = db.Find(id); if (!Scoutable(p) || !seen.Add(id)) continue;
                var bid = rivalBids.LastOrDefault(b => b.player == id && b.status == "open");
                if (bid != null) { rows.Add(new RumourRow { player = id, tone = "red", text = ClubLabel(db, bid.club) + " a déposé une offre pour " + p.name + "." }); continue; }
                if (p.team != "free")
                {
                    var rival = RecruitmentRival(db, p, out bool starter);
                    if (rival != null) rows.Add(new RumourRow { player = id, tone = starter ? "orange" : "blue", text = ClubLabel(db, rival.id) + " suit " + p.name + (starter ? " comme titulaire." : " pour sa rotation.") });
                }
                if (Knowledge(id) >= ValueTargetMinKnowledge)
                {
                    var interest = PlayerTransferInterest(db, id);
                    if (interest.level == 1) rows.Add(new RumourRow { player = id, tone = "orange", text = p.name + " hésite à rejoindre votre projet (" + interest.label.ToLowerInvariant() + ")." });
                    else if (interest.refuses) rows.Add(new RumourRow { player = id, tone = "red", text = p.name + " ne veut pas entendre parler de votre club pour l’instant." });
                }
                var contract = world.contracts.FirstOrDefault(c => c.player == id && !c.IsLoan);
                if (p.team != "free" && contract != null && contract.until > life.day && contract.until - life.day <= AlertContractDays) rows.Add(new RumourRow { player = id, tone = "lime", text = "Le contrat de " + p.name + " expire dans " + (contract.until - life.day) + " j : précontrat possible." });
                if (p.team == "free") rows.Add(new RumourRow { player = id, tone = "lime", text = p.name + " est libre et écoute les propositions." });
            }
            return rows.Take(RumourMax).ToList();
        }

        /// <summary>Joueurs observés dont le niveau estimé est bien supérieur à ce que leur valeur laisse attendre (même ligne).</summary>
        public List<ValueTarget> UndervaluedTargets(Database db, string role = "Tous", int limit = 10)
        {
            var known = world.reports.Where(r => string.IsNullOrEmpty(r.club) || r.club == club).Select(r => r.player).Distinct().Select(db.Find)
                .Where(p => Scoutable(p) && Knowledge(p.id) >= ValueTargetMinKnowledge && FootballPositions.Matches(p, role)).ToList();
            if (known.Count == 0) return new List<ValueTarget>();
            var byGroup = db.players.Where(p => Scoutable(p) && p.value > 0).GroupBy(Group).ToDictionary(g => g.Key, g => g.Select(p => p.value).OrderBy(v => v).ToArray(), StringComparer.Ordinal);
            var result = new List<ValueTarget>(); var cards = new Dictionary<string, ScoutReportCardData>();
            foreach (var p in known) cards[p.id] = ScoutReportCard(db, p.id);
            var levels = known.Where(p => cards[p.id].ability.known).GroupBy(Group).ToDictionary(g => g.Key, g => g.Select(p => cards[p.id].ability.Middle).OrderBy(v => v).ToArray(), StringComparer.Ordinal);
            foreach (var p in known)
            {
                var card = cards[p.id]; if (!card.ability.known) continue;
                string g = Group(p); if (!byGroup.TryGetValue(g, out var values) || !levels.TryGetValue(g, out var lv)) continue;
                float levelRank = Rank(lv, card.ability.Middle), valueRank = Rank(values, p.value);
                float score = levelRank - valueRank; if (score < ValueTargetMinScore) continue;
                result.Add(new ValueTarget { player = p, card = card, score = score, reason = "Niveau parmi les meilleurs de vos observations (" + (int)(levelRank * 100) + " %) pour une valeur de marché dans les " + (int)(valueRank * 100) + " % de sa ligne." });
            }
            return result.OrderByDescending(t => t.score).ThenBy(t => t.player.id, StringComparer.Ordinal).Take(limit).ToList();
        }
        static float Rank(IList<long> sorted, long v) { int n = 0; while (n < sorted.Count && sorted[n] < v) n++; return sorted.Count <= 1 ? .5f : n / (float)(sorted.Count - 1); }
        static float Rank(IList<int> sorted, int v) { int n = 0; while (n < sorted.Count && sorted[n] < v) n++; return sorted.Count <= 1 ? .5f : n / (float)(sorted.Count - 1); }

        /// <summary>Recherche par attribut observé (fourchette basse ≥ seuil, échelle 1–20), uniquement parmi les joueurs déjà observés.</summary>
        public List<PlayerData> SearchByAttribute(Database db, string key, int minLow, string role = "Tous", int limit = 20)
            => world.reports.Where(r => string.IsNullOrEmpty(r.club) || r.club == club).Select(r => r.player).Distinct().Select(db.Find)
                .Where(p => Scoutable(p) && FootballPositions.Matches(p, role) && AssessedAttribute(db, p.id, key) is var a && a.known && a.low >= minLow)
                .OrderByDescending(p => { var a = AssessedAttribute(db, p.id, key); return a.low + a.high; }).ThenBy(p => p.id, StringComparer.Ordinal).Take(limit).ToList();

        /// <summary>Comparaison avec l'effectif : attributs clés du poste, fourchette médiane de la cible contre moyenne des joueurs du club de la même ligne.</summary>
        public List<SquadAttributeGap> SquadComparison(Database db, string id)
        {
            var p = db.Find(id); var gaps = new List<SquadAttributeGap>(); if (p == null || !RelevantAttributes.TryGetValue(Group(p), out var keys)) return gaps;
            var mates = db.Squad(club).Where(x => x.id != id && Group(x) == Group(p)).ToList(); if (mates.Count == 0) return gaps;
            foreach (var key in keys)
            {
                var a = AssessedAttribute(db, id, key); if (!a.known || !AttributeLabels.TryGetValue(key, out var label)) continue;
                var vals = mates.Where(m => m.attributes?.Any(x => x.key == key) == true).Select(m => (int)Mathx.Clamp((float)Math.Round(m.Attribute(key) / 5), 1, 20)).ToList(); if (vals.Count == 0) continue;
                gaps.Add(new SquadAttributeGap { key = key, label = label, target = (a.low + a.high) / 2, squad = (int)Math.Round(vals.Average()) });
            }
            return gaps.OrderByDescending(g => Math.Abs(g.target - g.squad)).ThenBy(g => g.key, StringComparer.Ordinal).ToList();
        }

        /// <summary>Résumé des affectations et missions actives (focus : poste, âge, valeur).</summary>
        public List<string> ActiveFocuses(Database db)
        {
            EnsureDepartment(db); var lines = new List<string>();
            foreach (var a in scoutAssignments) { var s = DepartmentScouts().FirstOrDefault(m => ScoutKey(m) == a.staff); if (s != null) lines.Add(s.name + " · " + AssignmentLabel(a) + " · " + a.reports + " rapport(s)"); }
            foreach (var m in world.scoutMissions.Where(m => m.club == club && (m.status == "active" || m.status == "finishing")))
                lines.Add("Mission " + FootballPositions.Label(m.role) + " · " + m.minAge + "–" + m.maxAge + " ans · ≤ " + m.maxFee.ToString("N0") + " € · " + m.found + " profil(s) · reste " + m.remaining.ToString("N0") + " €");
            return lines;
        }
    }
}
