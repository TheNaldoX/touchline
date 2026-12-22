using System;
using System.Collections.Generic;
using System.Linq;
using Touchline.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Touchline
{
    // Pages « Équipes » (première, réserve, U19) et « Fins de contrat » (Bosman, joueurs libres, reconversions), carte et écran de défi.
    public sealed partial class TouchlineApp
    {
        string depthTab=DepthTeams.First,contractsTab="Mes joueurs",freeAgentGroup="Tous";
        static readonly string[] ContractTabs={"Mes joueurs","À approcher","Libres","Reconversions"};
        static readonly string[] GroupFilters={"Tous","GK","DF","MF","FW"};
        void Tabs(VisualElement parent,IList<string> keys,Func<string,string> label,string selected,Action<string> choose,string prefix)
        {
            var row=Row(parent,"teams-tabs");row.style.flexWrap=Wrap.Wrap;
            foreach(var key in keys){var k=key;var b=Button(row,label(k),()=>choose(k));b.name=prefix+k;if(k==selected)b.AddToClassList("primary");}
        }
        string ClubShort(string id)=>ClubName(id);

        void TeamsPage()
        {
            var s=Scroll(content);s.name="teams-workspace";var hero=Card(s,"academy-hero");Heading(hero,"Équipes du club");
            Text(hero,"Première équipe, réserve et U19. Les championnats réserve et U19 sont simulés en bloc : résultats et statistiques sont estimés, pas joués par le moteur de match. Les minutes jouées font progresser les jeunes.","muted");
            Tabs(s,DepthTeams.All,DepthTeams.Label,depthTab,k=>{depthTab=k;Build();},"teams-tab-");
            var squad=Career.DepthSquad(Database,depthTab);int year=Career.world.year;
            if(depthTab!=DepthTeams.First){
                var d=Career.Depth();var table=Career.DepthTable(depthTab);var league=Card(s,"teams-league");
                Text(league,"CHAMPIONNAT "+DepthTeams.Label(depthTab).ToUpper(French)+" · "+(Career.CompetitionName(Database,d.leagueId)??d.leagueId),"eyebrow");
                if(table.Count==0||table.All(t=>t.played==0))Text(league,"Les rencontres commencent après la reprise du championnat. Résultats rapides, non rejoués par le moteur.","muted");
                int ownRank=table.FindIndex(t=>t.club==Career.club)+1;
                foreach(var t in table.Take(Math.Max(6,ownRank+1)).Select((x,i)=>new{x,i})){var row=Row(league,"teams-row");if(t.x.club==Career.club)row.AddToClassList("active");Text(row,(t.i+1)+". "+ClubShort(t.x.club),"body-text").style.flexGrow=1;Text(row,t.x.played+" j · "+t.x.points+" pts · "+(t.x.gf-t.x.ga>=0?"+":"")+(t.x.gf-t.x.ga),"muted");}
                var matches=Career.DepthOwnMatches(depthTab);var last=matches.LastOrDefault(m=>m.played);var next=matches.FirstOrDefault(m=>!m.played);
                if(last!=null)Text(league,"Dernier résultat : "+ClubShort(last.home)+" "+last.hg+"–"+last.ag+" "+ClubShort(last.away),"body-text");
                if(next!=null)Text(league,"Prochain match : "+ClubShort(next.home)+" – "+ClubShort(next.away)+" le "+Core.Career.Epoch.AddDays(next.day).ToString("dd MMM",French),"muted");
                var summaries=d.seasons.Where(x=>x.team==depthTab).OrderByDescending(x=>x.year).Take(3).ToList();
                if(summaries.Count>0)Text(league,"Saisons passées : "+string.Join(" · ",summaries.Select(x=>x.year+"–"+(x.year+1)+" : "+x.rank+"e/"+x.teams)),"footnote");
            }
            Text(s,squad.Count+" joueur(s)"+(depthTab==DepthTeams.U19?" · limite d’âge "+Core.Career.U19MaxAge+" ans":"")+(depthTab==DepthTeams.First?" · minimum "+Core.Career.MinFirstTeamPlayers+" joueurs":""),"muted").name="teams-count";
            if(squad.Count==0)Text(s,"Aucun joueur dans cette équipe. Déplacez des joueurs depuis les autres équipes.","empty-state");
            var stats=Career.DepthStatsOf(depthTab,year).ToDictionary(x=>x.player);
            foreach(var p in squad){
                var card=Card(s,"academy-player");card.name="teams-player-"+p.id;var head=Row(card,"academy-player-heading");Text(head,p.name,"section-title");
                Text(head,p.team.StartsWith("academy-")?"Académie":"Professionnel","pill");
                Text(card,p.age+" ans · "+FrenchFootballPositions.Label(p.position)+" · condition "+p.fitness.ToString("0")+" %"+(p.unavailableDays>0?" · indisponible "+p.unavailableDays+" j":""),"muted");
                float level=p.team.StartsWith("academy-")?Career.AcademyEstimate(Database,p.id):p.rating+p.development;
                if(level>0)Text(card,Stars(level,ClubRatingBaseline())+"  Niveau","academy-stars");
                if(depthTab!=DepthTeams.First){stats.TryGetValue(p.id,out var st);Text(card,st==null?"Aucun match cette saison (estimation)":st.apps+" matchs ("+st.starts+" titularisations) · "+st.minutes+" min · "+st.goals+" b · "+st.assists+" p.d. · note "+st.Rating.ToString("0.0",French)+" · estimé","academy-pathway");}
                var actions=Row(card,"academy-actions");
                foreach(var team in DepthTeams.All.Where(t=>t!=depthTab)){var target=team;var b=Button(actions,"→ "+DepthTeams.Label(target),()=>RunDecision(()=>Career.MoveToDepthTeam(Database,p.id,target)));b.name="teams-move-"+target+"-"+p.id;string issue=Career.DepthMoveIssue(Database,p.id,target);if(issue!=null){b.tooltip=issue;b.AddToClassList("disabled-look");}}
                Button(actions,"Fiche",()=>PlayerProfile(p.id));
            }
            Text(s,"Un professionnel placé en réserve reste disponible pour l’équipe première. Pour intégrer un jeune de l’académie au groupe professionnel, utilisez Formation.","footnote");
        }

        static string GroupFilterLabel(string key)=>key=="GK"?"Gardiens":key=="DF"?"Défenseurs":key=="MF"?"Milieux":key=="FW"?"Attaquants":"Tous les postes";
        // Fins de contrat : une ligne par joueur, triée par échéance, l'action sur la ligne. Onglets et filtre ne reconstruisent pas l'écran.
        void ContractsPage()
        {
            UseSquadStyles();root.Q<Label>("page-title")?.AddToClassList("sq-title-wrap");
            var tabs=Row(content,"teams-tabs");tabs.AddToClassList("sq-contract-tabs");
            var s=Scroll(content);s.name="contracts-workspace";
            VisualElement Line(string name,string title,string details,string pill)
            {
                var card=Card(s,"sq-contract");card.name=name;var copy=new VisualElement();copy.AddToClassList("sq-contract-copy");card.Add(copy);
                Text(copy,title,"section-title");Text(copy,pill+" · "+details,"muted");
                var actions=new VisualElement();actions.AddToClassList("sq-contract-actions");card.Add(actions);return actions;
            }
            void Profile(VisualElement actions,IEnumerable<string> ids,string id){var all=ids.ToArray();Button(actions,"Fiche",()=>ProfileFromList(all,id));}
            void Fill()
            {
                s.Clear();
                switch(contractsTab){
                    case "Mes joueurs":
                        var own=Career.ExpiringOwn(Database);if(own.Count==0)Text(s,"Aucun contrat n’expire dans les six prochains mois.","empty-state");
                        foreach(var e in own){
                            var actions=Line("contracts-own-"+e.player.id,e.player.name,e.player.age+" ans · "+FrenchFootballPositions.Label(e.player.position)+" · fin le "+Core.Career.Epoch.AddDays(e.contract.until).ToString("dd MMM yyyy",French)+" · "+Money(Core.Career.MonthlySalary(e.contract.wage))+" / mois",e.daysLeft+" j");
                            if(e.approach!=null)Text(actions.parent.Q(className:"sq-contract-copy"),e.approach.status=="signed"?"Précontrat signé avec "+ClubName(e.approach.club)+" : il partira libre.":ClubName(e.approach.club)+" propose un précontrat ("+Money(Core.Career.MonthlySalary(e.approach.wage))+" / mois). Réponse du joueur le "+Core.Career.Epoch.AddDays(e.approach.deadline).ToString("dd MMM",French)+".","notice");
                            Profile(actions,own.Select(x=>x.player.id),e.player.id);
                            if(e.approach?.status!="signed"){var renew=Button(actions,"Prolonger",()=>TransferDialog(e.player.id));renew.name="contracts-renew-"+e.player.id;renew.AddToClassList("primary");}
                        }break;
                    case "À approcher":
                        var others=Career.ApproachableExpiring(Database);if(others.Count==0)Text(s,"Aucun joueur approchable pour le moment.","empty-state");
                        foreach(var e in others){
                            var actions=Line("contracts-target-"+e.player.id,e.player.name,e.player.age+" ans · "+FrenchFootballPositions.Label(e.player.position)+" · "+ClubName(e.player.team)+" · valeur "+Money(e.player.value),e.daysLeft+" j");
                            Profile(actions,others.Select(x=>x.player.id),e.player.id);Button(actions,"Précontrat",()=>TransferDialog(e.player.id)).name="contracts-pre-"+e.player.id;
                        }break;
                    case "Libres":
                        var filter=new DropdownField(GroupFilters.ToList(),Math.Max(0,Array.IndexOf(GroupFilters,freeAgentGroup))){name="free-agent-group",tooltip="Filtrer les postes",formatListItemCallback=GroupFilterLabel,formatSelectedValueCallback=GroupFilterLabel};filter.AddToClassList("sq-free-filter");s.Add(filter);filter.RegisterValueChangedCallback(_=>{freeAgentGroup=GroupFilters[filter.index];s.scrollOffset=Vector2.zero;Fill();});
                        var free=Career.FreeAgentMarket(Database,freeAgentGroup=="Tous"?null:freeAgentGroup);if(free.Count==0)Text(s,"Aucun joueur libre pour ce poste.","empty-state");
                        foreach(var e in free){
                            var actions=Line("contracts-free-"+e.player.id,e.player.name,e.player.age+" ans · "+FrenchFootballPositions.Label(e.player.position)+" · salaire demandé ~"+Money(Core.Career.MonthlySalary(e.askingWage))+" / mois","Libre");
                            Profile(actions,free.Select(x=>x.player.id),e.player.id);Button(actions,"Négocier",()=>TransferDialog(e.player.id)).name="contracts-sign-"+e.player.id;
                        }break;
                    default:
                        var second=Career.SecondCareerMarket();if(second.Count==0)Text(s,"Aucun ancien joueur n’est encore disponible pour une reconversion.","empty-state");
                        foreach(var m in second){
                            var card=Card(s,"academy-player");card.name="contracts-second-"+m.id;var head=Row(card,"academy-player-heading");Text(head,m.name,"section-title");Text(head,StaffRoles.Label(m.role),"pill");if(m.legend)Text(head,"Légende","pill");
                            Text(card,m.biography,"muted");Text(card,StaffRoles.SkillLabel(m.role)+" "+StaffRoles.Skill(new StaffMember{role=m.role,wage=1,tactics=m.tactics,coaching=m.coaching,judging=m.judging,attacking=m.attacking,defending=m.defending,goalkeeping=m.goalkeeping,physio=m.physio})+" / 20 · "+Money(Core.Career.MonthlySalary(m.wage))+" / mois","academy-pathway");
                            Button(Row(card,"academy-actions"),"Voir dans le staff",()=>Navigate("Staff et délégation"));
                        }break;
                }
                Text(s,"Dans ses six derniers mois, un joueur peut signer un précontrat à l’étranger (règle Bosman).","footnote");
            }
            foreach(var key in ContractTabs){var k=key;var b=Button(tabs,k,null);b.name="contracts-tab-"+k;b.EnableInClassList("primary",k==contractsTab);b.clicked+=()=>{contractsTab=k;foreach(var other in tabs.Query<Button>().ToList())other.EnableInClassList("primary",other==b);s.scrollOffset=Vector2.zero;Fill();};}
            Fill();
        }

        // ---- défi ----
        void ChallengeProgressCard(VisualElement parent)
        {
            if(Career.challenge==null||string.IsNullOrEmpty(Career.challenge.id))return;var preset=Career.ChallengePresetOf;if(preset==null)return;
            var card=Card(parent,"manager-work-card");card.name="challenge-card";Text(card,"DÉFI","eyebrow");Text(card,preset.name,"section-title");
            foreach(var line in Career.ChallengeReport(Database).Skip(1))Text(card,line,"muted");
            if(Career.challenge.status!="active")Button(card,"Voir le bilan",ChallengeEndScreen);
        }
        void ShowChallengeEndScreen(){if(Career.ChallengeNeedsEndScreen&&modal==null&&!launchMenuVisible&&!(page=="Match"&&Career.match!=null))ChallengeEndScreen();}
        void ChallengeEndScreen()
        {
            var preset=Career.ChallengePresetOf;if(preset==null)return;bool won=Career.challenge.status=="won";
            var panel=Modal(won?"Défi réussi":"Défi terminé");panel.name="challenge-end";Text(panel,preset.name,"section-title");
            var body=Scroll(panel);foreach(var line in Career.ChallengeReport(Database).Skip(2))Text(body,line,"muted");
            Text(body,won?"Bravo : vous pouvez poursuivre cette carrière librement.":"Vous pouvez poursuivre la carrière ou revenir au menu pour tenter un autre défi.","body-text");
            Button(panel,"Poursuivre la carrière",()=>{Career.AcknowledgeChallenge();CloseModal();SaveSoon();}).AddToClassList("primary");
            Button(panel,"Menu principal",()=>{Career.AcknowledgeChallenge();CloseModal();ReturnToLaunchMenu();});
        }
    }
}
