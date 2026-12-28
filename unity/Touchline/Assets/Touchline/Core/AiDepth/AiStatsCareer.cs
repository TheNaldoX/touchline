using System;
using System.Collections.Generic;
using System.Linq;

namespace Touchline.Core
{
    // Statistiques individuelles de tous les clubs : estimées pour les matchs simulés sans le moteur, réelles pour l'adversaire du club géré.
    // Saison en cours : un dictionnaire en mémoire, écrit en chaînes compactes (AiDepthState.statRows) à la sauvegarde ; saisons passées : agrégats compacts.
    public partial class Career
    {
        public const int AiStatsArchiveSeasons=8,AiStatsArchiveMinApps=3,AwardYoungMaxAge=21,AwardMinAppsShare=40,AwardsKept=6;
        public const float AwardGoalWeight=.04f,AwardAssistWeight=.03f,AwardCleanSheetWeight=.02f;   // pondération de la note moyenne pour le meilleur joueur
        [NonSerialized] Dictionary<string,PlayerStatLine> aiLive;[NonSerialized] bool aiLiveDirty;

        AiDepthState AiDepth(){world.aiDepth??=new AiDepthState();return world.aiDepth;}
        Dictionary<string,PlayerStatLine> AiLive()
        {
            if(aiLive!=null)return aiLive;
            var d=AiDepth();aiLive=new Dictionary<string,PlayerStatLine>(StringComparer.Ordinal);
            int season=d.statSeason<0?world.year:d.statSeason;
            foreach(var row in d.statRows){var l=AiStatCodec.Read(row,season);if(l!=null)aiLive[l.id+"|"+l.club]=l;}
            return aiLive;
        }
        // À appeler avant d'écrire la carrière (PrepareCompactSave et fin de semaine).
        public void FlushAiStats()
        {
            if(world==null||aiLive==null||!aiLiveDirty)return;
            var d=AiDepth();d.statSeason=world.year;d.statRows=aiLive.Values.Select(AiStatCodec.Write).ToList();aiLiveDirty=false;
        }
        void AiAddMatchLines(Database db,IEnumerable<PlayerMatchLine> lines,string clubId,bool estimated,bool league=false,Fixture fixture=null)
        {
            var live=AiLive();string comp=NoteComp(fixture);AiDepth().statSeason=world.year;
            foreach(var m in lines){
                var p=db.Find(m.id);if(p==null)continue;string key=m.id+"|"+clubId;
                if(!live.TryGetValue(key,out var l)){l=new PlayerStatLine{id=m.id,name=p.name,club=clubId,group=PlayerStats.Group(p.position),season=world.year};live[key]=l;}
                l.apps++;l.minutes+=m.minutes;l.goals+=m.goals;l.assists+=m.assists;l.keyPasses+=m.keyPasses;l.yellows+=m.yellows;l.reds+=m.reds;l.saves+=m.saves;l.tackles+=m.tackles;
                if(m.cleanSheet&&(l.group=="GK"||l.group=="DF"))l.cleanSheets++;l.ratingSum+=m.rating;l.estimated|=estimated;
                if(league)AiDiscipline(p,m,l.yellows-m.yellows,l.yellows);
                NoteAggregate(comp,m);AddScoutLine(m);
            }
            aiLiveDirty=true;
        }
        public void AiAddLinesForTests(Database db,IEnumerable<PlayerMatchLine> lines,string clubId,bool league)=>AiAddMatchLines(db,lines,clubId,true,league);
        List<PlayerData> SquadOf(Database db,string id)=>fixtureDaySquads!=null?(fixtureDaySquads.TryGetValue(id,out var s)?s:new List<PlayerData>()):db.Squad(id);
        // Match d'un autre club résolu par un simple score : lignes estimées pour les deux camps.
        void RecordAiFixtureStats(Database db,Fixture f,int homeRested,int awayRested)
        {
            if(f.league=="friendly"||world==null)return;
            AiAddMatchLines(db,AiMatchStats.Estimate(SquadOf(db,f.home),f.hg,f.ag,homeRested,f.id+"/h",MixedIdentity),f.home,true,IsLeagueCompetition(f.league),f);
            AiAddMatchLines(db,AiMatchStats.Estimate(SquadOf(db,f.away),f.ag,f.hg,awayRested,f.id+"/a",MixedIdentity),f.away,true,IsLeagueCompetition(f.league),f);
        }
        // Adversaire du club géré dans un match joué avec le moteur : lignes réelles.
        void RecordOpponentStats(Database db,Fixture f,List<PlayerMatchLine> lines)
        {
            if(lines==null||f.league=="friendly"||world==null)return;string opponent=f.home==club?f.away:f.home;
            AiAddMatchLines(db,lines.Where(l=>db.Find(l.id)?.team==opponent),opponent,false,false,f);
        }

