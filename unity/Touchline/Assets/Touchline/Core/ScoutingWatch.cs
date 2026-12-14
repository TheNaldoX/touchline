using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Suivi de la sélection (shortlist) à la FM : instantané à l'ajout, alertes de la cellule
    // (transfert, joueur libéré, variation de valeur) et pépites repérées dans les rapports.
    [Serializable] public class ShortlistWatch
    {
        public string player, team, fromTeam; public int added; public long value, addedValue;
    }
    public sealed class ShortlistTrackRow
    {
        public PlayerData player; public ScoutReportCardData card; public int days, contractDays = -1;
        public long addedValue; public float valueChange; public string fromTeam, rival;
        public List<string> badges = new List<string>(); public bool urgent;
    }
    public sealed class GemProspect { public PlayerData player; public ScoutReportCardData card; public float potentialStars; public bool fresh; }

    public partial class Career
    {
        public List<ShortlistWatch> shortlistWatch = new List<ShortlistWatch>();
        public List<string> gemsNotified = new List<string>();

        const float WatchValueAlertShare = .25f;  // variation de valeur (part de la dernière valeur signalée) qui déclenche une alerte
        const int WatchContractBadgeDays = 365;   // badge « fin de contrat » sous un an
        public const int GemMaxAge = 21;          // âge maximal d'une pépite
        public const float GemMinStars = 4f;      // potentiel estimé, en étoiles relatives au onze du club (1–5)
        const int GemMinKnowledge = 65;           // connaissance (%) nécessaire pour juger le potentiel
        const int GemDigestDays = 28;             // un bilan des pépites par mois
        const int GemDigestMax = 3;               // joueurs cités par bilan
        const int MaxGemsNotified = 60;

        float SquadReference(Database db) => db.Squad(club).OrderByDescending(x => x.rating + x.development).Take(11).Select(x => x.rating + x.development).DefaultIfEmpty(65).Average();

        void SyncShortlistWatch(Database db)
        {
            shortlist ??= new List<string>(); shortlistWatch ??= new List<ShortlistWatch>();
            shortlistWatch.RemoveAll(w => !shortlist.Contains(w.player));
            foreach (var id in shortlist)
            {
                if (shortlistWatch.Any(w => w.player == id)) continue; var p = db.Find(id); if (p == null) continue;
                shortlistWatch.Add(new ShortlistWatch { player = id, team = p.team, fromTeam = p.team, added = life.day, value = p.value, addedValue = p.value });
            }
        }

        /// <summary>Quotidien : alertes de la cellule sur les joueurs suivis, puis bilan mensuel des pépites.</summary>
        public void ScoutingWatchDay(Database db)
        {
            if (world == null || world.managerStatus != "employed") return;
            SyncShortlistWatch(db);
            foreach (var w in shortlistWatch.ToArray())
            {
                var p = db.Find(w.player); if (p == null) continue;
                if (p.team == club || p.team == "retired") { if (p.team == "retired") Mail("Cellule recrutement", "Fin de carrière d’une cible", p.name + " met un terme à sa carrière. Il quitte votre sélection.", p.id, "scout"); shortlist.Remove(w.player); shortlistWatch.Remove(w); continue; }
                if (p.team != w.team)
                {
                    bool rivalMail = rivalBids?.Any(b => b.player == p.id && b.status == "signed" && b.club == p.team) == true; // déjà annoncé par la cellule
                    if (p.team == "free") Mail("Cellule recrutement", "Cible libre de tout contrat", p.name + " est désormais libre : il peut signer sans indemnité. Contactez son agent avant la concurrence.", p.id, "scout");
                    else if (!rivalMail) Mail("Cellule recrutement", "Transfert d’une cible", p.name + " quitte " + ClubLabel(db, w.team) + " pour " + ClubLabel(db, p.team) + ". Il reste dans votre sélection ; son nouveau club fixera son prix.", p.id, "scout");
                    w.team = p.team; w.value = p.value;
                }
                if (w.value > 0 && Math.Abs(p.value - w.value) >= w.value * WatchValueAlertShare)
                {
                    bool up = p.value > w.value;
                    Mail("Cellule recrutement", up ? "Valeur en hausse" : "Valeur en baisse", p.name + " est désormais estimé à " + p.value.ToString("N0") + " € (" + (up ? "+" : "") + Math.Round((p.value - w.value) * 100.0 / w.value) + " % depuis la dernière alerte).", p.id, "scout");
                    w.value = p.value;
                }
            }
            if (life.day % GemDigestDays == 0 && Staff("scout").wage > 0) GemDigest(db);
        }

        void GemDigest(Database db)
        {
            gemsNotified ??= new List<string>();
            var fresh = Gems(db, 50).Where(g => !gemsNotified.Contains(g.player.id)).Take(GemDigestMax).ToList(); if (fresh.Count == 0) return;
            foreach (var g in fresh) gemsNotified.Add(g.player.id);
            if (gemsNotified.Count > MaxGemsNotified) gemsNotified.RemoveRange(0, gemsNotified.Count - MaxGemsNotified);
            Mail(Staff("scout").name, "Pépites repérées", "Notre réseau signale " + fresh.Count + " jeune(s) au fort potentiel : " + string.Join(" ; ", fresh.Select(g => g.player.name + " (" + g.player.age + " ans, " + ClubLabel(db, g.player.team) + ", potentiel " + ClubRatingScale.Range(g.card.potential, SquadReference(db)) + ")")) + ". Retrouvez-les dans Recrutement > Détection.", fresh[0].player.id, "scout");
        }

        /// <summary>Jeunes (≤ 21 ans) observés dont le potentiel estimé atteint 4 étoiles du club. Rien n'est révélé sans rapport.</summary>
        public List<GemProspect> Gems(Database db, int limit = 12)
        {
            float reference = SquadReference(db); gemsNotified ??= new List<string>();
            return world.reports.Where(r => (string.IsNullOrEmpty(r.club) || r.club == club)).Select(r => r.player).Distinct()
                .Select(db.Find).Where(p => Scoutable(p) && p.age <= GemMaxAge && Knowledge(p.id) >= GemMinKnowledge)
                .Select(p => { var card = ScoutReportCard(db, p.id); return new GemProspect { player = p, card = card, potentialStars = card.potential.known ? ClubRatingScale.Relative(card.potential.Middle, reference) : 0, fresh = !gemsNotified.Contains(p.id) }; })
                .Where(g => g.potentialStars >= GemMinStars).OrderByDescending(g => g.potentialStars).ThenBy(g => g.player.age).ThenBy(g => g.player.id, StringComparer.Ordinal).Take(limit).ToList();
        }
        public bool IsGem(Database db, string id) => Gems(db, 200).Any(g => g.player.id == id);

        /// <summary>Tableau de suivi : évolution depuis l'ajout, contrat, concurrence et badges d'alerte.</summary>
        public List<ShortlistTrackRow> ShortlistTracking(Database db)
        {
            SyncShortlistWatch(db); var rows = new List<ShortlistTrackRow>();
            foreach (var w in shortlistWatch)
            {
                var p = db.Find(w.player); if (p == null) continue;
                var row = new ShortlistTrackRow { player = p, card = ScoutReportCard(db, p.id), days = Math.Max(0, life.day - w.added), addedValue = w.addedValue, fromTeam = w.fromTeam != p.team ? w.fromTeam : null, rival = RecruitmentRivalStatus(db, p.id) };
                row.valueChange = w.addedValue > 0 ? (p.value - w.addedValue) / (float)w.addedValue : 0;
                var contract = world.contracts.FirstOrDefault(c => c.player == p.id && !c.IsLoan);
                if (contract != null && p.team != "free") row.contractDays = Math.Max(0, contract.until - life.day);
                if (p.team == "free") row.badges.Add("Libre");
                else if (CanPrecontract(db, p.id)) row.badges.Add("Précontrat possible");
                else if (row.contractDays >= 0 && row.contractDays <= WatchContractBadgeDays) row.badges.Add("Contrat < 1 an");
                if (rivalBids?.Any(b => b.player == p.id && b.status == "open") == true) { row.badges.Add("Offre rivale"); row.urgent = true; }
                if (row.fromTeam != null) row.badges.Add(p.team == "free" ? "Libéré" : "Transféré");
                if (row.valueChange >= WatchValueAlertShare) row.badges.Add("Valeur ↑"); else if (row.valueChange <= -WatchValueAlertShare) row.badges.Add("Valeur ↓");
                if (p.age <= GemMaxAge && row.card.potential.known && ClubRatingScale.Relative(row.card.potential.Middle, SquadReference(db)) >= GemMinStars) row.badges.Add("Pépite");
                if (Knowledge(p.id) < 40) row.badges.Add("À observer");
                row.urgent |= p.team == "free" || row.badges.Contains("Précontrat possible");
                rows.Add(row);
            }
            return rows.OrderByDescending(r => r.urgent).ThenBy(r => GradeOrder(r.card.grade)).ThenBy(r => r.player.name, StringComparer.Ordinal).ToList();
        }
        static int GradeOrder(string grade) => grade switch { "A" => 0, "B" => 1, "C" => 2, "D" => 3, "E" => 4, _ => 5 };
    }
}
