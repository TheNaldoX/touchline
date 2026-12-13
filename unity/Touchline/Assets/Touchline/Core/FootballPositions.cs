using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Shared labels and read-time aliases for searches and tactical fit.
    // Imported positions and saved identifiers are never rewritten.
    public static class FootballPositions
    {
        public static string Canonical(string role)=>role=="CDM"?"DM":role=="CAM"?"AM":role=="GB"?"GK":role;
        public static bool Matches(PlayerData player,string role)
        {
            if(player==null)return false;
            if(role=="Tous"||role=="Tous postes")return true;
            var target=Canonical(role);
            return Canonical(player.position)==target||(player.positions?.Any(p=>Canonical(p)==target)??false);
        }
        public static string Short(string role)
        {
            switch(role)
            {
                case "GK": return "GB"; case "CB": return "DC";
                case "LB": return "DG"; case "RB": return "DD";
                case "LWB": return "PG"; case "RWB": return "PD";
                case "CDM": case "DM": return "MDC"; case "CM": return "MC"; case "CAM": case "AM": return "MOC";
                case "LM": return "MG"; case "RM": return "MD";
                case "LW": return "AG"; case "RW": return "AD";
                case "ST": return "BT"; case "CF": return "AC"; case "SS": return "SA";
                // Codes deja francais (idempotent) et groupes du jeu.
                case "GB": case "DC": case "DG": case "DD": case "PG": case "PD": case "MDC": case "MC": case "MOC": case "MG": case "MD": case "AG": case "AD": case "BT": case "AC": case "SA": return role;
                case "DEF": case "MIL": case "ATT": return role;
                default: return string.IsNullOrWhiteSpace(role)?"—":role;
            }
        }
        // Every code the importer or the formations can produce; each must have a French short form and label (tested).
        public static readonly string[] KnownCodes={"GK","GB","CB","LB","RB","LWB","RWB","CDM","DM","CM","CAM","AM","LM","RM","LW","RW","ST","CF","SS","DEF","MIL","ATT"};
        public static string Label(string role)
        {
            switch(role)
            {
                case "Tous": case "Tous postes": return "Tous les postes";
                case "GB": case "GK": return "Gardien";
                case "DC": return "Défenseur central"; case "DG": return "Défenseur gauche"; case "DD": return "Défenseur droit";
                case "PG": return "Piston gauche"; case "PD": return "Piston droit";
                case "MDC": return "Milieu défensif"; case "MC": return "Milieu central"; case "MOC": return "Milieu offensif";
                case "MG": return "Milieu gauche"; case "MD": return "Milieu droit"; case "AG": return "Ailier gauche"; case "AD": return "Ailier droit";
                case "BT": return "Buteur"; case "AC": return "Avant-centre"; case "SA": return "Second attaquant";
                case "DEF": return "Défenseur"; case "MIL": return "Milieu"; case "ATT": return "Attaquant";
                case "CB": return "Défenseur central";
                case "LB": return "Défenseur gauche"; case "RB": return "Défenseur droit";
                case "LWB": return "Piston gauche"; case "RWB": return "Piston droit";
                case "CDM": case "DM": return "Milieu défensif"; case "CM": return "Milieu central"; case "CAM": case "AM": return "Milieu offensif";
                case "LM": return "Milieu gauche"; case "RM": return "Milieu droit";
                case "LW": return "Ailier gauche"; case "RW": return "Ailier droit";
                case "ST": return "Buteur"; case "CF": return "Avant-centre"; case "SS": return "Second attaquant";
                default: return string.IsNullOrWhiteSpace(role)?"Poste non renseigné":role;
            }
        }
        // Repertoire ordonne avec familiarite : (poste canonique, niveau N/A/C). Anciennes donnees : principal naturel, autres accomplis.
        public static IEnumerable<KeyValuePair<string,char>> Repertoire(PlayerData player)
        {
            var seen=new HashSet<string>();
            foreach(var role in (player?.positions??Array.Empty<string>()).Where(r=>!string.IsNullOrWhiteSpace(r)))
            { var c=Canonical(role);if(seen.Add(c))yield return new KeyValuePair<string,char>(c,player.Familiarity(c)); }
        }
        // Liste courte des lignes d'effectif : poste principal + au plus `maxSecondary` postes naturels ou accomplis.
        // Les postes « competents » (voisins proches) restent reserves au profil et au panneau detaille.
        public const int RowSecondaryPositions=2;
        public static string RowList(PlayerData player,int maxSecondary=RowSecondaryPositions)
        {
            if(player==null)return "—";
            var roles=new List<string>();var seen=new HashSet<string>();
            foreach(var r in player.positions??Array.Empty<string>())
            {
                if(string.IsNullOrWhiteSpace(r))continue;var c=Canonical(r);
                if(seen.Count>0&&player.Familiarity(c)=='C')continue;
                if(seen.Add(c)){roles.Add(r);if(roles.Count>=1+maxSecondary)break;}
            }
            if(roles.Count==0)roles.Add(player.position);
            return CompactList(roles);
        }
        public static string List(IEnumerable<string> roles)=>string.Join(" / ",(roles??Array.Empty<string>()).Select(Label).Distinct());
        public static string CompactList(IEnumerable<string> roles)=>string.Join(" / ",(roles??Array.Empty<string>()).Select(Short).Distinct());
    }
}
