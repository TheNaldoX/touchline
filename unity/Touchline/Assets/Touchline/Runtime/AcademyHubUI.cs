using System;
using System.Linq;
using System.Collections.Generic;
using Touchline.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Touchline
{
    // Hub Formation : aperçu (réputation, prochaine promotion, quota de formés), équipes U19/U21 (classement, résultats, montées/descentes),
    // espoirs, prêts suivis, plans et tuteurs, staff, affiliations. L'onglet « Parcours » garde la liste d'origine (AcademyWorkspaceUI.cs).
    public sealed partial class TouchlineApp
    {
        string academyTab,academyGroup="Tous",academySearch="",academySort="Potentiel";string academyTeam=DepthTeams.U19;
        static readonly string[] AcademyTabs={"Aperçu","Joueurs","Prêts","Encadrement"};
        static readonly string[] AcademyGroups={"Tous","U19","Réserve","Professionnels","En prêt"};
        static readonly string[] AcademySorts={"Potentiel","Âge","Nom","Condition"};
        const float PepiteMargin=8;   // potentiel estimé au-dessus de la force de l'équipe première : « pépite »
        const int HubProgressBars=12,HubResultsShown=6;   // points de la courbe, derniers résultats

        // Quatre onglets ; en changer ne reconstruit pas l'écran, et un onglet déjà ouvert garde son défilement.
        void AcademyHub()
        {
            UseSquadStyles();academyTab??=VisualValidation?"Joueurs":"Aperçu";if(!AcademyTabs.Contains(academyTab))academyTab="Aperçu";
            var nav=new VisualElement();nav.AddToClassList("ac-nav");content.Add(nav);
            var zone=new VisualElement{name="academy-workspace"};zone.AddToClassList("ac-zone");content.Add(zone);
            var panels=new Dictionary<string,(VisualElement panel,Action refresh)>();
            // Un onglet masqué perd sa position de défilement : elle est relue avant de le cacher et replacée au retour.
            var places=new Dictionary<ScrollView,ScrollMemory.Place>();
            void Show(string key)
            {
                if(key!=academyTab&&panels.TryGetValue(academyTab,out var leaving))foreach(var view in leaving.panel.Query<ScrollView>().ToList())
                    places[view]=new ScrollMemory.Place{x=view.scrollOffset.x,y=view.scrollOffset.y,maxY=ScrollMax(view),format=ScrollFormat};
                academyTab=key;nav.Clear();TabStrip(nav,AcademyTabs.Select(t=>(t,t,"academy-tab-"+t)).ToArray(),academyTab,Show);
                foreach(var other in panels.Values)other.panel.style.display=DisplayStyle.None;
                if(panels.TryGetValue(key,out var known)){known.panel.style.display=DisplayStyle.Flex;known.refresh?.Invoke();
                    foreach(var view in known.panel.Query<ScrollView>().ToList())if(places.TryGetValue(view,out var place)&&place.y>0)RestoreScroll(view,place);
                    return;}
                var panel=new VisualElement{name="academy-panel-"+AcademyTabs.ToList().IndexOf(key)};panel.AddToClassList("ac-panel");zone.Add(panel);Action refresh=null;
                switch(key){
                    case "Joueurs":refresh=AcademyPlayersTab(panel);break;case "Prêts":refresh=AcademyLoansTab(panel);break;
                    case "Encadrement":AcademyStaffTab(panel);break;default:AcademyOverviewTab(panel);break;
                }
                panels[key]=(panel,refresh);
            }
            Show(academyTab);
        }
        string YouthName(string id)=>Database.Find(id)?.name??id;
        string AcademyGroupOf(PlayerData p,YouthPath y)=>y.group=="loan"?"En prêt":y.group=="senior"?"Professionnels":DepthTeams.Label(Career.DepthTeamOf(Database,p.id)??(p.age<19?DepthTeams.U19:DepthTeams.Reserve));
        bool Pepite(PlayerData p)=>p.team=="academy-"+Career.club&&Career.AcademyEstimate(Database,p.id,true)>=Career.FirstTeamStrength(Database)+PepiteMargin;

        void AcademyOverviewTab(VisualElement panel)
        {
            var body=Scroll(panel);body.name="academy-overview-scroll";
            var a=Career.Academy();float rep=Career.AcademyReputation(Database);int tracked=Career.AcademyPaths(Database).Count(),homegrown=Career.HomegrownInSquad(Database);
            StatStrip(body,"academy-stats",("Réputation",rep.ToString("0")+" / 100",rep>=70?ToneLime:null),("Jeunes suivis",tracked.ToString(),null),("Formés au club",homegrown+" / "+Core.Career.HomegrownTarget,homegrown>=Core.Career.HomegrownTarget?ToneLime:ToneOrange),("Installations","Niv. "+Career.Level("academy"),null));
            var (main,aside)=SplitColumns(body,"academy-overview");
            var f=Career.IntakeForecastNow(Database);var next=SectionCard(main,"Prochaine promotion",null,null,"academy-forecast");
            KeyValue(next,"Arrivée prévue",Core.Career.Epoch.AddDays(f.day).ToString("d MMM yyyy",French));KeyValue(next,"Jeunes attendus","≈ "+f.count);KeyValue(next,"Potentiel probable","≈ "+f.potentialLow.ToString("0")+" – "+f.potentialHigh.ToString("0"));
            Text(next,"Estimation du directeur du centre, selon la réputation, les installations et les clubs affiliés ; non garantie.","footnote");
            var teams=new VisualElement{name="academy-teams"};main.Add(teams);AcademyTeamCards(teams);
            var card=SectionCard(main,"Réputation du centre");Meter(card,Core.Career.ReputationLabel(rep),rep/100f,rep.ToString("0")+" / 100",rep>=70?ToneLime:ToneBlue);
            Text(card,"Elle monte avec le niveau des installations et les jeunes formés qui s’imposent en équipe première ; elle améliore l’effectif et le potentiel des prochaines promotions.","muted");
            Button(card,"Infrastructures",()=>Navigate("Infrastructures"));

            var sug=SectionCard(aside,"Montées et descentes",null,null,"academy-suggestions");var list=Career.DepthSuggestions(Database);
            if(list.Count==0)Text(sug,"Aucun mouvement conseillé pour l’instant.","muted");
            foreach(var s in list){var p=Database.Find(s.player);var row=Card(sug,"tl-subcard");Text(row,p.name+" : "+DepthTeams.Label(s.from)+" → "+DepthTeams.Label(s.to),"tl-row-title");Text(row,s.reason,"tl-row-sub");var item=s;Button(row,"Appliquer",()=>MoveDepthWithUndo(p,item.to)).name="academy-apply-"+s.player;}
            var last=a.cls.LastOrDefault();var cls=SectionCard(aside,"Dernière promotion",null,null,"academy-last-class");
            if(last==null)Text(cls,"Aucune promotion enregistrée.","empty-state");
            else{
                var row=Row(cls,"tl-row");Text(row,last.year+" · "+Career.ClassProspects(Database,last).Count+" jeunes","tl-row-title");if(last.golden)Badge(row,"Génération dorée",ToneLime);
                Text(cls,Career.ClassNote(last),"body-text");var best=Career.ClassProspects(Database,last).FirstOrDefault();if(best!=null){Button(cls,"Le plus prometteur : "+best.name,()=>AcademyPlayerPlan(best.id));KeyValue(cls,"Potentiel estimé du meilleur",Career.AcademyEstimate(Database,best.id,true).ToString("0"));}
            }
            var moments=SectionCard(aside,"Moments");
            if(a.log.Count==0)Text(moments,"Premier match pro, premier but, contrat pro, sélection : ils apparaîtront ici.","muted");
            foreach(var m in a.log.OrderByDescending(x=>x.day).Take(6)){var row=Row(moments,"tl-row");Badge(row,YouthMoments.Label(m.kind),m.kind==YouthMoments.Jewel?ToneLime:ToneBlue);Text(row,m.text,"tl-row-sub");}
            var quota=SectionCard(aside,"Formés au club");Meter(quota,"Quota",Mathf.Clamp01(homegrown/(float)Core.Career.HomegrownTarget),homegrown+" / "+Core.Career.HomegrownTarget,homegrown>=Core.Career.HomegrownTarget?ToneLime:ToneOrange);
            foreach(var p in Career.ClubTrainedPros(Database).OrderByDescending(p=>p.rating).Take(5))Text(quota,p.name+" · "+p.age+" ans · "+FrenchFootballPositions.Label(p.position),"muted");
            var jewel=a.log.FirstOrDefault(m=>m.kind==YouthMoments.Jewel);Badge(quota,jewel!=null?"Joyau de l’académie : "+YouthName(jewel.player):"Joyau de l’académie : à découvrir",jewel!=null?ToneLime:ToneNeutral);
        }

        // Championnat U19 ou réserve : le choix ne remplit que cette zone.
        void AcademyTeamCards(VisualElement zone)
        {
            zone.Clear();var d=Career.Depth();Tabs(zone,new[]{DepthTeams.U19,DepthTeams.Reserve},DepthTeams.Label,academyTeam,k=>{academyTeam=k;AcademyTeamCards(zone);},"academy-team-");
            var table=Career.DepthTable(academyTeam);
            var league=SectionCard(zone,"Championnat "+DepthTeams.Label(academyTeam)+" · "+(Career.CompetitionName(Database,d.leagueId)??d.leagueId),"Équipes",()=>Navigate("Équipes"),"academy-league");
            if(table.Count==0||table.All(t=>t.played==0))Text(league,"Le championnat commence après la reprise. Résultats simulés en bloc.","muted");
            int own=table.FindIndex(t=>t.club==Career.club)+1;
            foreach(var t in table.Select((x,i)=>new{x,i}).Where(r=>r.i<5||Math.Abs(r.i+1-own)<=1)){var row=Row(league,"teams-row");if(t.x.club==Career.club)row.AddToClassList("active");Text(row,(t.i+1)+". "+ClubName(t.x.club),"body-text").style.flexGrow=1;Text(row,t.x.played+" j · "+t.x.points+" pts · "+(t.x.gf-t.x.ga>=0?"+":"")+(t.x.gf-t.x.ga),"muted");}
            var res=SectionCard(zone,"Résultats et calendrier");var matches=Career.DepthOwnMatches(academyTeam);
            foreach(var m in matches.Where(m=>m.played).Reverse().Take(HubResultsShown)){bool homeSide=m.home==Career.club;int gf=homeSide?m.hg:m.ag,ga=homeSide?m.ag:m.hg;var row=Row(res,"tl-row");Badge(row,gf>ga?"V":gf<ga?"D":"N",gf>ga?ToneLime:gf<ga?ToneRed:ToneNeutral);Text(row,ClubName(m.home)+" "+m.hg+"–"+m.ag+" "+ClubName(m.away),"tl-row-sub");}
            var nextMatch=matches.FirstOrDefault(m=>!m.played);if(nextMatch!=null)Text(res,"Prochain : "+ClubName(nextMatch.home)+" – "+ClubName(nextMatch.away)+" le "+Core.Career.Epoch.AddDays(nextMatch.day).ToString("d MMM",French),"muted");
            var scorers=SectionCard(zone,"Meilleurs joueurs · "+DepthTeams.Label(academyTeam));var stats=Career.DepthStatsOf(academyTeam,Career.world.year);
            if(stats.Count==0)Text(scorers,"Aucun match cette saison.","muted");
            foreach(var s in stats.Take(5)){var p=Database.Find(s.player);if(p!=null)KeyValue(scorers,p.name,s.goals+" b · "+s.assists+" pd · note "+s.Rating.ToString("0.0",French));}
            var seasons=d.seasons.Where(x=>x.team==academyTeam).OrderByDescending(x=>x.year).Take(4).ToList();
            if(seasons.Count>0){var h=SectionCard(zone,"Saisons passées");foreach(var x in seasons)KeyValue(h,x.year+"–"+(x.year+1),x.rank+"e / "+x.teams+" · "+x.points+" pts");}
        }

        Action AcademyPlayersTab(VisualElement panel)
        {
            bool narrow=root.ClassListContains("narrow");
            var header=new VisualElement();header.AddToClassList("sq-header");header.AddToClassList("ac-header");panel.Add(header);
            var tools=Row(header,"sq-tools");
            var searchField=new TextField{value=academySearch,name="academy-search",tooltip="Rechercher un joueur, avec ou sans accents"};searchField.textEdition.placeholder="Rechercher un joueur";searchField.AddToClassList("sq-search");tools.Add(searchField);
            var filters=Row(header,"sq-filters");
            var group=new DropdownField(AcademyGroups.ToList(),Math.Max(0,Array.IndexOf(AcademyGroups,academyGroup))){name="academy-group",tooltip="Filtrer le parcours"};filters.Add(group);
            var sort=new DropdownField(AcademySorts.ToList(),Math.Max(0,Array.IndexOf(AcademySorts,academySort))){name="academy-sort",tooltip="Ordre de la liste"};filters.Add(sort);
            var count=Text(Row(header,"sq-summary-row"),"","muted");count.name="academy-count";
            var roster=PlayerRoster(panel,"academy-players","academy-row-",AcademyStatus,AcademyDetail,"Aucun joueur dans ce parcours avec cette recherche.");
            void Fill(bool top)
            {
                var all=Career.AcademyPaths(Database).Select(y=>(y,p:Database.Find(y.player))).Where(x=>(academyGroup=="Tous"||AcademyGroupOf(x.p,x.y)==academyGroup)&&DirectoryMatches(x.p.name,academySearch)).Select(x=>x.p);
                var ordered=academySort=="Âge"?all.OrderBy(p=>p.age):academySort=="Nom"?all.OrderBy(p=>p.name,StringComparer.Create(French,true)):academySort=="Condition"?all.OrderBy(PlayerFitness):all.OrderByDescending(p=>Career.AcademyEstimate(Database,p.id,true));
                var shown=ordered.ThenBy(p=>p.name).ToList();
                count.text=shown.Count+(narrow?" joueurs · potentiel estimé":" joueurs · évaluations du staff relatives à votre équipe première");
                roster(shown,top);
            }
            searchField.RegisterValueChangedCallback(e=>{academySearch=e.newValue;Fill(true);});group.RegisterValueChangedCallback(e=>{academyGroup=e.newValue;Fill(true);});sort.RegisterValueChangedCallback(e=>{academySort=e.newValue;Fill(true);});
            Fill(false);return ()=>Fill(false);
        }
        string AcademyStatus(PlayerData p)
        {
            var y=Career.AcademyPaths(Database).FirstOrDefault(x=>x.player==p.id);if(y==null)return "";
            float pot=Career.AcademyEstimate(Database,p.id,true);
            var where=AcademyGroupOf(p,y);if(where=="Professionnels")where="Pro";
            return (Pepite(p)?"Pépite · ":"")+where+(pot>0?" · potentiel ~"+pot.ToString("0"):"")+(p.unavailableDays>0?" · indisponible":"");
        }
        // Volet d'un jeune : même présentation que l'Effectif, avec les gestes de la formation fixes en bas.
        void AcademyDetail(VisualElement pane,PlayerData p)
        {
            var y=Career.AcademyPaths(Database).FirstOrDefault(x=>x.player==p.id);if(y==null){pane.Clear();return;}
            var (body,actions)=PlayerDetail(pane,p,"academy-detail");var id=p.id;bool academy=p.team=="academy-"+Career.club;
            Text(body,AcademyGroupOf(p,y)+(y.group=="loan"?" · "+ClubName(p.team):"")+(p.unavailableDays>0?" · indisponible "+p.unavailableDays+" j":""),p.unavailableDays>0?"status-warning":"squad-detail-status");
            float level=Career.AcademyEstimate(Database,id),pot=Career.AcademyEstimate(Database,id,true);
            PlayerFacts(body,("NIVEAU",level>0?"~"+level.ToString("0"):"—"),("POTENTIEL",pot>0?"~"+pot.ToString("0"):"—"),("CONDITION",PlayerFitness(p).ToString("0")+" %"),("MORAL",p.morale.ToString("0")+" %"),
                (academy?"SÉANCES":"MIN. CHEZ LES PROS",(academy?y.trainingSessions:y.seniorMinutes).ToString()),(academy?"SALAIRE PRO / MOIS":"SALAIRE / MOIS",Money(Core.Career.MonthlySalary(academy?Math.Max(250,p.wage):p.wage))));
            if(level<=0)Text(body,"Avis indisponible : recrutez un responsable de formation.","muted");
            else Text(body,Stars(level,ClubRatingBaseline())+" niveau · "+Stars(pot,ClubRatingBaseline())+" potentiel incertain","academy-stars");
            string issue=academy?Career.YouthPromotionIssue(Database,id):null;if(issue!=null)Text(body,issue,"notice").name="academy-detail-promotion-issue";
            Text(body,Career.AcademyAdvice(Database,id),"academy-advice");
            if(academy){
                Meter(body,"Progression vers le palier",y.progress,(y.progress*100).ToString("0")+" %",ToneBlue);
                Text(body,"Poste visé : "+(Career.PlanPosition(y)==""?"libre":FrenchFootballPositions.Label(Career.PlanPosition(y)))+" · attribut prioritaire : "+Core.Career.PlanAttributeLabel(Career.PlanAttribute(y)).ToLower(French)+(y.mentor!=null?" · tuteur "+YouthName(y.mentor):""),"muted");
                var promote=Button(actions,"Promouvoir",()=>ConfirmPromotion(p));promote.name="academy-detail-promote";promote.AddToClassList("primary");promote.SetEnabled(issue==null);
                Button(actions,"Plan",()=>AcademyPlayerPlan(id)).name="academy-plan-"+id;
                DepthMoveButton(actions,p,Career.DepthTeamOf(Database,id)==DepthTeams.U19?DepthTeams.Reserve:DepthTeams.U19);
            }else{
                Button(actions,"Parcours",()=>AcademyPlayerPlan(id)).name="academy-plan-"+id;
                if(p.team==Career.club){
                    PlayerManagementButton(actions,"Discuter",()=>Conversation(id)).name="academy-detail-talk";
                    if(p.age>=18&&p.age<=23)Button(actions,"Prêter",()=>YouthLoanDialog(id)).name="academy-detail-loan";
                }else if(Career.HasActiveLoan(id))Button(actions,"Contrat de prêt",()=>ActiveLoanContractDialog(id)).name="academy-detail-contract";
            }
            Button(actions,"Fiche",()=>PlayerProfile(id)).name="academy-detail-profile";
        }
        void ConfirmPromotion(PlayerData p)=>Confirm("Intégrer "+p.name+" ?","Il quitte le centre pour le groupe professionnel. Son salaire et son contrat de jeu entrent dans la gestion de l’effectif. Aucune titularisation n’est garantie.",()=>RunDecision(()=>Career.PromoteYouth(Database,p.id)));

        Action AcademyLoansTab(VisualElement panel)
        {
            if(Career.LoanedYouth(Database).Count==0){
                KitEmpty(panel,"Aucun jeune prêté","Un prêt se prépare depuis un jeune intégré au groupe professionnel, de 18 à 23 ans.","Voir les joueurs",()=>{academyTab="Joueurs";Build();});return null;
            }
            Text(panel,"Rapports mensuels ; minutes et notes estimées.","muted");
            var roster=PlayerRoster(panel,"academy-loans","academy-loan-row-",LoanStatus,LoanDetail,"Aucun jeune prêté.");
            void Fill()=>roster(Career.LoanedYouth(Database).ToList(),false);
            Fill();return Fill;
        }
        string LoanStatus(PlayerData p){var last=Career.LoanReportsOf(p.id).LastOrDefault();return ClubName(p.team)+" · "+(last==null?"rapport à venir":last.minutes+" min · "+last.verdict);}
        void LoanDetail(VisualElement pane,PlayerData p)
        {
            var (body,actions)=PlayerDetail(pane,p,"academy-detail");var id=p.id;var reports=Career.LoanReportsOf(id);var last=reports.LastOrDefault();
            Text(body,"En prêt · "+ClubName(p.team),"squad-detail-status");
            if(last==null)Text(body,"Premier rapport dans 4 semaines.","muted");
            else{
                PlayerFacts(body,("MINUTES",last.minutes.ToString()),("NOTE",last.rating.ToString("0.0",French)),("CONDITION",PlayerFitness(p).ToString("0")+" %"),("MORAL",p.morale.ToString("0")+" %"));
                Text(body,last.verdict,last.rating>=6.8f?"body-text":"status-warning");
            }
            if(reports.Count>1)BarChart(body,"academy-loan-chart-"+id,reports.Select(r=>r.rating).ToList(),reports.Select(r=>Core.Career.Epoch.AddDays(r.day).ToString("MM/yy")).ToList(),4f);
            var sheet=Button(actions,"Fiche",()=>PlayerProfile(id));sheet.name="academy-detail-profile";sheet.AddToClassList("primary");
            Button(actions,"Parcours",()=>AcademyPlayerPlan(id)).name="academy-plan-"+id;
            if(Career.HasActiveLoan(id))Button(actions,"Contrat de prêt",()=>ActiveLoanContractDialog(id)).name="academy-detail-contract";
        }

        void AcademyStaffTab(VisualElement panel)
        {
            var body=Scroll(panel);body.name="academy-staff-scroll";var a=Career.Academy();var coach=Career.Staff("youth");
            var (main,aside)=SplitColumns(body,"academy-staff-tab");var staff=SectionCard(main,"Encadrement",null,null,"academy-staff-card");
            foreach(var role in new[]{"youth",StaffRoles.YouthCoach,"scout"}){var m=Career.Staff(role);
                KeyValue(staff,StaffRoles.Label(role),m.wage>0?m.name+" · "+StaffRoles.SkillLabel(role)+" "+StaffRoles.Skill(m)+" / 20":"Poste vacant",m.wage>0?null:ToneOrange);}
            Text(staff,coach.wage>0?"Évaluation des jeunes par "+coach.name+" : "+coach.judging+" / 20":"Responsable de formation : poste vacant","academy-staff");
            Button(staff,"Staff et délégation",()=>Navigate("Staff et délégation"));
            var approach=SectionCard(main,"Délégation",null,null,"academy-staff-options");
            var delegation=new Toggle("Déléguer les axes et le mentorat au responsable"){value=Career.life.staff.youth,name="academy-delegation"};delegation.AddToClassList("academy-delegation");approach.Add(delegation);delegation.RegisterValueChangedCallback(e=>RunDecision(()=>Career.SetDelegation("youth",e.newValue)));
            Text(approach,StaffDelegationStatus("youth",Career.life.staff.youth),"muted").name="academy-delegation-status";
            Text(approach,"Quatre séances par semaine, avec récupération. Les infrastructures, l’encadrement, la charge, la condition et le mentorat influencent les progrès. Une promotion ne garantit pas de temps de jeu.","muted");
            var tutors=SectionCard(main,"Tuteurs");var any=false;
            foreach(var m in Career.PotentialTutors(Database)){var kids=Career.TutoredYouth(Database,m.id);if(kids.Count==0)continue;any=true;KeyValue(tutors,m.name+" ("+m.age+" ans)",string.Join(", ",kids.Select(k=>k.name.Split(' ').Last()))+" · +"+(Career.TutorBonus(Database,kids[0].id)*100).ToString("0")+" %");}
            if(!any)Text(tutors,"Aucun tuteur affecté. Choisissez un cadre de 26 ans ou plus dans le plan d’un jeune.","muted");
            var aff=SectionCard(aside,"Clubs affiliés",null,null,"academy-affiliates");
            Text(aff,"Chaque club affilié envoie "+Core.Career.AffiliateIntakeBonus+" jeunes de plus à la promotion. Cotisation : "+Money(Core.Career.AffiliateAnnualFee)+" par an et par club ("+a.affil.Count+" / "+Core.Career.AffiliateMax+").","muted");
            foreach(var id in a.affil.ToArray()){var cid=id;var row=Row(aff,"tl-row");Text(row,ClubName(cid),"tl-row-title").style.flexGrow=1;Button(row,"Rompre",()=>RunDecision(()=>Career.RemoveAffiliate(cid)));}
            var candidates=Database.clubs.Where(c=>c.id!=Career.club&&!c.reserve&&Career.AffiliateIssue(Database,c.id)==null&&c.league==Own.league).OrderBy(c=>c.name).Take(40).ToList();
            if(candidates.Count>0&&a.affil.Count<Core.Career.AffiliateMax){
                var pick=new DropdownField("Nouveau club",candidates.Select(c=>c.name).ToList(),0){name="academy-affiliate-pick"};aff.Add(pick);
                Button(aff,"Proposer l’affiliation",()=>RunDecision(()=>Career.AddAffiliate(Database,candidates[Math.Max(0,pick.index)].id))).name="academy-affiliate-add";
            }
            Button(aff,"Journée de détection",()=>Navigate("Recrutement"));
            var more=SectionCard(aside,"Installations");KeyValue(more,"Niveau",Career.Level("academy").ToString());Button(more,"Infrastructures",()=>Navigate("Infrastructures"));
            Text(body,"Les promotions générées sont fictives. Les compteurs séparés démarrent avec cette mise à jour.","footnote");
        }

        // Sous-section du plan individuel : poste visé, attribut ciblé, bonus du tuteur et courbe de progression.
        void AcademyPlanExtras(VisualElement s,YouthPath y,PlayerData p,bool delegated)
        {
            Heading(s,"Plan de développement");
            var positions=new[]{""}.Concat(new[]{"GK","CB","LB","RB","DM","CM","AM","LW","RW","ST"}).ToList();
            var pos=new DropdownField("Poste visé",positions.Select(x=>x==""?"Libre":FrenchFootballPositions.Label(x)).ToList(),Math.Max(0,positions.IndexOf(Career.PlanPosition(y)))){name="academy-target-position"};s.Add(pos);
            var attrs=Core.Career.PlanAttributes.ToList();var attr=new DropdownField("Attribut prioritaire",attrs.Select(Core.Career.PlanAttributeLabel).ToList(),Math.Max(0,attrs.IndexOf(Career.PlanAttribute(y)))){name="academy-target-attribute"};s.Add(attr);
            pos.SetEnabled(!delegated);attr.SetEnabled(!delegated);
            Button(s,"Enregistrer le plan de poste",()=>RunDecision(()=>Career.SetYouthDevelopmentPlan(Database,p.id,positions[pos.index],attrs[attr.index]))).name="academy-save-target";
            float tutor=Career.TutorBonus(Database,p.id);Text(s,y.mentor==null?"Pas de tuteur : un cadre expérimenté peut accélérer sa progression de "+(Core.Career.TutorBonusBase*100).ToString("0")+" à "+(Core.Career.TutorBonusMax*100).ToString("0")+" %.":"Tuteur : "+YouthName(y.mentor)+" · bonus de progression +"+(tutor*100).ToString("0.0",French)+" %.","muted");
            var hist=Career.YouthProgressOf(p.id);
            if(hist.Count>1){Text(s,"Niveau estimé (un point par mois)","eyebrow");BarChart(s,"academy-progress-chart",hist.TakeLast(HubProgressBars).Select(h=>h.level).ToList(),hist.TakeLast(HubProgressBars).Select(h=>Core.Career.Epoch.AddDays(h.day).ToString("MM")).ToList(),Mathf.Max(0,hist.Min(h=>h.level)-3));}
            foreach(var m in Career.Academy().log.Where(m=>m.player==p.id))Badge(s,YouthMoments.Label(m.kind),ToneLime);
        }
    }
}
