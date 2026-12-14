using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Chiffres de l'habillage TV d'avant-match (logique pure) : joueur à suivre, remplaçants, affluence attendue.
    public static class BroadcastFacts
    {
        public const double ExpectedOccupancy=.92; // part de la capacité annoncée comme affluence attendue (0–1)
        public const int BenchSize=9;              // remplaçants montrés par équipe

        public static int ExpectedAttendance(int capacity)=>capacity<=0?0:(int)Math.Round(capacity*ExpectedOccupancy/100.0)*100;

        // Joueur à suivre : plus décisif de la saison (buts, puis passes décisives, puis note moyenne) ;
        // sans statistique, le titulaire le mieux noté.
        public static PlayerData PlayerToWatch(IList<PlayerData> starters,IEnumerable<PlayerStatLine> stats,int season,out string reason)
        {
            reason=null;if(starters==null||starters.Count==0)return null;
            var lines=(stats??Enumerable.Empty<PlayerStatLine>()).Where(l=>l.season==season).GroupBy(l=>l.id).ToDictionary(g=>g.Key,g=>PlayerStats.Total(g));
            var decisive=starters.Where(p=>lines.TryGetValue(p.id,out var l)&&l.goals+l.assists>0)
                .OrderByDescending(p=>lines[p.id].goals).ThenByDescending(p=>lines[p.id].assists).ThenByDescending(p=>lines[p.id].Rating).ThenBy(p=>p.id,StringComparer.Ordinal).FirstOrDefault();
            if(decisive!=null){var l=lines[decisive.id];reason=l.goals+" but"+(l.goals>1?"s":"")+" · "+l.assists+" passe"+(l.assists>1?"s":"")+" déc. cette saison";return decisive;}
            var best=starters.OrderByDescending(p=>p.rating).ThenBy(p=>p.id,StringComparer.Ordinal).First();
            reason="Meilleure note de l’effectif aligné ("+Math.Round(best.rating)+")";return best;
        }
        // Remplaçants : joueurs disponibles hors du onze, les mieux notés d'abord.
        public static List<PlayerData> Bench(IEnumerable<PlayerData> squad,IEnumerable<string> starters,int count=BenchSize)
        {
            var xi=new HashSet<string>(starters??Enumerable.Empty<string>());
            return (squad??Enumerable.Empty<PlayerData>()).Where(p=>p!=null&&!xi.Contains(p.id)&&p.unavailableDays<=0)
                .OrderByDescending(p=>p.rating).ThenBy(p=>p.id,StringComparer.Ordinal).Take(count).ToList();
        }
        // Confrontations directes jouées dans la carrière (victoires de a, nuls, victoires de b ; score avant tirs au but).
        public static (int aWins,int draws,int bWins) HeadToHead(IEnumerable<Fixture> fixtures,string a,string b,string excludeId=null)
        {
            int wa=0,d=0,wb=0;
            foreach(var f in (fixtures??Enumerable.Empty<Fixture>()).Where(f=>f.played&&f.id!=excludeId&&((f.home==a&&f.away==b)||(f.home==b&&f.away==a))).GroupBy(f=>f.id).Select(g=>g.Last())){
                int ga=f.home==a?f.hg:f.ag,gb=f.home==a?f.ag:f.hg;if(ga>gb)wa++;else if(ga<gb)wb++;else d++;
            }
            return (wa,d,wb);
        }
        // Nom de famille pour les bandeaux (« Kylian Mbappé » -> « MBAPPÉ »).
        public static string Surname(PlayerData p)
        {
            if(p==null)return "";
            string s=!string.IsNullOrWhiteSpace(p.surname)?p.surname:(p.name??"").Split(' ').LastOrDefault()??"";
            return s.ToUpperInvariant();
        }
    }
}
