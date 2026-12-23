using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Touchline.Core;

namespace Touchline
{
    // Statistiques individuelles : tableaux saison/carrière dans la fiche joueur et écran « Statistiques » du club.
    public sealed partial class TouchlineApp
    {
        int statsSeason;

        static string StatRating(PlayerStatLine l)=>l.apps>0?l.Rating.ToString("0.0",French):"-";
        static string StatCards(PlayerStatLine l)=>l.yellows+"/"+l.reds;
        void StatRow(VisualElement table,string label,string[] cells,bool header=false)
        {
            var row=Row(table,"stat-row");if(header)row.AddToClassList("stat-head");
            Text(row,label,"stat-name");for(int i=0;i<cells.Length;i++){var cell=Text(row,cells[i],"stat-cell");if(i==1)cell.AddToClassList("stat-minutes");}
        }
        // Colonnes : matchs, minutes, buts, passes décisives, passes clés, note, clean sheets (gardiens et défenseurs), jaunes/rouges.
        static readonly string[] StatColumns={"M","Min","B","PD","PC","Note","CS","J/R"};
        static string[] StatCells(PlayerStatLine l)=>new[]{l.apps.ToString(),l.minutes.ToString(),l.goals.ToString(),l.assists.ToString(),l.keyPasses.ToString(),StatRating(l),l.group=="GK"||l.group=="DF"?l.cleanSheets.ToString():"-",StatCards(l)};

        // Saisons réelles avant la carrière (Transfermarkt, historique importé) : au-dessus des saisons du jeu, lecture seule, marquées « réel ».
        static readonly string[] RealStatColumns={"M","Min","B","PD"};
        void ProfileRealSeasons(VisualElement body,PlayerData p)
        {
            if(realCareer==null){var asset=Resources.Load<TextAsset>("Data/career-history");realCareer=asset==null?new RealCareerHistory(""):RealCareerHistory.FromGzip(asset.bytes);}
            var rows=RealCareerHistory.SeasonRows(realCareer.Find(RealCareerHistory.KeyOf(p)),Core.Career.ImportedRosterYear);if(rows.Count==0)return;
            var card=Card(body);card.name="profile-stats-real";Text(card,"Saisons réelles (réel)","section-title");
            StatRow(card,"Saison",RealStatColumns,true);
            foreach(var s in rows)StatRow(card,s.season+" · "+s.club+" (réel)",new[]{s.apps.ToString(),s.minutes>0?s.minutes.ToString():"-",s.goals.ToString(),s.assists.ToString()});
            Text(card,"Parcours réel avant votre carrière, d’après Transfermarkt (jeu de données salimt/football-datasets, septembre 2025), toutes compétitions cumulées. Lecture seule : ces lignes ne comptent ni dans les totaux ni dans les classements du jeu.","footnote");
        }

        void ProfileStats(VisualElement body,PlayerData p)
        {
            var history=Career.PlayerStatHistory(p.id);
            ProfileRealSeasons(body,p);
            if(history.Count==0){Text(body,"Aucune statistique enregistrée pour ce joueur cette saison ou lors des saisons récentes (amicaux exclus).","empty-state").name="profile-stats-empty";return;}
            int year=Career.world?.year??history.Last().season;
            var season=history.Where(l=>l.season==year).ToList();var table=Card(body);table.name="profile-stats-season";Text(table,"Saison "+year+"–"+(year+1),"section-title");
            StatRow(table,"Club",StatColumns,true);
            if(season.Count==0)Text(table,"Pas encore de match cette saison.","muted");
            foreach(var l in season)StatRow(table,ClubName(l.club)+(l.estimated?" (est.)":""),StatCells(l));
            var career=Card(body);career.name="profile-stats-career";Text(career,"Carrière","section-title");StatRow(career,"Saison",StatColumns,true);
            foreach(var l in history)StatRow(career,l.season+"–"+(l.season+1)+" · "+ClubName(l.club)+(l.estimated?" (est.)":""),StatCells(l));
            var total=PlayerStats.Total(history);total.group=history.Last().group;StatRow(career,"Total",StatCells(total));
            Text(body,"Note de match calculée par Touchline (buts, passes décisives, tirs dangereux, tacles, arrêts, buts encaissés, résultat, cartons) ; ce n’est pas la note de Football Manager. PC : passes menant à un tir. J/R : jaunes/rouges. (est.) : lignes estimées à partir du score pour les matchs des autres clubs, pas issues du moteur complet.","footnote");
        }