        // ---- lectures ----
        static PlayerStatLine CopyLine(PlayerStatLine l)=>(PlayerStatLine)MemberwiseCloneLine(l);
        static object MemberwiseCloneLine(PlayerStatLine l)=>new PlayerStatLine{id=l.id,name=l.name,club=l.club,group=l.group,season=l.season,apps=l.apps,minutes=l.minutes,goals=l.goals,assists=l.assists,cleanSheets=l.cleanSheets,yellows=l.yellows,reds=l.reds,saves=l.saves,tackles=l.tackles,keyPasses=l.keyPasses,ratingSum=l.ratingSum,estimated=l.estimated};
        static void MergeInto(Dictionary<string,PlayerStatLine> target,PlayerStatLine l)
        {
            string key=l.id+"|"+l.club+"|"+l.season;
            if(!target.TryGetValue(key,out var t)){target[key]=CopyLine(l);return;}
            t.apps+=l.apps;t.minutes+=l.minutes;t.goals+=l.goals;t.assists+=l.assists;t.cleanSheets+=l.cleanSheets;t.yellows+=l.yellows;t.reds+=l.reds;t.saves+=l.saves;t.tackles+=l.tackles;t.keyPasses+=l.keyPasses;t.ratingSum+=l.ratingSum;t.estimated|=l.estimated;
        }
        // Toutes les lignes de la saison en cours : estimées ou adverses (AiLive) et réelles du club géré (playerStats).
        public List<PlayerStatLine> SeasonStatLines(Database db)
        {
            var merged=new Dictionary<string,PlayerStatLine>(StringComparer.Ordinal);
            if(world==null)return new List<PlayerStatLine>();
            foreach(var l in AiLive().Values)MergeInto(merged,l);
            foreach(var l in playerStats??new List<PlayerStatLine>())if(l.season==world.year)MergeInto(merged,l);
            foreach(var l in merged.Values)if(string.IsNullOrEmpty(l.name))l.name=db?.Find(l.id)?.name??l.id;
            return merged.Values.ToList();
        }
        static IEnumerable<PlayerStatLine> Leaders(IEnumerable<PlayerStatLine> lines,string kind)
        {
            switch(kind){
                case "assists":return lines.Where(l=>l.assists>0).OrderByDescending(l=>l.assists).ThenBy(l=>l.apps).ThenBy(l=>l.id,StringComparer.Ordinal);
                case "rating":return lines.Where(l=>l.apps>=PlayerStats.MinAppsForRanking).OrderByDescending(l=>l.Rating).ThenByDescending(l=>l.apps).ThenBy(l=>l.id,StringComparer.Ordinal);
                case "cleanSheets":return lines.Where(l=>l.cleanSheets>0).OrderByDescending(l=>l.cleanSheets).ThenBy(l=>l.apps).ThenBy(l=>l.id,StringComparer.Ordinal);
                default:return lines.Where(l=>l.goals>0).OrderByDescending(l=>l.goals).ThenBy(l=>l.apps).ThenBy(l=>l.id,StringComparer.Ordinal);
            }
        }
        // Classement d'un championnat pour la saison en cours : kind = goals, assists, rating, cleanSheets.
        public List<PlayerStatLine> LeagueLeaders(Database db,string leagueId,string kind,int n)
        {
            var clubs=new HashSet<string>(db.clubs.Where(c=>c.league==leagueId).Select(c=>c.id));
            return Leaders(SeasonStatLines(db).Where(l=>clubs.Contains(l.club)),kind).Take(n).ToList();
        }
        // Historique de tous les joueurs : saisons du club géré (réelles) puis saisons estimées de la base IA, en cours et archivées.
        // L'archive de fin de saison contient déjà les lignes du club géré (SeasonStatLines) : une ligne présente des deux côtés n'est comptée qu'une fois.
        public List<PlayerStatLine> AnyPlayerStatHistory(string id)
        {
            var merged=new Dictionary<string,PlayerStatLine>(StringComparer.Ordinal);
            foreach(var l in PlayerStats.History(playerStats,id))MergeInto(merged,l);
            if(world!=null){
                var own=new HashSet<string>(merged.Keys,StringComparer.Ordinal);
                foreach(var row in AiDepth().statArchive){
                    if(!row.Contains("|"+id+"|"))continue;var l=AiStatCodec.ReadArchive(row);if(l==null||l.id!=id)continue;
                    if(own.Contains(l.id+"|"+l.club+"|"+l.season))CoverWithArchive(merged[l.id+"|"+l.club+"|"+l.season],l);else MergeInto(merged,l);
                }
                foreach(var l in AiLive().Values)if(l.id==id)MergeInto(merged,l);
            }
            return merged.Values.OrderBy(l=>l.season).ThenBy(l=>l.club,StringComparer.Ordinal).ToList();
        }
        // Même joueur, club et saison dans playerStats et dans l'archive : l'archive est la somme de la saison (matchs joués avant une prise de poste compris).
        // Elle ne remplace la ligne réelle que si elle compte plus de matchs ; les champs qu'elle ne garde pas (passes clés, tacles, arrêts) restent ceux de la ligne réelle.
        static void CoverWithArchive(PlayerStatLine real,PlayerStatLine archive)
        {
            if(archive.apps<=real.apps)return;
            real.apps=archive.apps;real.ratingSum=archive.ratingSum;real.estimated|=archive.estimated;
            real.minutes=Math.Max(real.minutes,archive.minutes);real.goals=Math.Max(real.goals,archive.goals);real.assists=Math.Max(real.assists,archive.assists);
            real.cleanSheets=Math.Max(real.cleanSheets,archive.cleanSheets);real.yellows=Math.Max(real.yellows,archive.yellows);real.reds=Math.Max(real.reds,archive.reds);
        }
        public List<SeasonAward> AwardsOf(int season)=>(world?.aiDepth?.awards??new List<SeasonAward>()).Where(a=>a.season==season).ToList();
        static float AwardScore(PlayerStatLine l)=>l.Rating+l.goals*AwardGoalWeight+l.assists*AwardAssistWeight+((l.group=="GK"||l.group=="DF")?l.cleanSheets*AwardCleanSheetWeight:0);

