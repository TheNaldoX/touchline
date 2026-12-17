using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Histoire du club gere : plus large victoire / defaite, affluence record, buteurs de tous les temps (depuis votre arrivee), classements saison par saison.
    [Serializable] public class ClubMatchRecord { public string opponent,competition;public int gf,ga,year;public bool home; }
    [Serializable] public class ClubScorer { public string player,name;public int goals,apps,firstYear,lastYear; }
    [Serializable] public class ClubSeasonRecord { public int year,rank,teams,points,won,draw,lost,gf,ga;public string league,cup; }
    [Serializable] public class ClubRecordBook
    {
        public string club;public ClubMatchRecord biggestWin,biggestDefeat;public int attendance;public string attendanceOpponent;public int attendanceYear;
        public List<ClubScorer> scorers=new List<ClubScorer>();public List<ClubSeasonRecord> seasons=new List<ClubSeasonRecord>();
    }
    [Serializable] public class ClubHistoryState { public List<ClubRecordBook> books=new List<ClubRecordBook>(); }

    public partial class Career
    {
        public const int MaxScorersKept=30;    // buteurs conserves par club (les meilleurs)

        public ClubRecordBook RecordBook(string id)
        {
            world.clubHistory??=new ClubHistoryState();var b=world.clubHistory.books.FirstOrDefault(x=>x.club==id);
            if(b==null){b=new ClubRecordBook{club=id};world.clubHistory.books.Add(b);}return b;
        }
        static int Margin(ClubMatchRecord r)=>r==null?int.MinValue:r.gf-r.ga;

        public void RecordClubMatch(Database db,Fixture f,List<PlayerMatchLine> lines)
        {
            if(f==null||f.league=="friendly"||string.IsNullOrEmpty(club)||f.home!=club&&f.away!=club)return;
            var b=RecordBook(club);bool home=f.home==club;int gf=home?f.hg:f.ag,ga=home?f.ag:f.hg;
            var rec=new ClubMatchRecord{opponent=home?f.away:f.home,competition=f.league,gf=gf,ga=ga,year=world.year,home=home};
            if(gf>ga&&gf-ga>Math.Max(0,Margin(b.biggestWin)))b.biggestWin=rec;
            if(ga>gf&&ga-gf>Math.Max(0,-Margin(b.biggestDefeat)))b.biggestDefeat=rec;
            int att=frontOffice?.lastAttendance??0;
            if(home&&att>b.attendance){b.attendance=att;b.attendanceOpponent=rec.opponent;b.attendanceYear=world.year;}
            if(lines!=null)foreach(var l in lines.Where(l=>db.Find(l.id)?.team==club)){
                var s=b.scorers.FirstOrDefault(x=>x.player==l.id);if(s==null){if(l.goals==0&&l.minutes<=0)continue;s=new ClubScorer{player=l.id,name=db.Find(l.id)?.name??l.id,firstYear=world.year};b.scorers.Add(s);}
                s.goals+=l.goals;s.apps++;s.lastYear=world.year;
            }
            if(b.scorers.Count>MaxScorersKept*2){var keep=b.scorers.OrderByDescending(x=>x.goals*2+x.apps).Take(MaxScorersKept).ToList();b.scorers=keep;}
        }

        // Appele au debut de NewSeason, avant la remise a plat des divisions : classement final du club gere.
        void RecordClubSeason(Database db)
        {
            if(string.IsNullOrEmpty(club)||world.managerStatus!="employed")return;var div=world.divisions.FirstOrDefault(x=>x.clubs.Contains(club));if(div==null)return;
            var table=Table(div.id);var own=table.FirstOrDefault(t=>t.club==club);if(own==null)return;var b=RecordBook(club);b.seasons.RemoveAll(s=>s.year==world.year);
            string cup=world.honours.Any(h=>h.year==world.year&&h.club==club&&h.competition.StartsWith("cup-"))?CompetitionName(db,world.honours.First(h=>h.year==world.year&&h.club==club&&h.competition.StartsWith("cup-")).competition):null;
            b.seasons.Add(new ClubSeasonRecord{year=world.year,league=div.id,rank=table.IndexOf(own)+1,teams=table.Count,points=own.points,won=own.won,draw=own.draw,lost=own.lost,gf=own.gf,ga=own.ga,cup=cup});
        }
        public List<ClubScorer> AllTimeScorers(string id,int n)=>RecordBook(id).scorers.OrderByDescending(s=>s.goals).ThenBy(s=>s.name,StringComparer.Ordinal).Take(n).ToList();
        public void RecordClubSeasonForTests(Database db)=>RecordClubSeason(db);
    }
}
