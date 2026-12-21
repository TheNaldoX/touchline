using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Touchline.Core
{
    // Tendances de saison, projection de fin de saison et export. Fonctions pures et bornées, sans aléatoire ; formules : docs/CENTRE_DONNEES.md.
    public sealed class TrendSeries
    {
        public float[] points=new float[1],expected=new float[1],goalDiff=new float[1],xgDiff=new float[1];   // cumuls, indice 0 = avant le premier match
        public int matches;
    }
    public sealed class SeasonProjection
    {
        public bool available;                       // faux sans match de championnat joué
        public int played,remaining,points;
        public float ppg,xPpg,rate,projected,low,high,sd;
        public bool usesExpected;                    // vrai si le rythme mélange points réels et attendus (assez de matchs analysés)
        public int targetRank;                       // objectif du conseil (0 si aucun)
        public float targetPace;                     // total de points au rythme actuel du club classé à l'objectif (-1 si inconnu)
        public int rank;
    }
    public sealed class HomeAwaySplit { public int matches,points;public float xgF,xgA,xPoints; public float Ppg=>matches>0?(float)points/matches:0; public float XPpg=>matches>0?xPoints/matches:0; }

    public static class SeasonTrends
    {
        public const int MinMatchesForBlend=5;      // sous ce seuil, le rythme est le seul rythme réel
        public const float DefaultPointsSd=1.2f;    // écart-type des points par match quand l'échantillon est trop court (valeur usuelle d'un championnat)
        public const float IntervalZ=1.28f;         // 80 % de l'intervalle d'une loi normale
        public const int MinMatchesForSd=8;

        public static TrendSeries Cumulative(IList<DataMatchRecord> chronological)
        {
            int n=chronological?.Count??0;var t=new TrendSeries{matches=n,points=new float[n+1],expected=new float[n+1],goalDiff=new float[n+1],xgDiff=new float[n+1]};
            for(int i=0;i<n;i++){
                var r=chronological[i];
                t.points[i+1]=t.points[i]+r.Points;t.expected[i+1]=t.expected[i]+TeamAnalytics.ExpectedPoints(r.xgF,r.xgA);
                t.goalDiff[i+1]=t.goalDiff[i]+(r.gf-r.ga);t.xgDiff[i+1]=t.xgDiff[i]+(r.xgF-r.xgA);
            }
            return t;
        }
        public static HomeAwaySplit Split(IEnumerable<DataMatchRecord> records,bool home)
        {
            var s=new HomeAwaySplit();
            foreach(var r in records.Where(r=>r.home==home)){s.matches++;s.points+=r.Points;s.xgF+=r.xgF;s.xgA+=r.xgA;s.xPoints+=TeamAnalytics.ExpectedPoints(r.xgF,r.xgA);}
            return s;
        }
        // Écart-type des points par match (formule d'échantillon) ; valeur par défaut si trop peu de matchs.
        public static float PointsSd(IList<DataMatchRecord> records)
        {
            if(records==null||records.Count<MinMatchesForSd)return DefaultPointsSd;
            float mean=(float)records.Average(r=>r.Points);double v=records.Sum(r=>(r.Points-mean)*(r.Points-mean))/(records.Count-1);
            return Math.Max(.3f,(float)Math.Sqrt(v));
        }
        // Projection : points actuels + rencontres restantes x rythme. Rythme = points par match réels, mélangés à parts égales avec les points attendus
        // par match quand au moins MinMatchesForBlend matchs de championnat ont été analysés. Intervalle 80 % : +- 1,28 x écart-type x racine(restants).
        public static SeasonProjection Project(int played,int points,int remaining,IList<DataMatchRecord> leagueRecords)
        {
            var p=new SeasonProjection{played=played,points=points,remaining=Math.Max(0,remaining),targetPace=-1};
            if(played<=0)return p;
            p.available=true;p.ppg=(float)points/played;
            int n=leagueRecords?.Count??0;
            if(n>=MinMatchesForBlend){p.xPpg=leagueRecords.Sum(r=>TeamAnalytics.ExpectedPoints(r.xgF,r.xgA))/n;p.rate=(p.ppg+p.xPpg)/2;p.usesExpected=true;}
            else p.rate=p.ppg;
            p.sd=PointsSd(leagueRecords);
            p.projected=points+p.remaining*p.rate;
            float spread=IntervalZ*p.sd*(float)Math.Sqrt(p.remaining);
            p.low=Math.Max(points,p.projected-spread);p.high=Math.Min(points+3f*p.remaining,p.projected+spread);
            return p;
        }

        // CSV : séparateur point-virgule, décimale virgule (ouverture directe dans un tableur en français). Une ligne par match.
        public static readonly string[] CsvColumns={"saison","jour","competition","adversaire","domicile","buts_pour","buts_contre","xg_pour","xg_contre","points","points_attendus","tirs_pour","tirs_contre","cadres_pour","cadres_contre","possession","passes_pour","passes_reussies_pour","progressives_pour","corners_pour","corners_contre","fautes_pour","fautes_contre"};
        static readonly NumberFormatInfo Comma=new NumberFormatInfo{NumberDecimalSeparator=","};
        static string Cell(string s)=>s!=null&&(s.IndexOf(';')>=0||s.IndexOf('"')>=0||s.IndexOf('\n')>=0)?"\""+s.Replace("\"","\"\"")+"\"":s??"";
        static string F(float v)=>v.ToString("0.00",Comma);
        public static string MatchesCsv(IEnumerable<DataMatchRecord> records,Func<string,string> clubName,Func<string,string> competitionName)
        {
            var sb=new StringBuilder();sb.Append(string.Join(";",CsvColumns)).Append('\n');
            foreach(var r in records??Enumerable.Empty<DataMatchRecord>()){
                sb.Append(string.Join(";",new[]{r.season.ToString(),r.day.ToString(),Cell(competitionName?.Invoke(r.comp)??r.comp),Cell(clubName?.Invoke(r.opponent)??r.opponent),r.home?"oui":"non",
                    r.gf.ToString(),r.ga.ToString(),F(r.xgF),F(r.xgA),r.Points.ToString(),F(TeamAnalytics.ExpectedPoints(r.xgF,r.xgA)),r.shotsF.ToString(),r.shotsA.ToString(),r.sotF.ToString(),r.sotA.ToString(),r.possF.ToString(),
                    r.passesF.ToString(),r.okF.ToString(),r.progressiveF.ToString(),r.cornersF.ToString(),r.cornersA.ToString(),r.foulsF.ToString(),r.foulsA.ToString()})).Append('\n');
            }
            return sb.ToString();
        }
    }

    public partial class Career
    {
        // Projection de fin de saison en championnat pour le club dirigé, avec comparaison à l'objectif du conseil (lecture seule : ne crée rien).
        public SeasonProjection BuildSeasonProjection()
        {
            var empty=new SeasonProjection{targetPace=-1};
            if(world==null)return empty;
            var division=world.divisions.FirstOrDefault(d=>d.clubs.Contains(club));if(division==null)return empty;
            var table=Table(division.id);var own=table.FirstOrDefault(t=>t.club==club);if(own==null)return empty;
            int remaining=world.fixtures.Count(f=>f.league==division.id&&!f.played&&!f.knockout&&(f.home==club||f.away==club));
            var records=TeamAnalytics.Filter(DataState().matches,world.year,"L",0,IsLeagueCompetitionId);
            var p=SeasonTrends.Project(own.played,own.points,remaining,records);p.rank=table.IndexOf(own)+1;
            var objective=world.boardObjectives?.LastOrDefault(o=>o.club==club&&o.season==world.year&&o.division==division.id);
            if(objective!=null&&objective.targetRank>0&&objective.targetRank<=table.Count){
                p.targetRank=objective.targetRank;var at=table[objective.targetRank-1];
                if(at.played>0)p.targetPace=(float)at.points/at.played*(at.played+remaining);
            }
            return p;
        }
    }
}