        // Classements du championnat de la saison en cours (buteurs, passeurs, notes) et trophées de la saison passée ; lignes des autres clubs estimées.
        void LeagueBoards(VisualElement s)
        {
            string league=Database.clubs.FirstOrDefault(c=>c.id==Career.club)?.league;if(league==null)return;
            var title=Text(s,"Championnat","section-title");title.name="stats-league-title";
            var boards=Row(s,"stats-boards");
            void Board(string heading,string kind,System.Func<PlayerStatLine,string> value,string name)
            {
                var card=Card(boards);card.name=name;Text(card,heading,"section-title");var lines=Career.LeagueLeaders(Database,league,kind,5);
                if(lines.Count==0){Text(card,"Aucun joueur pour l’instant.","muted");return;}
                for(int i=0;i<lines.Count;i++){var l=lines[i];var row=Row(card,"stat-row");Text(row,(i+1)+".","stat-rank");var who=Button(row,l.name+" · "+ClubName(l.club)+(l.estimated?" (est.)":""),()=>PlayerProfile(l.id,()=>Navigate("Statistiques"),"Retour aux statistiques"));who.AddToClassList("stat-name");Text(row,value(l),"stat-cell stat-value");}
            }
            Board("Buteurs du championnat","goals",l=>l.goals+" B · "+l.apps+" M","stats-league-scorers");
            Board("Passeurs du championnat","assists",l=>l.assists+" PD · "+l.apps+" M","stats-league-assisters");
            Board("Notes du championnat (≥ "+PlayerStats.MinAppsForRanking+" matchs)","rating",l=>StatRating(l)+" · "+l.apps+" M","stats-league-ratings");
            var awards=Career.AwardsOf(Career.world.year-1).Where(a=>a.league==league).ToList();
            if(awards.Count>0){var card=Card(s);card.name="stats-awards";Text(card,"Trophées "+(Career.world.year-1)+"–"+Career.world.year,"section-title");
                foreach(var a in awards)Text(card,(a.kind=="best"?"Meilleur joueur":a.kind=="young"?"Meilleur jeune":a.kind=="scorer"?"Meilleur buteur":"Meilleur passeur")+" : "+(Database.Find(a.player)?.name??a.player)+" · "+ClubName(a.club),"stat-row");}
            Text(s,"Statistiques des autres clubs estimées à partir des scores (pas du moteur complet) : buts et passes répartis selon le poste et les attributs.","footnote");
        }

        void StatisticsPage()
        {
            Heading(content,"Statistiques");
            if(Career.world==null){Text(content,"Les statistiques s’ouvrent avec une carrière en cours.","empty-state");return;}
            var seasons=(Career.playerStats??new List<PlayerStatLine>()).Where(l=>l.club==Career.club).Select(l=>l.season).Distinct().OrderByDescending(x=>x).Take(5).ToList();
            if(!seasons.Contains(Career.world.year))seasons.Insert(0,Career.world.year);
            if(!seasons.Contains(statsSeason))statsSeason=Career.world.year;
            UseDataStyles();
            var tabs=Row(content,"finance-tabs");tabs.name="stats-seasons";
            var zone=new VisualElement{name="stats-zone"};zone.AddToClassList("dc-body");content.Add(zone);
            // Changer de saison ne refait que les classements.
            foreach(var y in seasons){var captured=y;var b=Button(tabs,y+"–"+(y+1),()=>{
                    statsSeason=captured;foreach(var other in tabs.Query<Button>().ToList())other.EnableInClassList("active",other.name=="stats-season-"+captured);
                    CancelScrollRestore();zone.Clear();StatisticsBoards(zone);});b.name="stats-season-"+y;b.EnableInClassList("active",statsSeason==y);}
            StatisticsBoards(zone);
        }
        void StatisticsBoards(VisualElement zone)
        {
            var s=Scroll(zone);s.name="stats-workspace";s.AddToClassList("direction-body");s.AddToClassList("dc-scroll");s.AddToClassList("dc-stats");
            var all=Career.playerStats;
            var boards=Row(s,"stats-boards");
            void Board(string title,List<PlayerStatLine> lines,System.Func<PlayerStatLine,string> value,string name)
            {
                var c=Card(boards);c.name=name;Text(c,title,"section-title");
                if(lines.Count==0){Text(c,"Aucun joueur pour l’instant.","muted");return;}
                for(int i=0;i<lines.Count;i++){var l=lines[i];var row=Row(c,"stat-row");Text(row,(i+1)+".","stat-rank");var who=Button(row,l.name,()=>PlayerProfile(l.id,()=>Navigate("Statistiques"),"Retour aux statistiques"));who.AddToClassList("stat-name");Text(row,value(l),"stat-cell stat-value");}
            }
            Board("Meilleurs buteurs",PlayerStats.TopScorers(all,Career.club,statsSeason,5),l=>l.goals+" B · "+l.apps+" M","stats-scorers");
            Board("Meilleurs passeurs",PlayerStats.TopAssisters(all,Career.club,statsSeason,5),l=>l.assists+" PD · "+l.apps+" M","stats-assisters");
            Board("Meilleures notes (≥ "+PlayerStats.MinAppsForRanking+" matchs)",PlayerStats.BestRatings(all,Career.club,statsSeason,5),l=>StatRating(l)+" · "+l.apps+" M","stats-ratings");
            Text(s,"Matchs officiels de votre club uniquement ; amicaux exclus. Note calculée par Touchline.","footnote");
            LeagueBoards(s);
        }
    }
}
