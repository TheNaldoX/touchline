using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Trophées individuels de fin de saison (noms génériques, sans marque ni récompense réelle). Pur calcul sur des lignes de statistiques.
    public enum AwardKind { TopScorer, TopAssister, PlayerOfTheSeason, YoungPlayer, BestKeeper }
    [Serializable] public class SeasonHonourPick { public AwardKind kind;public string playerId,name,club;public float value;public string Title=>SeasonAwards.Title(kind); }
    public static class SeasonAwards
    {
        public const int MinimumAppearances=10;     // matchs pour être éligible aux trophées de note
        public const int YoungMaxAge=21;            // âge maximal du « meilleur jeune »
        public static string Title(AwardKind kind)=>kind switch{
            AwardKind.TopScorer=>"Meilleur buteur",AwardKind.TopAssister=>"Meilleur passeur",AwardKind.PlayerOfTheSeason=>"Joueur de la saison",
            AwardKind.YoungPlayer=>"Meilleur jeune",AwardKind.BestKeeper=>"Meilleur gardien",_=>kind.ToString()};
        // lines : lignes de la saison (un joueur par ligne) ; ageOf : âge du joueur, ou -1 s'il est inconnu. Égalités : moins de minutes, puis identifiant.
        public static List<SeasonHonourPick> Compute(IEnumerable<PlayerStatLine> lines,Func<string,int> ageOf)
        {
            var all=(lines??Enumerable.Empty<PlayerStatLine>()).Where(l=>l!=null&&l.apps>0).ToList();var result=new List<SeasonHonourPick>();
            SeasonHonourPick Pick(AwardKind kind,IEnumerable<PlayerStatLine> pool,Func<PlayerStatLine,float> score)
            {
                var best=pool.Where(l=>score(l)>0).OrderByDescending(score).ThenBy(l=>l.minutes).ThenBy(l=>l.id,StringComparer.Ordinal).FirstOrDefault();
                return best==null?null:new SeasonHonourPick{kind=kind,playerId=best.id,name=best.name,club=best.club,value=score(best)};
            }
            var eligible=all.Where(l=>l.apps>=MinimumAppearances).ToList();
            void Add(SeasonHonourPick a){if(a!=null)result.Add(a);}
            Add(Pick(AwardKind.TopScorer,all,l=>l.goals));
            Add(Pick(AwardKind.TopAssister,all,l=>l.assists));
            Add(Pick(AwardKind.PlayerOfTheSeason,eligible,l=>l.Rating));
            Add(Pick(AwardKind.YoungPlayer,eligible.Where(l=>{int age=ageOf?.Invoke(l.id)??-1;return age>=0&&age<=YoungMaxAge;}),l=>l.Rating));
            Add(Pick(AwardKind.BestKeeper,eligible.Where(l=>l.group=="GK"),l=>l.cleanSheets*1f+l.saves*.01f));
            return result;
        }
    }
}
