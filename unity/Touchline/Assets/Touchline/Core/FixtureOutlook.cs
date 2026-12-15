using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Lecture des écrans refaits (feat/refonte-ecrans) : difficulté des prochains matchs et évolution de la trésorerie.
    // Pur affichage : aucune règle de jeu ni tirage aléatoire.
    public static class FixtureOutlook
    {
        public const int SquadCore=14;        // joueurs retenus pour le niveau d'une équipe (onze + trois remplaçants)
        public const float HomeEdge=1.5f;     // points de note (0-100) accordés à l'équipe qui reçoit
        public const float EvenBand=3f;       // écart de note (0-100) en deçà duquel la rencontre est jugée équilibrée
        public const int Easy=0,Even=1,Hard=2;

        // Niveau d'une équipe : moyenne des SquadCore meilleures notes (0 si aucun joueur).
        public static float TeamLevel(IEnumerable<float> ratings)
        {
            var best=(ratings??Enumerable.Empty<float>()).OrderByDescending(r=>r).Take(SquadCore).ToList();
            return best.Count==0?0:best.Average();
        }
        // Difficulté vue du club : écart de niveau corrigé de l'avantage du terrain.
        public static int Difficulty(float own,float opponent,bool home)
        {
            float gap=opponent-own+(home?-HomeEdge:HomeEdge);
            return gap>=EvenBand?Hard:gap<=-EvenBand?Easy:Even;
        }
        public static string Label(int difficulty)=>difficulty==Easy?"Abordable":difficulty==Hard?"Difficile":"Équilibré";

        // Solde en fin de chaque semaine, du plus ancien au plus récent (le dernier point = solde du jour).
        // Le solde passé est reconstitué en retirant les mouvements postérieurs.
        public static List<long> WeeklyBalance(long cash,IEnumerable<AccountEntry> ledger,int today,int weeks)
        {
            var entries=(ledger??Enumerable.Empty<AccountEntry>()).Where(e=>e!=null&&e.day<=today).ToList();var result=new List<long>();
            for(int w=Math.Max(1,weeks)-1;w>=0;w--){int end=today-7*w;result.Add(cash-entries.Where(e=>e.day>end).Sum(e=>e.amount));}
            return result;
        }
    }
}
