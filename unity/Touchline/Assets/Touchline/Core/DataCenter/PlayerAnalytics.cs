using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Rendement d'un joueur ramené à 90 minutes. Fonctions pures et bornées ; formules : docs/CENTRE_DONNEES.md.
    public sealed class PlayerRates
    {
        public string id,name,group;public int apps,minutes;public bool estimated;
        public float goals,assists,keyPasses,tackles,saves,cleanSheets,rating;   // par 90 min (cleanSheets : part des matchs, 0-1) ; rating : note moyenne
        public float xg,xa,progressive,passes;public bool measured;               // mesurés par le moteur (club dirigé seulement), par 90 min
    }
    public sealed class MetricDef { public string key,label,help;public bool measuredOnly; }

    public static class PlayerAnalytics
    {
        public const int MinMinutesForPercentile=450;   // 5 matchs complets : en dessous, les moyennes par 90 min ne sont pas comparées
        public const float RegularVery=.6f,RegularNormal=.9f;   // écart-type des notes : sous .6 très régulier, sous .9 régulier
        public const int LoadWindowDays=28,LoadHeavyMinutes=540,LoadLightMinutes=180;   // 28 jours : au-dessus de 540 min (6 matchs) charge lourde, sous 180 légère
        public const int MinRatingsForSpread=4,SimilarCount=5;
        public const float ValueGapGood=20f;             // écart de percentiles rendement - prix à partir duquel le joueur est signalé

        public static float Per90(float count,int minutes)=>minutes>0?count*90f/minutes:0f;

        public static PlayerRates Rates(PlayerStatLine l,float xg=0,float xa=0,DataPlayerSeason d=null)
        {
            var r=new PlayerRates{id=l.id,name=l.name,group=l.group,apps=l.apps,minutes=l.minutes,estimated=l.estimated,rating=l.apps>0?l.Rating:0,
                goals=Per90(l.goals,l.minutes),assists=Per90(l.assists,l.minutes),keyPasses=Per90(l.keyPasses,l.minutes),tackles=Per90(l.tackles,l.minutes),saves=Per90(l.saves,l.minutes),
                cleanSheets=l.apps>0?(float)l.cleanSheets/l.apps:0};
            if(d!=null&&d.matches>0&&!l.estimated){r.measured=true;r.xg=Per90(xg,l.minutes);r.xa=Per90(xa,l.minutes);r.progressive=Per90(d.progressive,l.minutes);r.passes=Per90(d.passes,l.minutes);}
            return r;
        }
        static readonly MetricDef Goals=new MetricDef{key="goals",label="Buts / 90",help="Buts marqués par 90 minutes jouées."};
        static readonly MetricDef Assists=new MetricDef{key="assists",label="Passes décisives / 90",help="Passes menant à un but, par 90 minutes."};
        static readonly MetricDef KeyPasses=new MetricDef{key="keyPasses",label="Passes clés / 90",help="Passes menant à un tir (buts compris), par 90 minutes."};
        static readonly MetricDef Tackles=new MetricDef{key="tackles",label="Tacles et interceptions / 90",help="Duels défensifs gagnés, par 90 minutes."};
        static readonly MetricDef Saves=new MetricDef{key="saves",label="Arrêts / 90",help="Arrêts du gardien par 90 minutes."};
        static readonly MetricDef CleanSheets=new MetricDef{key="cleanSheets",label="Matchs sans but encaissé",help="Part des matchs joués sans encaisser."};
        static readonly MetricDef Rating=new MetricDef{key="rating",label="Note moyenne",help="Note de match Touchline (0-10), moyenne de la saison."};
        static readonly MetricDef Xg=new MetricDef{key="xg",label="xG / 90",help="Qualité des tirs pris, par 90 minutes (moteur, club dirigé).",measuredOnly=true};
        static readonly MetricDef Xa=new MetricDef{key="xa",label="xA / 90",help="Qualité des tirs créés pour les partenaires, par 90 minutes (moteur, club dirigé).",measuredOnly=true};
        static readonly MetricDef Progressive=new MetricDef{key="progressive",label="Passes progressives / 90",help="Passes réussies gagnant 10 m ou plus vers le but adverse.",measuredOnly=true};
        public static MetricDef[] Metrics(string group)=>group=="GK"?new[]{Saves,CleanSheets,Rating}:group=="DF"?new[]{Tackles,KeyPasses,Progressive,Goals,Rating}:group=="MF"?new[]{KeyPasses,Assists,Goals,Tackles,Xa,Progressive,Rating}:new[]{Goals,Assists,KeyPasses,Xg,Xa,Rating};

        public static float Value(PlayerRates r,string key)
        {
            switch(key){
                case "goals":return r.goals;case "assists":return r.assists;case "keyPasses":return r.keyPasses;case "tackles":return r.tackles;case "saves":return r.saves;
                case "cleanSheets":return r.cleanSheets;case "rating":return r.rating;case "xg":return r.xg;case "xa":return r.xa;case "progressive":return r.progressive;default:return 0;
            }
        }
        // Rang percentile 0-100 de `value` dans `population` : part des valeurs strictement inférieures plus la moitié des égales. -1 si la population est vide.
        public static float Percentile(float value,IList<float> population)
        {
            if(population==null||population.Count==0)return -1f;
            int below=0,equal=0;foreach(var v in population){if(v<value)below++;else if(Math.Abs(v-value)<1e-6f)equal++;}
            return 100f*(below+equal*.5f)/population.Count;
        }
        // Population de comparaison : joueurs du même poste ayant assez de minutes, hors le joueur lui-même.
        public static List<PlayerRates> Pool(IEnumerable<PlayerStatLine> lines,string group,string excludeId)=>
            lines.Where(l=>l.group==group&&l.id!=excludeId&&l.minutes>=MinMinutesForPercentile).Select(l=>Rates(l)).ToList();

        // Régularité : écart-type des notes de match.
        public static float RatingSpread(IList<float> ratings)
        {
            if(ratings==null||ratings.Count<MinRatingsForSpread)return -1f;
            float mean=ratings.Average();return (float)Math.Sqrt(ratings.Sum(x=>(x-mean)*(x-mean))/ratings.Count);
        }
        public static string SpreadLabel(float spread)=>spread<0?"Pas assez de matchs":spread<RegularVery?"Très régulier":spread<RegularNormal?"Régulier":"Irrégulier";
        // Charge de jeu : minutes jouées dans les `LoadWindowDays` derniers jours.
        public static int RecentMinutes(IEnumerable<MatchNote> notes,int today)=>(notes??Enumerable.Empty<MatchNote>()).Where(n=>n.day<=today&&today-n.day<LoadWindowDays).Sum(n=>n.minutes);
        public static string LoadLabel(int minutes)=>minutes>=LoadHeavyMinutes?"Charge lourde":minutes<=LoadLightMinutes?"Charge légère":"Charge normale";

        // Rendement contre prix : percentile de la note parmi les joueurs du poste, moins percentile de la valeur marchande. Positif : rend plus qu'il ne coûte.
        public static float ValueGap(float ratingPercentile,float valuePercentile)=>ratingPercentile<0||valuePercentile<0?float.NaN:ratingPercentile-valuePercentile;
        public static string ValueGapLabel(float gap)=>float.IsNaN(gap)?"Non évaluable":gap>=ValueGapGood?"Rend plus qu'il ne coûte":gap<=-ValueGapGood?"Coûte plus qu'il ne rend":"Prix cohérent";

        // Joueurs similaires : distance euclidienne entre profils par 90 min (buts, passes, passes clés, tacles, note), chaque axe centré réduit sur la population.
        public static List<PlayerRates> Similar(PlayerRates target,IList<PlayerRates> pool,int n=SimilarCount)
        {
            var keys=Metrics(target.group).Where(m=>!m.measuredOnly).Select(m=>m.key).ToArray();var all=pool.Concat(new[]{target}).ToList();
            var mean=keys.Select(k=>all.Average(r=>Value(r,k))).ToArray();
            var sd=keys.Select((k,i)=>{double v=all.Average(r=>Math.Pow(Value(r,k)-mean[i],2));return (float)Math.Max(1e-3,Math.Sqrt(v));}).ToArray();
            float Dist(PlayerRates r){float d=0;for(int i=0;i<keys.Length;i++){float z=(Value(r,keys[i])-Value(target,keys[i]))/sd[i];d+=z*z;}return d;}
            return pool.Where(r=>r.id!=target.id).OrderBy(Dist).ThenBy(r=>r.id,StringComparer.Ordinal).Take(n).ToList();
        }
        // xG tirés et xA (xG des tirs que le joueur a servis) d'un joueur sur les lignes de match, côté 0.
        public static (float xg,float xa,int shots) ShotTotals(IEnumerable<DataMatchRecord> records,string id)
        {
            float xg=0,xa=0;int shots=0;
            foreach(var s in TeamAnalytics.Shots(records,0)){if(s.player==id){xg+=s.xg;shots++;}if(s.keyPass==id)xa+=s.xg;}
            return (xg,xa,shots);
        }
    }
}

