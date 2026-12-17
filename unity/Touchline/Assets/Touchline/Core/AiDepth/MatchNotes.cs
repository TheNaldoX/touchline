using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Touchline.Core
{
    // Notes de match par joueur : journal des matchs du club géré (saison en cours et précédente) et agrégats par compétition pour tous les joueurs.
    // Stockage compact (une chaîne par ligne, dans AiDepthState) : le championnat n'est pas stocké en agrégat, il se déduit du total de la saison
    // (PlayerStatLine) moins les autres compétitions ; les matchs de sélection (NationalComp) ne comptent pas dans les saisons de club.
    public sealed class MatchNote { public string id,comp,opponent;public int season,day,minutes,goals,assists;public float rating; }
    public sealed class CompRow { public int season;public string comp;public int apps,minutes,goals,assists;public float ratingSum;public float Rating=>apps>0?ratingSum/apps:0; }

    public static class MatchNoteCodec
    {
        static readonly CultureInfo Inv=CultureInfo.InvariantCulture;
        // Journal : id|saison|jour|compétition|adversaire|minutes|note x10|buts|passes
        public static string WriteLog(MatchNote n)=>string.Join("|",new[]{n.id,n.season.ToString(Inv),n.day.ToString(Inv),n.comp,n.opponent,n.minutes.ToString(Inv),((int)Math.Round(n.rating*10)).ToString(Inv),n.goals.ToString(Inv),n.assists.ToString(Inv)});
        public static MatchNote ReadLog(string row)
        {
            var f=row.Split('|');if(f.Length<9)return null;
            return new MatchNote{id=f[0],season=int.Parse(f[1],Inv),day=int.Parse(f[2],Inv),comp=f[3],opponent=f[4],minutes=int.Parse(f[5],Inv),rating=int.Parse(f[6],Inv)/10f,goals=int.Parse(f[7],Inv),assists=int.Parse(f[8],Inv)};
        }
        // Saison en cours : id|compétition|matchs|minutes|buts|passes|somme des notes x100
        public static string Write(string id,string comp,CompRow r)=>string.Join("|",new[]{id,comp,r.apps.ToString(Inv),r.minutes.ToString(Inv),r.goals.ToString(Inv),r.assists.ToString(Inv),((int)Math.Round(r.ratingSum*100)).ToString(Inv)});
        public static CompRow Read(string row,int season,out string id)
        {
            id=null;var f=row.Split('|');if(f.Length<7)return null;id=f[0];
            return new CompRow{season=season,comp=f[1],apps=int.Parse(f[2],Inv),minutes=int.Parse(f[3],Inv),goals=int.Parse(f[4],Inv),assists=int.Parse(f[5],Inv),ratingSum=int.Parse(f[6],Inv)/100f};
        }
        // Archive : saison|id|compétition|matchs|minutes|buts|passes|note moyenne x10
        public static string WriteArchive(int season,string id,CompRow r)=>string.Join("|",new[]{season.ToString(Inv),id,r.comp,r.apps.ToString(Inv),r.minutes.ToString(Inv),r.goals.ToString(Inv),r.assists.ToString(Inv),((int)Math.Round(r.Rating*10)).ToString(Inv)});
        public static CompRow ReadArchive(string row,out string id)
        {
            id=null;var f=row.Split('|');if(f.Length<8)return null;id=f[1];int apps=int.Parse(f[3],Inv);
            return new CompRow{season=int.Parse(f[0],Inv),comp=f[2],apps=apps,minutes=int.Parse(f[4],Inv),goals=int.Parse(f[5],Inv),assists=int.Parse(f[6],Inv),ratingSum=int.Parse(f[7],Inv)/10f*apps};
        }
    }

    public partial class Career
    {
        public const string LeagueComp="L",NationalComp="nat";   // "L" : championnat (déduit) ; "nat" : sélection
        public const int NoteLogSeasonsKept=2,NoteArchiveMinApps=2,NoteFormMatches=10;
        [NonSerialized] Dictionary<string,int> noteIndex;   // id|compétition -> position dans noteRows

        // Compétition d'un match : null pour un amical (pas de note), "L" pour un championnat, sinon l'identifiant de la coupe.
        string NoteComp(Fixture f)=>f==null||f.league=="friendly"||world==null?null:IsLeagueCompetition(f.league)?LeagueComp:f.league;
        public bool IsLeagueCompetitionId(string id)=>world!=null&&IsLeagueCompetition(id);
        Dictionary<string,int> NoteIndex()
        {
            if(noteIndex!=null)return noteIndex;
            var rows=AiDepth().noteRows;noteIndex=new Dictionary<string,int>(StringComparer.Ordinal);
            for(int i=0;i<rows.Count;i++){var r=MatchNoteCodec.Read(rows[i],world.year,out var id);if(r!=null)noteIndex[id+"|"+r.comp]=i;}
            return noteIndex;
        }
        // Ajoute le match d'un joueur à l'agrégat de sa compétition (hors championnat : déduit des totaux de saison).
        void NoteAggregate(string comp,PlayerMatchLine m)
        {
            if(comp==null||comp==LeagueComp||world==null||m==null)return;
            var rows=AiDepth().noteRows;var index=NoteIndex();string key=m.id+"|"+comp;CompRow r;
            if(index.TryGetValue(key,out int at))r=MatchNoteCodec.Read(rows[at],world.year,out _);
            else{r=new CompRow{season=world.year,comp=comp};at=-1;}
            r.apps++;r.minutes+=m.minutes;r.goals+=m.goals;r.assists+=m.assists;r.ratingSum+=m.rating;
            string text=MatchNoteCodec.Write(m.id,comp,r);
            if(at>=0)rows[at]=text;else{index[key]=rows.Count;rows.Add(text);}
        }
        // Journal du club géré : un match d'un de ses joueurs (championnat, coupes, Europe, sélection).
        void NoteLog(Fixture f,string comp,string opponent,PlayerMatchLine m)
        {
            if(world==null||m==null)return;
            AiDepth().matchNotes.Add(MatchNoteCodec.WriteLog(new MatchNote{id=m.id,season=world.year,day=f?.day??life.day,comp=f?.league??comp,opponent=opponent??"",minutes=m.minutes,rating=m.rating,goals=m.goals,assists=m.assists}));
        }
        void NoteManagedMatch(Fixture f,string opponent,IEnumerable<PlayerMatchLine> lines)
        {
            string comp=NoteComp(f);if(comp==null||lines==null)return;
            foreach(var m in lines){NoteAggregate(comp,m);NoteLog(f,comp,opponent,m);}
        }
        // Match de sélection du club géré (le côté 0 est toujours votre sélection) : journal et agrégat « nat », sans toucher aux saisons de club.
        void NoteNationalMatch(Database db,NationalFixture f,IEnumerable<PlayerMatchLine> lines)
        {
            if(world==null||lines==null)return;string opponent=f.home==Nat.managed?f.away:f.home;
            foreach(var m in lines){NoteAggregate(NationalComp,m);AiDepth().matchNotes.Add(MatchNoteCodec.WriteLog(new MatchNote{id=m.id,season=world.year,day=f.day,comp=NationalComp,opponent=opponent,minutes=m.minutes,rating=m.rating,goals=m.goals,assists=m.assists}));}
        }
        List<PlayerMatchLine> NationalLines(Database db,MatchState state,int goalsFor,int goalsAgainst)=>PlayerStats.FromMatch(state.used,state.events,0,state.HalfDuration*2f,goalsFor,goalsAgainst,id=>PlayerStats.Group(db.Find(id)?.position));

        // ---- lectures ----
        // Notes du joueur dans le journal (saison en cours et précédente), de la plus récente à la plus ancienne ; vide pour un joueur d'un autre club.
        public List<MatchNote> PlayerMatchNotes(string id)
        {
            var list=new List<MatchNote>();if(world?.aiDepth==null)return list;string prefix=id+"|";
            foreach(var row in world.aiDepth.matchNotes){if(!row.StartsWith(prefix,StringComparison.Ordinal))continue;var n=MatchNoteCodec.ReadLog(row);if(n!=null)list.Add(n);}
            return list.OrderByDescending(n=>n.day).ThenBy(n=>n.comp,StringComparer.Ordinal).ToList();
        }
        public MatchNote LastNote(string id)=>PlayerMatchNotes(id).FirstOrDefault();
        // Moyenne des notes du journal pour une compétition (null = toutes) : (matchs, moyenne).
        public static (int apps,float average) NoteAverage(IEnumerable<MatchNote> notes,string comp=null)
        {
            var list=notes.Where(n=>comp==null||n.comp==comp).ToList();return (list.Count,list.Count==0?0:list.Average(n=>n.rating));
        }
        // Tableau « compétition par saison » : championnat déduit du total de la saison, autres compétitions lues dans les agrégats, sélection à part.
        public List<CompRow> PlayerCompetitionTable(string id)
        {
            var result=new List<CompRow>();if(world==null)return result;
            var side=new List<CompRow>();
            foreach(var row in AiDepth().noteRows){if(!row.StartsWith(id+"|",StringComparison.Ordinal))continue;var r=MatchNoteCodec.Read(row,world.year,out _);if(r!=null)side.Add(r);}
            foreach(var row in AiDepth().noteArchive){if(!row.Contains("|"+id+"|"))continue;var r=MatchNoteCodec.ReadArchive(row,out var who);if(r!=null&&who==id)side.Add(r);}
            foreach(var group in AnyPlayerStatHistory(id).GroupBy(l=>l.season)){
                var total=new CompRow{season=group.Key,comp=LeagueComp,apps=group.Sum(l=>l.apps),minutes=group.Sum(l=>l.minutes),goals=group.Sum(l=>l.goals),assists=group.Sum(l=>l.assists),ratingSum=group.Sum(l=>l.ratingSum)};
                foreach(var o in side.Where(r=>r.season==group.Key&&r.comp!=NationalComp)){total.apps-=o.apps;total.minutes-=o.minutes;total.goals-=o.goals;total.assists-=o.assists;total.ratingSum-=o.ratingSum;}
                if(total.apps>0)result.Add(new CompRow{season=total.season,comp=LeagueComp,apps=total.apps,minutes=Math.Max(0,total.minutes),goals=Math.Max(0,total.goals),assists=Math.Max(0,total.assists),ratingSum=Math.Max(0,total.ratingSum)});
            }
            result.AddRange(side.Where(r=>r.apps>0));
            return result.OrderByDescending(r=>r.season).ThenBy(r=>r.comp==LeagueComp?0:r.comp==NationalComp?2:1).ThenBy(r=>r.comp,StringComparer.Ordinal).ToList();
        }
        // Total par compétition sur toutes les saisons.
        public static List<CompRow> CompetitionTotals(IEnumerable<CompRow> rows)=>rows.GroupBy(r=>r.comp).Select(g=>new CompRow{comp=g.Key,apps=g.Sum(r=>r.apps),minutes=g.Sum(r=>r.minutes),goals=g.Sum(r=>r.goals),assists=g.Sum(r=>r.assists),ratingSum=g.Sum(r=>r.ratingSum)})
            .OrderBy(r=>r.comp==LeagueComp?0:r.comp==NationalComp?2:1).ThenBy(r=>r.comp,StringComparer.Ordinal).ToList();

        // ---- fin de saison : archive des agrégats, journal limité aux dernières saisons ----
        void NotesSeasonEnd()
        {
            if(world==null)return;var d=AiDepth();
            var managed=new HashSet<string>(StringComparer.Ordinal);foreach(var l in playerStats??new List<PlayerStatLine>())if(l.season==world.year)managed.Add(l.id);
            foreach(var row in d.noteRows){var r=MatchNoteCodec.Read(row,world.year,out var id);if(r!=null&&(r.apps>=NoteArchiveMinApps||r.goals>0||managed.Contains(id)))d.noteArchive.Add(MatchNoteCodec.WriteArchive(world.year,id,r));}
            d.noteRows=new List<string>();noteIndex=null;
            d.noteArchive.RemoveAll(r=>{int bar=r.IndexOf('|');return bar>0&&int.TryParse(r.Substring(0,bar),out int s)&&s<=world.year-AiStatsArchiveSeasons;});
            d.matchNotes.RemoveAll(r=>{var f=r.Split('|');return f.Length>2&&int.TryParse(f[1],out int s)&&s<=world.year-NoteLogSeasonsKept;});
        }
    }
}
