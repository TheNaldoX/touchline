using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    public sealed class XgCurve { public float[] us=new float[Minutes+1],them=new float[Minutes+1];public const int Minutes=90; }
    public sealed class CompareRow { public string label,help;public float match,season;public bool lowerIsBetter,hasSeason;public int decimals=1;
        public float Delta=>match-season;public bool Better=>hasSeason&&(lowerIsBetter?match<season:match>season); }
    public sealed class MeetingRow { public int season,day,gf,ga;public bool home;public string comp;public bool hasXg;public float xgF,xgA;public string Result=>FormGuide.Letter(true,gf,ga); }
    public sealed class HeadToHead
    {
        public string opponent;public List<MeetingRow> meetings=new List<MeetingRow>();
        public int Won=>meetings.Count(m=>m.gf>m.ga);
        public int Drawn=>meetings.Count(m=>m.gf==m.ga);
        public int Lost=>meetings.Count(m=>m.gf<m.ga);
        public int GoalsFor=>meetings.Sum(m=>m.gf);
        public int GoalsAgainst=>meetings.Sum(m=>m.ga);
    }

    public static class MatchReports
    {
        public const int MaxMeetingsShown=5;
        public const float BigChanceXg=.3f;      // xG d'une grosse occasion
        // Courbe d'xG cumulé par minute (0-90) pour chaque camp. Les tirs au-delà de la 90e minute comptent à la 90e.
        public static XgCurve Curve(IEnumerable<ShotRow> shots)
        {
            var c=new XgCurve();var us=new float[XgCurve.Minutes+1];var them=new float[XgCurve.Minutes+1];
            foreach(var s in shots??Enumerable.Empty<ShotRow>()){int m=Math.Max(0,Math.Min(XgCurve.Minutes,s.minute));(s.side==0?us:them)[m]+=s.xg;}
            float a=0,b=0;for(int m=0;m<=XgCurve.Minutes;m++){a+=us[m];b+=them[m];c.us[m]=a;c.them[m]=b;}
            return c;
        }
        // Moments clés : buts et grosses occasions (xG >= 0,3), du début à la fin.
        public static List<ShotRow> KeyMoments(IEnumerable<ShotRow> shots)=>(shots??Enumerable.Empty<ShotRow>()).Where(s=>s.outcome=='G'||s.xg>=BigChanceXg).OrderBy(s=>s.minute).ToList();

        // Match comparé à la moyenne de la saison (les autres matchs de la même saison). Sans autre match, `hasSeason` reste faux.
        public static List<CompareRow> Compare(DataMatchRecord r,IEnumerable<DataMatchRecord> seasonOthers)
        {
            var others=seasonOthers?.Where(x=>x!=null&&!ReferenceEquals(x,r)).ToList()??new List<DataMatchRecord>();var a=TeamAnalytics.Aggregate(others);var m=TeamAnalytics.Aggregate(new[]{r});bool has=others.Count>0;
            CompareRow Row(string label,float mv,float sv,string help,bool low=false,int dec=1)=>new CompareRow{label=label,match=mv,season=sv,hasSeason=has,lowerIsBetter=low,help=help,decimals=dec};
            var rows=new List<CompareRow>{
                Row("xG pour",r.xgF,has?a.xgF/a.matches:0,"Danger créé par l'équipe.",false,2),Row("xG contre",r.xgA,has?a.xgA/a.matches:0,"Danger concédé.",true,2),
                Row("Tirs",r.shotsF,has?a.shotsF:0,"Tirs de l'équipe."),Row("Possession (%)",r.possF,has?a.possession:0,"Part du temps de balle."),
                Row("Passes progressives",r.progressiveF,has?a.progressiveF:0,"Passes gagnant 10 m vers le but adverse."),Row("Récupérations hautes",r.highRecF,has?a.highRecF:0,"Ballons gagnés haut sur le terrain.")};
            if(m.hasPpdaF&&(!has||a.hasPpdaF))rows.Add(Row("PPDA (plus bas = plus de pressing)",m.ppdaF,has?a.ppdaF:0,"Passes adverses par action défensive dans leur zone.",true));
            if(m.hasTilt&&(!has||a.hasTilt))rows.Add(Row("Inclinaison du terrain (%)",m.tilt*100,has?a.tilt*100:0,"Part des passes dans le dernier tiers."));
            return rows;
        }
        // Confrontations passées avec un adversaire (championnat et coupes), de la plus récente à la plus ancienne ; xG ajoutés quand le Centre les a enregistrés.
        public static HeadToHead Meetings(IEnumerable<Fixture> played,IEnumerable<DataMatchRecord> records,string club,string opponent)
        {
            var h=new HeadToHead{opponent=opponent};
            var recs=records?.Where(r=>r.opponent==opponent).ToList()??new List<DataMatchRecord>();
            foreach(var f in (played??Enumerable.Empty<Fixture>()).Where(f=>f!=null&&f.played&&f.league!="friendly"&&(f.home==club&&f.away==opponent||f.away==club&&f.home==opponent)).GroupBy(f=>f.id).Select(g=>g.First()).OrderByDescending(f=>f.day)){
                bool home=f.home==club;var rec=recs.FirstOrDefault(r=>r.day==f.day);
                h.meetings.Add(new MeetingRow{day=f.day,comp=f.league,home=home,gf=home?f.hg:f.ag,ga=home?f.ag:f.hg,hasXg=rec!=null,xgF=rec?.xgF??0,xgA=rec?.xgA??0,season=rec?.season??0});
            }
            return h;
        }
    }

    public partial class Career
    {
        public HeadToHead HeadToHeadWith(string opponent)
        {
            if(world==null)return new HeadToHead{opponent=opponent};
            return MatchReports.Meetings((world.history??new List<Fixture>()).Concat(world.fixtures),DataState().matches,club,opponent);
        }
        // Notes de tous les joueurs du club dirigé pour un match (jour du calendrier), meilleures d'abord.
        public List<MatchNote> MatchDayNotes(int day,int season)
        {
            var list=new List<MatchNote>();if(world?.aiDepth==null)return list;
            foreach(var row in world.aiDepth.matchNotes){var n=MatchNoteCodec.ReadLog(row);if(n!=null&&n.day==day&&n.season==season&&n.comp!=NationalComp)list.Add(n);}
            return list.OrderByDescending(n=>n.rating).ThenBy(n=>n.id,StringComparer.Ordinal).ToList();
        }
    }
}