namespace Touchline.Core
{
    public sealed class MetricRow { public MetricDef def;public float value,leaguePct=-1,squadPct=-1;public bool available; }
    public sealed class PlayerDataCard
    {
        public PlayerRates rates;public List<MetricRow> rows=new List<MetricRow>();
        public float spread=-1,valueGap=float.NaN;public int recentMinutes,leaguePool,squadPool;
        public List<float> ratings=new List<float>();public List<PlayerRates> similar=new List<PlayerRates>();public bool leagueEstimated;
    }

    public partial class Career
    {
        // Fiche data d'un joueur du club dirigé pour une saison. Les percentiles « championnat » n’existent que pour la saison en cours (les autres clubs n'ont pas d'archive détaillée) et reposent sur des lignes en grande partie estimées.
        public PlayerDataCard BuildPlayerDataCard(Database db,string id,int season)
        {
            if(world==null||db==null)return null;
            var line=(playerStats??new List<PlayerStatLine>()).FirstOrDefault(l=>l.id==id&&l.club==club&&l.season==season);if(line==null)return null;
            var state=DataState();var records=state.matches.Where(r=>r.season==season).ToList();var totals=PlayerAnalytics.ShotTotals(records,id);
            var dcp=state.players.FirstOrDefault(p=>p.id==id&&p.season==season);
            var card=new PlayerDataCard{rates=PlayerAnalytics.Rates(line,totals.xg,totals.xa,dcp)};
            var squadLines=playerStats.Where(l=>l.club==club&&l.season==season&&l.group==line.group).ToList();
            var squadPool=squadLines.Where(l=>l.id!=id&&l.minutes>=PlayerAnalytics.MinMinutesForPercentile).Select(l=>{var t=PlayerAnalytics.ShotTotals(records,l.id);return PlayerAnalytics.Rates(l,t.xg,t.xa,state.players.FirstOrDefault(p=>p.id==l.id&&p.season==season));}).ToList();
            List<PlayerRates> leaguePool=new List<PlayerRates>();
            if(season==world.year){
                string league=db.clubs.FirstOrDefault(c=>c.id==club)?.league;var members=new HashSet<string>(db.clubs.Where(c=>c.league==league).Select(c=>c.id));
                leaguePool=PlayerAnalytics.Pool(SeasonStatLines(db).Where(l=>members.Contains(l.club)),line.group,id);
            }
            card.leaguePool=leaguePool.Count;card.squadPool=squadPool.Count;card.leagueEstimated=leaguePool.Any(r=>r.estimated);
            bool enough=line.minutes>=PlayerAnalytics.MinMinutesForPercentile;
            foreach(var def in PlayerAnalytics.Metrics(line.group)){
                var row=new MetricRow{def=def,value=PlayerAnalytics.Value(card.rates,def.key),available=!def.measuredOnly||card.rates.measured};
                if(row.available&&enough){
                    if(!def.measuredOnly&&leaguePool.Count>0)row.leaguePct=PlayerAnalytics.Percentile(row.value,leaguePool.Select(r=>PlayerAnalytics.Value(r,def.key)).ToList());
                    var sp=squadPool.Where(r=>!def.measuredOnly||r.measured).Select(r=>PlayerAnalytics.Value(r,def.key)).ToList();
                    if(sp.Count>0)row.squadPct=PlayerAnalytics.Percentile(row.value,sp);
                }
                card.rows.Add(row);
            }
            var notes=PlayerMatchNotes(id).Where(n=>n.season==season&&n.comp!=NationalComp).OrderBy(n=>n.day).ToList();
            card.ratings=notes.Select(n=>n.rating).ToList();card.spread=PlayerAnalytics.RatingSpread(card.ratings);
            card.recentMinutes=PlayerAnalytics.RecentMinutes(PlayerMatchNotes(id),life.day);
            var p=db.Find(id);
            if(enough&&p!=null&&leaguePool.Count>0){
                float ratingPct=PlayerAnalytics.Percentile(card.rates.rating,leaguePool.Select(r=>r.rating).ToList());
                var values=leaguePool.Select(r=>(float)(db.Find(r.id)?.value??0)).ToList();
                card.valueGap=PlayerAnalytics.ValueGap(ratingPct,PlayerAnalytics.Percentile(p.value,values));
            }
            card.similar=enough?PlayerAnalytics.Similar(card.rates,leaguePool.Count>=PlayerAnalytics.SimilarCount?leaguePool:squadPool):new List<PlayerRates>();
            return card;
        }
    }
}
