using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    public sealed class ScoutFilter
    {
        public string group="";                // "" = tous les postes, sinon GK, DF, MF, FW
        public int maxAge;                     // 0 = sans limite
        public long maxValue;                  // valeur marchande maximale, 0 = sans limite
        public int minMinutes=PlayerAnalytics.MinMinutesForPercentile;
        public string sort="gap";              // gap (rendement contre prix), rating (note ajustée), goals, keyPasses, tackles
    }
    public sealed class ScoutRow
    {
        public PlayerRates rates;public string club,league;public int age;public long value;
        public float adjusted,ratingPct,valuePct,gap;public bool estimated;
    }

    public static class RecruitmentAnalytics
    {
        public const float ReferenceNote=6f;                 // note neutre d'un match (PlayerStats.BaseRating)
        public const float MinLevelRatio=.7f,MaxLevelRatio=1.3f;   // bornes de l'ajustement au niveau du championnat
        public const int MaxRows=30;
        // Ajuste la note moyenne au niveau du championnat : l'écart à 6 est multiplié par (niveau du championnat du joueur / niveau du nôtre), borné.
        public static float AdjustedRating(float note,float ownLevel,float leagueLevel)
        {
            if(note<=0)return 0;float ratio=ownLevel>0&&leagueLevel>0?leagueLevel/ownLevel:1f;ratio=Math.Max(MinLevelRatio,Math.Min(MaxLevelRatio,ratio));
            return ReferenceNote+(note-ReferenceNote)*ratio;
        }
        // Niveau d'un championnat : moyenne des notes (0-100) de ses joueurs dans la base.
        public static Dictionary<string,float> LeagueLevels(Database db)
        {
            var leagueOf=db.clubs.ToDictionary(c=>c.id,c=>c.league);var sum=new Dictionary<string,double>();var n=new Dictionary<string,int>();
            foreach(var p in db.players){if(p.team==null||!leagueOf.TryGetValue(p.team,out var l)||l==null)continue;sum.TryGetValue(l,out double s);sum[l]=s+p.rating;n.TryGetValue(l,out int k);n[l]=k+1;}
            return sum.ToDictionary(kv=>kv.Key,kv=>(float)(kv.Value/n[kv.Key]));
        }
    }

    public partial class Career
    {
        // Classement data des joueurs des autres clubs : note ajustée au niveau du championnat, rapport rendement / prix, filtres par métriques.
        // Lignes des autres clubs estimées à partir des scores : signalé à l'écran (`estimated`).
        public List<ScoutRow> BuildScoutBoard(Database db,ScoutFilter f)
        {
            var result=new List<ScoutRow>();if(world==null||db==null)return result;f??=new ScoutFilter();
            var levels=RecruitmentAnalytics.LeagueLevels(db);var clubLeague=db.clubs.ToDictionary(c=>c.id,c=>c.league);
            float own=clubLeague.TryGetValue(club,out var ol)&&ol!=null&&levels.TryGetValue(ol,out var lv)?lv:0f;
            var pool=new List<ScoutRow>();
            foreach(var l in SeasonStatLines(db)){
                if(l.club==club||l.minutes<Math.Max(1,f.minMinutes))continue;var p=db.Find(l.id);if(p==null||p.team==club)continue;
                clubLeague.TryGetValue(l.club,out var league);float level=league!=null&&levels.TryGetValue(league,out var x)?x:0f;
                var rates=PlayerAnalytics.Rates(l);
                pool.Add(new ScoutRow{rates=rates,club=l.club,league=league,age=p.age,value=p.value,estimated=l.estimated,adjusted=RecruitmentAnalytics.AdjustedRating(rates.rating,own,level)});
            }
            foreach(var g in pool.GroupBy(r=>r.rates.group)){
                var notes=g.Select(r=>r.adjusted).ToList();var values=g.Select(r=>(float)r.value).ToList();
                foreach(var r in g){r.ratingPct=PlayerAnalytics.Percentile(r.adjusted,notes);r.valuePct=PlayerAnalytics.Percentile(r.value,values);r.gap=r.ratingPct-r.valuePct;}
            }
            var q=pool.Where(r=>(f.group==""||r.rates.group==f.group)&&(f.maxAge<=0||r.age<=f.maxAge)&&(f.maxValue<=0||r.value<=f.maxValue));
            result=q.OrderByDescending(r=>RecruitmentSort(r,f.sort)).ThenBy(r=>r.rates.id,StringComparer.Ordinal).Take(RecruitmentAnalytics.MaxRows).ToList();
            return result;
        }
        static float RecruitmentSort(ScoutRow r,string sort)=>sort=="rating"?r.adjusted:sort=="goals"?r.rates.goals:sort=="keyPasses"?r.rates.keyPasses:sort=="tackles"?r.rates.tackles:r.gap;
    }
}
