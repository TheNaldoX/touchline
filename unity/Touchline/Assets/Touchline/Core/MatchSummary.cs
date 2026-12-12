using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Fiche de résumé d'un match du club dirigé (bureau et calendrier). Le côté 0 est toujours le club dirigé.
    [Serializable] public class MatchSummary
    {
        public int day,goalsFor,goalsAgainst,shotsFor,shotsAgainst,onTargetFor,onTargetAgainst,possessionFor,minutesPlayed;
        public string league,opponent,motm,motmName;
        public bool home;
        public float xgFor,xgAgainst,motmRating;
        public List<string> scorers=new List<string>(),opponentScorers=new List<string>();
        public string Result=>FormGuide.Letter(true,goalsFor,goalsAgainst);
    }

    public static class MatchSummaries
    {
        // Nombre maximal de fiches conservées dans la sauvegarde.
        public const int Keep=40;
        public static MatchSummary Build(MatchState m,Func<string,string> nameOf,Func<string,string> groupOf,int day,string league)
        {
            var s=new MatchSummary{day=day,league=league,opponent=m.away,home=m.venueSide!=1,goalsFor=m.score[0],goalsAgainst=m.score[1],
                shotsFor=m.shots[0],shotsAgainst=m.shots[1],xgFor=m.metrics[0].xg,xgAgainst=m.metrics[1].xg,onTargetFor=m.metrics[0].shotsOnTarget,onTargetAgainst=m.metrics[1].shotsOnTarget};
            float poss=m.metrics[0].possessionSeconds+m.metrics[1].possessionSeconds;
            s.possessionFor=poss>0?(int)Math.Round(100f*m.metrics[0].possessionSeconds/poss):50;
            s.minutesPlayed=Math.Min(90,(int)Math.Round(m.clock/m.SecondsPerMinute));
            foreach(var e in m.events.Where(e=>e.kind=="goal"&&!string.IsNullOrEmpty(e.player)).OrderBy(e=>e.time)){
                bool own=e.text!=null&&e.text.Contains("propre but");
                // e.side = camp qui marque ; en cas de contre son camp, le buteur est dans l'autre camp.
                var label=nameOf(e.player)+" "+Math.Max(1,m.MinuteAt(e.time))+"'"+(own?" (c.s.c.)":"");
                (e.side==0?s.scorers:s.opponentScorers).Add(label);
            }
            var lines=PlayerStats.FromMatch(m.used,m.events,0,m.HalfDuration*2f,s.goalsFor,s.goalsAgainst,groupOf).Where(l=>l.minutes>0).ToList();
            var best=lines.OrderByDescending(l=>l.rating).ThenBy(l=>l.id,StringComparer.Ordinal).FirstOrDefault();
            if(best!=null){s.motm=best.id;s.motmName=nameOf(best.id);s.motmRating=best.rating;}
            return s;
        }
        public static void Add(List<MatchSummary> all,MatchSummary s)
        {
            all.Add(s);
            while(all.Count>Keep)all.RemoveAt(0);
        }
    }

    public partial class Career
    {
        public List<MatchSummary> matchSummaries=new List<MatchSummary>();   // absent des anciennes sauvegardes : recréé vide
        void AddMatchSummary(Database db)
        {
            matchSummaries??=new List<MatchSummary>();
            var f=world?.fixtures.FirstOrDefault(x=>x.id==world.activeFixture);
            var s=MatchSummaries.Build(match,id=>db.Find(id)?.name??id,id=>PlayerStats.Group(db.Find(id)?.position),life.day,f==null?"friendly":f.league);
            MatchSummaries.Add(matchSummaries,s);
        }
        // Fiche d'un match du club dirigé (même jour, même adversaire) ; null pour les matchs sans fiche (anciennes sauvegardes, autres clubs).
        public MatchSummary SummaryFor(Fixture f)
        {
            if(f==null||!f.played||matchSummaries==null)return null;
            string opponent=f.home==club?f.away:f.away==club?f.home:null;
            return opponent==null?null:matchSummaries.LastOrDefault(x=>x.day==f.day&&x.opponent==opponent);
        }
        public MatchSummary LastMatchSummary=>matchSummaries==null||matchSummaries.Count==0?null:matchSummaries[matchSummaries.Count-1];
    }
}
