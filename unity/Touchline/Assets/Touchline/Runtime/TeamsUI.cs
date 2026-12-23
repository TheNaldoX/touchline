using System;
using System.Linq;
using Touchline.Core;
using UnityEngine.UIElements;

namespace Touchline
{
    // Page « Équipes » (première, réserve, U19) : mêmes lignes et même volet que l'Effectif ; le championnat s'ouvre en fenêtre.
    // Changer d'équipe met la liste à jour sans reconstruire l'écran.
    public sealed partial class TouchlineApp
    {
        void TeamsPage()
        {
            UseSquadStyles();
            var page=new VisualElement{name="teams-workspace"};page.AddToClassList("ac-zone");content.Add(page);
            var bar=Row(page,"ac-teams-bar");var tabs=Row(bar,"teams-tabs");
            var league=Button(bar,"Championnat",()=>TeamLeagueSheet(depthTab));league.name="teams-league-open";
            var count=Text(page,"","muted");count.name="teams-count";
            var roster=PlayerRoster(page,"teams-players","teams-player-",TeamsStatus,TeamsDetail,"Aucun joueur dans cette équipe. Déplacez des joueurs depuis les autres équipes.");
            void Fill(bool top)
            {
                var squad=Career.DepthSquad(Database,depthTab);
                foreach(var b in tabs.Query<Button>().ToList())b.EnableInClassList("primary",b.name=="teams-tab-"+depthTab);
                league.style.display=depthTab==DepthTeams.First?DisplayStyle.None:DisplayStyle.Flex;
                count.text=squad.Count+" joueurs"+(depthTab==DepthTeams.U19?" · limite d’âge "+Core.Career.U19MaxAge+" ans":"")+(depthTab==DepthTeams.First?" · minimum "+Core.Career.MinFirstTeamPlayers:"");
                roster(squad,top);
            }
            foreach(var key in DepthTeams.All){var k=key;Button(tabs,DepthTeams.Label(k),()=>{depthTab=k;Fill(true);}).name="teams-tab-"+k;}
            Fill(false);
        }
        string TeamsStatus(PlayerData p)
        {
            float level=p.team.StartsWith("academy-")?Career.AcademyEstimate(Database,p.id):p.rating+p.development;
            return (p.team.StartsWith("academy-")?"Académie":"Professionnel")+(level>0?" · "+Stars(level,ClubRatingBaseline()):"")+(p.unavailableDays>0?" · indisponible "+p.unavailableDays+" j":"");
        }
        void TeamsDetail(VisualElement pane,PlayerData p)
        {
            var (body,actions)=PlayerDetail(pane,p,"teams-detail");bool academy=p.team.StartsWith("academy-");
            Text(body,TeamsStatus(p),p.unavailableDays>0?"status-warning":"squad-detail-status");
            float level=academy?Career.AcademyEstimate(Database,p.id):p.rating+p.development;
            PlayerFacts(body,("NIVEAU",level>0?Stars(level,ClubRatingBaseline()):"—"),("CONDITION",PlayerFitness(p).ToString("0")+" %"),("MORAL",p.morale.ToString("0")+" %"),("VALEUR",Money(p.value)));
            if(depthTab!=DepthTeams.First){
                var st=Career.DepthStatsOf(depthTab,Career.world.year).FirstOrDefault(x=>x.player==p.id);
                Text(body,st==null?"Aucun match cette saison (estimation).":st.apps+" matchs ("+st.starts+" titularisations) · "+st.minutes+" min · "+st.goals+" b · "+st.assists+" p.d. · note "+st.Rating.ToString("0.0",French)+" · estimé","muted");
            }
            foreach(var team in DepthTeams.All.Where(t=>t!=depthTab))DepthMoveButton(actions,p,team);
            var sheet=Button(actions,"Fiche",()=>ProfileFromList(Career.DepthSquad(Database,depthTab).Select(x=>x.id),p.id));sheet.name="teams-detail-profile";sheet.AddToClassList("primary");
            if(Career.AcademyPaths(Database).Any(y=>y.player==p.id))Button(actions,"Parcours",()=>AcademyPlayerPlan(p.id)).name="teams-detail-path";
        }
        void TeamLeagueSheet(string team)
        {
            var d=Career.Depth();var table=Career.DepthTable(team);
            var panel=Modal("Championnat "+DepthTeams.Label(team));panel.name="teams-league";panel.AddToClassList("mk-sheet");var s=Scroll(panel);
            Text(s,Career.CompetitionName(Database,d.leagueId)??d.leagueId,"eyebrow");
            if(table.Count==0||table.All(t=>t.played==0))Text(s,"Les rencontres commencent après la reprise du championnat.","muted");
            var matches=Career.DepthOwnMatches(team);var last=matches.LastOrDefault(m=>m.played);var next=matches.FirstOrDefault(m=>!m.played);
            if(last!=null)Text(s,"Dernier résultat : "+ClubName(last.home)+" "+last.hg+"–"+last.ag+" "+ClubName(last.away),"body-text");
            if(next!=null)Text(s,"Prochain match : "+ClubName(next.home)+" – "+ClubName(next.away)+" le "+Core.Career.Epoch.AddDays(next.day).ToString("d MMM",French),"muted");
            foreach(var t in table.Select((x,i)=>new{x,i})){var row=Row(s,"teams-row");if(t.x.club==Career.club)row.AddToClassList("active");Text(row,(t.i+1)+". "+ClubName(t.x.club),"body-text").style.flexGrow=1;Text(row,t.x.played+" j · "+t.x.points+" pts · "+(t.x.gf-t.x.ga>=0?"+":"")+(t.x.gf-t.x.ga),"muted");}
            var summaries=d.seasons.Where(x=>x.team==team).OrderByDescending(x=>x.year).Take(3).ToList();
            if(summaries.Count>0)Text(s,"Saisons passées : "+string.Join(" · ",summaries.Select(x=>x.year+"–"+(x.year+1)+" : "+x.rank+"e/"+x.teams)),"footnote");
            Text(s,"Championnats réserve et U19 simulés en bloc : résultats et statistiques estimés. Un professionnel placé en réserve reste disponible pour l’équipe première.","footnote");
        }
    }
}
