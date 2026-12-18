using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Légendes d'un club et temple de la renommée : score d'ancienneté et de production sur toutes les saisons passées au club.
    // Pur calcul sur des lignes de statistiques ; titres collectifs fournis par l'appelant (joueur -> nombre de titres avec ce club).
    [Serializable] public class ClubLegendEntry { public string playerId,name;public int seasons,apps,goals,assists,cleanSheets,titles;public float score;public bool hallOfFame; }
    public static class ClubLegends
    {
        public const float AppearanceWeight=1f,GoalWeight=3f,AssistWeight=2f,CleanSheetWeight=1.5f,SeasonWeight=5f,TitleWeight=12f;
        public const float HallOfFameScore=400f;    // score d'entrée au temple de la renommée
        public static float Score(ClubLegendEntry l)=>l.apps*AppearanceWeight+l.goals*GoalWeight+l.assists*AssistWeight+l.cleanSheets*CleanSheetWeight+l.seasons*SeasonWeight+l.titles*TitleWeight;
        // lines : toutes les lignes (tous clubs) ; club : identifiant du club ; titles : titres par joueur avec ce club (peut être null).
        public static List<ClubLegendEntry> Compute(IEnumerable<PlayerStatLine> lines,string club,IDictionary<string,int> titles=null,int top=10)
        {
            var byPlayer=(lines??Enumerable.Empty<PlayerStatLine>()).Where(l=>l!=null&&l.club==club&&l.apps>0).GroupBy(l=>l.id);
            var result=new List<ClubLegendEntry>();
            foreach(var g in byPlayer){
                var legend=new ClubLegendEntry{playerId=g.Key,name=g.Last().name,seasons=g.Select(l=>l.season).Distinct().Count(),apps=g.Sum(l=>l.apps),goals=g.Sum(l=>l.goals),
                    assists=g.Sum(l=>l.assists),cleanSheets=g.Where(l=>l.group=="GK").Sum(l=>l.cleanSheets)};
                if(titles!=null&&titles.TryGetValue(g.Key,out var t))legend.titles=Math.Max(0,t);
                legend.score=Score(legend);legend.hallOfFame=legend.score>=HallOfFameScore;result.Add(legend);
            }
            return result.OrderByDescending(l=>l.score).ThenBy(l=>l.playerId,StringComparer.Ordinal).Take(Math.Max(0,top)).ToList();
        }
    }
}
