using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Stade d'un club depuis Wikidata (CC0) : club -> stade actuel (P115) -> capacite (P1083). Fichier produit par .github/workflows/stadiums.yml (tools/OpenData/fetch_stadiums.py).
    [Serializable] public sealed class VenueCandidate { public string club,label,aliases,venue,venueLabel;public int cap; }
    public static class StadiumMatch
    {
        public const float MinSimilarity=.85f,MinReserveSimilarity=.99f; // une equipe reserve ne recoit un stade que sur un nom identique
        public const int MinCapacity=500,MaxCapacity=150000;               // en dehors : capacite jugee non fiable, le stade est garde sans capacite
        public static float Score(string clubName,VenueCandidate c)
        {
            float best=ClubNameMatch.Similarity(clubName,c.label??"");
            if(!string.IsNullOrEmpty(c.aliases))foreach(var a in c.aliases.Split('|'))if(a.Length>0)best=Math.Max(best,ClubNameMatch.Similarity(clubName,a));
            return best;
        }
        // Meilleur club par similarite de nom, puis (meme club ou egalite) le stade de plus grande capacite.
        public static VenueCandidate Pick(string clubName,bool reserve,IEnumerable<VenueCandidate> candidates)
        {
            float min=reserve?MinReserveSimilarity:MinSimilarity;
            return candidates.Where(c=>!IsTrainingGround(c.venueLabel)).Select(c=>(c,s:Score(clubName,c))).Where(x=>x.s>=min)
                .OrderByDescending(x=>x.s).ThenByDescending(x=>x.c.cap).ThenBy(x=>x.c.venueLabel,StringComparer.Ordinal).Select(x=>x.c).FirstOrDefault();
        }
        // Wikidata liste parfois le centre d'entrainement comme stade actuel : il n'est jamais retenu comme stade (le club reste sans stade documente plutot qu'avec un terrain d'entrainement).
        public static bool IsTrainingGround(string venue)=>!string.IsNullOrEmpty(venue)&&System.Text.RegularExpressions.Regex.IsMatch(venue,@"training|academy|akademi|akademia",System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        public static int ReliableCapacity(int cap)=>cap>=MinCapacity&&cap<=MaxCapacity?cap:0;
    }
}
