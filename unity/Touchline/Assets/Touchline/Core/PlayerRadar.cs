using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Profil radar (huit axes, échelle 1–20) tiré des attributs connus : moyenne des fourchettes
    // du recruteur, jamais des valeurs cachées tant que le joueur n'est pas observé.
    public struct RadarAxis { public string label; public float low, high; public bool known; }

    public partial class Career
    {
        static readonly (string label, string[] keys)[] FieldRadar =
        {
            ("Vitesse", new[] { "acceleration", "sprintSpeed", "agility" }),
            ("Technique", new[] { "ballControl", "dribbling", "curve" }),
            ("Passe", new[] { "shortPassing", "longPassing", "vision", "crossing" }),
            ("Frappe", new[] { "finishing", "shotPower", "longShots", "volleys" }),
            ("Jeu aérien", new[] { "headingAccuracy", "jumping" }),
            ("Défense", new[] { "standingTackle", "slidingTackle", "interceptions", "defensiveAwareness" }),
            ("Physique", new[] { "strength", "stamina", "balance", "aggression" }),
            ("Mental", new[] { "composure", "reactions", "positioning" }),
        };
        static readonly (string label, string[] keys)[] KeeperRadar =
        {
            ("Plongeon", new[] { "gkDiving" }), ("Réflexes", new[] { "gkReflexes" }), ("Prise de balle", new[] { "gkHandling" }),
            ("Placement", new[] { "gkPositioning" }), ("Jeu au pied", new[] { "gkKicking", "shortPassing", "longPassing" }),
            ("Détente", new[] { "jumping", "agility" }), ("Physique", new[] { "strength", "stamina" }), ("Mental", new[] { "composure", "reactions" }),
        };

        /// <summary>Axes du radar (1–20). Axe inconnu si aucun attribut du groupe n'est évalué.</summary>
        public List<RadarAxis> PlayerRadar(Database db, string id)
        {
            var p = db.Find(id); var axes = new List<RadarAxis>(); if (p == null) return axes;
            foreach (var (label, keys) in p.Goalkeeper ? KeeperRadar : FieldRadar)
            {
                var known = keys.Select(k => AssessedAttribute(db, id, k)).Where(a => a.known).ToArray();
                axes.Add(known.Length == 0 ? new RadarAxis { label = label } : new RadarAxis { label = label, known = true, low = (float)known.Average(a => a.low), high = (float)known.Average(a => a.high) });
            }
            return axes;
        }
    }
}
