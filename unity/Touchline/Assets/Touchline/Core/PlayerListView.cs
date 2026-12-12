using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Touchline.Core
{
    public enum PlayerSort{Selection,Condition,Name,Age,Level,Value,Position}
    public enum PlayerGroup{All,Available,Rest,Unavailable,Favourites}

    // Requête d'une liste de joueurs (effectif, transferts) : recherche, poste, groupe, tri.
    public sealed class PlayerListQuery
    {
        public string text="";
        public string position="Tous postes";
        public PlayerGroup group=PlayerGroup.All;
        public PlayerSort sort=PlayerSort.Selection;
        public bool descending;
    }

    // Filtrage et tri purs (sans Unity) des listes de joueurs. L'interface fournit la disponibilité et la condition.
    public static class PlayerListView
    {
        // Condition (0-100) sous laquelle un joueur disponible est « à ménager ».
        public const float RestBelowFitness=85f;
        const string From="àâäáãåçéèêëíìîïñóòôöõúùûüýÿœ",To="aaaaaaceeeeiiiinooooouuuuyyo";

        // Minuscule sans accents ; « œ » devient « o », suffisant pour une recherche.
        public static string Fold(string s)
        {
            if(string.IsNullOrEmpty(s))return "";
            var sb=new StringBuilder(s.Length);
            foreach(var ch in s.ToLowerInvariant()){int i=From.IndexOf(ch);sb.Append(i>=0?To[i]:ch);}
            return sb.ToString();
        }
        public static bool MatchesText(string name,string query)
        {
            var q=Fold((query??"").Trim());
            return q.Length==0||Fold(name).Contains(q);
        }

        // Toutes les fonctions de rappel sont facultatives : available vaut vrai, fitness 100, selectionOrder 99.
        public static List<PlayerData> Apply(IEnumerable<PlayerData> players,PlayerListQuery q,Func<PlayerData,bool> available=null,Func<PlayerData,float> fitness=null,Func<PlayerData,int> selectionOrder=null,ICollection<string> favourites=null)
        {
            q??=new PlayerListQuery();
            available??=_=>true;fitness??=_=>100f;selectionOrder??=_=>99;
            var rows=(players??Enumerable.Empty<PlayerData>()).Where(p=>p!=null&&MatchesText(p.name,q.text)&&FootballPositions.Matches(p,q.position??"Tous postes"));
            switch(q.group)
            {
                case PlayerGroup.Available: rows=rows.Where(available); break;
                case PlayerGroup.Rest: rows=rows.Where(p=>available(p)&&fitness(p)<RestBelowFitness); break;
                case PlayerGroup.Unavailable: rows=rows.Where(p=>!available(p)); break;
                case PlayerGroup.Favourites: rows=rows.Where(p=>favourites!=null&&favourites.Contains(p.id)); break;
            }
            // Tri croissant par défaut, sauf Niveau et Valeur (meilleur d'abord) ; descending inverse l'ordre.
            IOrderedEnumerable<PlayerData> ordered;
            switch(q.sort)
            {
                case PlayerSort.Condition: ordered=rows.OrderBy(fitness); break;
                case PlayerSort.Name: ordered=rows.OrderBy(p=>Fold(p.name),StringComparer.Ordinal); break;
                case PlayerSort.Age: ordered=rows.OrderBy(p=>p.age); break;
                case PlayerSort.Level: ordered=rows.OrderByDescending(p=>p.rating+p.development); break;
                case PlayerSort.Value: ordered=rows.OrderByDescending(p=>p.value); break;
                case PlayerSort.Position: ordered=rows.OrderBy(p=>PositionRank(p.position)); break;
                default: ordered=rows.OrderBy(selectionOrder); break;
            }
            var result=(q.sort==PlayerSort.Selection||q.sort==PlayerSort.Position?ordered.ThenBy(p=>p.position,StringComparer.Ordinal).ThenBy(p=>p.number):ordered.ThenBy(p=>Fold(p.name),StringComparer.Ordinal)).ThenBy(p=>p.id,StringComparer.Ordinal).ToList();
            if(q.descending)result.Reverse();
            return result;
        }

        // Gardien, défense, milieu, attaque.
        public static int PositionRank(string position)
        {
            switch(FootballPositions.Canonical(position))
            {
                case "GK": return 0;
                case "CB": return 1; case "LB": case "RB": case "LWB": case "RWB": return 2;
                case "DM": return 3; case "CM": return 4; case "AM": case "LM": case "RM": return 5;
                case "LW": case "RW": return 6; case "SS": case "CF": case "ST": return 7;
                default: return 8;
            }
        }

        // Compte les filtres actifs (hors tri) pour le bouton « Effacer ».
        public static int ActiveFilters(PlayerListQuery q)=>q==null?0:(string.IsNullOrWhiteSpace(q.text)?0:1)+(q.position=="Tous postes"||q.position=="Tous"||string.IsNullOrEmpty(q.position)?0:1)+(q.group==PlayerGroup.All?0:1);
    }

    public partial class Career
    {
        // Joueurs épinglés par le manager (tous clubs). Absent des anciennes sauvegardes : recréé vide.
        public List<string> favouritePlayers=new List<string>();
        public bool IsFavourite(string id)=>id!=null&&favouritePlayers!=null&&favouritePlayers.Contains(id);
        // Renvoie le nouvel état (vrai = épinglé).
        public bool ToggleFavourite(string id)
        {
            if(string.IsNullOrEmpty(id))return false;
            favouritePlayers??=new List<string>();
            if(favouritePlayers.Remove(id))return false;
            favouritePlayers.Add(id);return true;
        }
    }
}