        // ---- fin de saison : récompenses par championnat, archive compacte, courrier ----
        void AiStatsSeasonEnd(Database db)
        {
            if(world==null)return;FlushAiStats();NotesSeasonEnd();var d=AiDepth();var lines=SeasonStatLines(db);
            var owned=new List<SeasonAward>();
            foreach(var div in world.divisions){
                var members=new HashSet<string>(div.clubs);var pool=lines.Where(l=>members.Contains(l.club)&&l.apps>0).ToList();if(pool.Count==0)continue;
                int needed=Math.Max(3,pool.Max(l=>l.apps)*AwardMinAppsShare/100);
                void Add(string kind,PlayerStatLine l,float value){if(l==null)return;var a=new SeasonAward{season=world.year,league=div.id,kind=kind,player=l.id,club=l.club,value=value};d.awards.Add(a);}
                var best=pool.Where(l=>l.apps>=needed).OrderByDescending(AwardScore).ThenBy(l=>l.id,StringComparer.Ordinal).FirstOrDefault();Add("best",best,best==null?0:AwardScore(best));
                var young=pool.Where(l=>l.apps>=needed*3/4&&(db.Find(l.id)?.age??99)<=AwardYoungMaxAge).OrderByDescending(AwardScore).ThenBy(l=>l.id,StringComparer.Ordinal).FirstOrDefault();Add("young",young,young==null?0:AwardScore(young));
                var scorer=Leaders(pool,"goals").FirstOrDefault();Add("scorer",scorer,scorer?.goals??0);var assister=Leaders(pool,"assists").FirstOrDefault();Add("assist",assister,assister?.assists??0);
            }
            AiPaySeasonBonuses(db,lines);
            d.awards.RemoveAll(a=>a.season<=world.year-AwardsKept);
            MailSeasonAwards(db,d.awards.Where(a=>a.season==world.year).ToList());
            foreach(var l in lines)if(l.apps>=AiStatsArchiveMinApps||l.goals>0){l.season=world.year;d.statArchive.Add(AiStatCodec.WriteArchive(l));}
            d.statArchive.RemoveAll(r=>{int bar=r.IndexOf('|');return bar>0&&int.TryParse(r.Substring(0,bar),out int s)&&s<=world.year-AiStatsArchiveSeasons;});
            RollScoutSeason(world.year+1);d.statRows=new List<string>();aiLive=new Dictionary<string,PlayerStatLine>(StringComparer.Ordinal);aiLiveDirty=false;d.statSeason=world.year+1;
        }
        static string AwardLabel(string kind)=>kind=="best"?"Meilleur joueur":kind=="young"?"Meilleur jeune":kind=="scorer"?"Meilleur buteur":"Meilleur passeur";
        void MailSeasonAwards(Database db,List<SeasonAward> awards)
        {
            string league=db.clubs.FirstOrDefault(c=>c.id==club)?.league;var mine=awards.Where(a=>a.league==league).ToList();
            string Name(string id)=>db.Find(id)?.name??id;string ClubName(string id)=>db.clubs.FirstOrDefault(c=>c.id==id)?.name??id;
            var own=awards.Where(a=>a.club==club).ToList();
            if(mine.Count==0&&own.Count==0)return;
            var text=new List<string>();
            foreach(var a in mine)text.Add(AwardLabel(a.kind)+" : "+Name(a.player)+" ("+ClubName(a.club)+(a.kind=="scorer"||a.kind=="assist"?", "+a.value.ToString("0"):", note "+a.value.ToString("0.0"))+")");
            foreach(var a in own.Where(a=>a.league!=league))text.Add(AwardLabel(a.kind)+" ("+db.leagues?.FirstOrDefault(l=>l.id==a.league)?.name+") : "+Name(a.player));
            Mail("Secrétariat sportif","Trophées de la saison "+world.year+"–"+(world.year+1)+(own.Count>0?" : un des vôtres récompensé":""),string.Join("\n",text)+"\nLes statistiques des autres clubs sont estimées à partir des scores, pas du moteur complet.",own.FirstOrDefault()?.player);
        }
    }
}
