using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using Touchline.Core;

namespace Touchline
{
    public sealed partial class TouchlineApp
    {
        void ManagerDashboard()
        {
            var s=Scroll(content);s.name="manager-dashboard";s.AddToClassList("manager-dashboard");s.AddToClassList("tl-home");
            var life=Career.life;var fixture=Career.NextFixture();
            bool employed=Career.world==null||Career.world.managerStatus=="employed";
            // L’essentiel d’abord : ce qui attend une décision, puis le prochain match. La date et la journée sont dans l’en-tête.
            var top=new VisualElement{name="manager-home-top"};top.AddToClassList("kit-home-top");s.Add(top);top.style.flexDirection=shellPlan.twoPane?FlexDirection.Row:FlexDirection.Column;
            VisualElement today=top,next=top;if(shellPlan.twoPane){today=new VisualElement();today.AddToClassList("kit-pane-list");top.Add(today);next=new VisualElement();next.AddToClassList("kit-pane-detail");top.Add(next);}
            ManagerDecisionCard(today,employed);ManagerFixtureCard(next,fixture,employed);
            if(employed)FirstStepsGuide(today);
            if(employed&&!shellPlan.rail)HomeShortcuts(s);
            var grid=Row(s,"tl-grid");grid.name="manager-home-grid";
            if(!employed){ManagerInbox(s);return;}
            ManagerSportingSummary(s,grid);
            HomeClubGlance(grid);
            HomeNewsFeed(grid);
            HomeOffice(grid);
            HomeScouting(grid);
            HomeSquadForm(grid);
            if(Career.favouritePlayers?.Count>0)ManagerFavourites(s);
            var work=Row(s,"manager-work-grid");var training=Card(work,"manager-work-card");
            Text(training,"PERFORMANCE / PROCHAINE JOURNÉE","eyebrow");Text(training,"La charge du groupe","section-title");
            bool requested=TrainingDelegationRequested,delegated=TrainingDelegated;
            Text(training,delegated?"Entraînement délégué au préparateur":requested?"Délégation inactive · poste de préparateur vacant":"Vous définissez la charge d’entraînement","manager-context");
            float fitness=life.players.Count==0?100:(float)life.players.Average(p=>p.fitness);
            Text(training,"Charge : "+TrainingLoadLabels[TrainingLoadIndex]+" · thème : "+Core.Career.TrainingFocusLabel(Career.TrainingFocus),"body-text").name="manager-training-summary";
            Text(training,"Condition moyenne : "+fitness.ToString("0")+" % · "+life.players.Count(p=>p.fitness<75)+" joueur(s) sous 75 %","muted");
            var trainingActions=Row(training,"manager-card-actions");var adjust=Button(trainingActions,"Régler la charge",OpenTraining);adjust.name="manager-training-open";adjust.AddToClassList("primary");
            Button(trainingActions,"Santé",()=>Navigate("Santé"));

            var staff=Card(work,"manager-work-card");Text(staff,"DANS LE BUREAU DE L’ADJOINT","eyebrow");Text(staff,"Le point sportif","section-title");
            Text(staff,Career.StaffAdvice(Database),"manager-advice");
            var staffActions=Row(staff,"manager-card-actions");Button(staffActions,"Tactique",()=>Navigate("Tactique"));Button(staffActions,"Formation",()=>Navigate("Formation"));Button(staffActions,"Recrutement",()=>Navigate("Recrutement"));Button(staffActions,"Équipes",()=>Navigate("Équipes"));Button(staffActions,"Fins de contrat",()=>Navigate("Fins de contrat"));

            ChallengeProgressCard(work);
            ManagerInbox(s);
        }

        void ManagerSportingSummary(VisualElement parent,VisualElement grid)
        {
            if(Career.world==null)return;
            var lastSummary=Career.LastMatchSummary;if(lastSummary!=null)MatchSummaryCard(parent,lastSummary);
            // Classement : cinq lignes autour du club, club surligné (citron).
            var standings=SectionCard(grid,"Classement","Complet",null,"manager-league-standing");
            var division=Career.world.divisions.FirstOrDefault(d=>d.clubs.Contains(Career.club));
            if(division==null)Text(standings,"Aucun championnat associé au club.","muted");
            else{
                standings.Q<Label>(className:"tl-section-title").text="Classement · "+Career.CompetitionName(Database,division.id);
                var table=Career.Table(division.id);int rank=table.FindIndex(t=>t.club==Career.club);
                Text(standings,table.All(t=>t.played==0)?"La saison n’a pas encore commencé.":"Votre position : "+(rank+1)+" / "+table.Count,"muted");
                int first=Math.Max(0,Math.Min(rank-2,table.Count-StandingRows));
                for(int i=first;i<Math.Min(table.Count,first+StandingRows);i++){var t=table[i];var club=t.club;var row=Button(standings,"",()=>ClubProfile(club));row.AddToClassList("tl-standing");row.EnableInClassList("tl-own",t.club==Career.club);row.name="manager-standing-"+t.club;
                    Text(row,(i+1).ToString(),"tl-standing-pos").pickingMode=PickingMode.Ignore;Text(row,ClubName(t.club),"tl-standing-club").pickingMode=PickingMode.Ignore;
                    int diff=t.gf-t.ga;Text(row,(diff>0?"+":"")+diff,"tl-standing-diff").pickingMode=PickingMode.Ignore;Text(row,t.points.ToString(),"tl-standing-pts").pickingMode=PickingMode.Ignore;}
                var full=Button(standings,"Classement complet",()=>{calendarCompetition=division.id;Navigate("Calendrier");});full.AddToClassList("tl-link");
            }
            // Derniers résultats : forme en pastilles et cinq derniers scores.
            var results=SectionCard(grid,"Derniers résultats","Calendrier",()=>Navigate("Calendrier"),"manager-recent-results");
            var recent=OwnRecentFixtures(Career.club,FormLength);
            if(recent.Length>0){var letters=recent.Select(f=>FormGuide.Letter(f.home==Career.club,f.hg,f.ag)).Reverse().ToArray();var form=Row(results,"form-strip");form.name="manager-form";FormChips(form,letters);Text(form,FormGuide.Summary(letters)+" · "+FormGuide.Points(letters)+" pts","muted");}
            foreach(var f in recent){var row=ListItem(results,ClubName(f.home)+"  "+f.hg+" – "+f.ag+"  "+ClubName(f.away),FixtureDay(f)+" · "+Career.CompetitionName(Database,f.league),null,FormTone(FormGuide.Letter(f.home==Career.club,f.hg,f.ag)));row.AddToClassList("manager-result");row.pickingMode=PickingMode.Ignore;}
            if(recent.Length==0)Text(results,"Aucun match disputé pour le moment.","muted");
        }
        const int StandingRows=5,FormLength=5,HomeListRows=4;
        static string FormTone(string letter)=>letter==FormGuide.Win?ToneLime:letter==FormGuide.Loss?ToneRed:ToneNeutral;
        Fixture[] OwnRecentFixtures(string club,int count)=>Career.world==null?new Fixture[0]:Career.world.history.Concat(Career.world.fixtures).Where(f=>f.played&&f.day<=Career.life.day&&(f.home==club||f.away==club)).GroupBy(f=>f.id).Select(g=>g.First()).OrderByDescending(f=>f.day).ThenByDescending(f=>f.id,StringComparer.Ordinal).Take(count).ToArray();
        string[] RecentForm(string club)=>OwnRecentFixtures(club,FormLength).Select(f=>FormGuide.Letter(f.home==club,f.hg,f.ag)).Reverse().ToArray();
        // Rang en championnat (1 = premier), 0 si le club n'a pas de division.
        int LeagueRank(string club){var division=Career.world?.divisions.FirstOrDefault(d=>d.clubs.Contains(club));if(division==null)return 0;return Career.Table(division.id).FindIndex(t=>t.club==club)+1;}
        // Niveau moyen des onze meilleurs (note + progression), base du pronostic.
        float SquadStrength(string club)=>Database.Squad(club).OrderByDescending(x=>x.rating+x.development).Take(11).Select(x=>x.rating+x.development).DefaultIfEmpty(DefaultStrength).Average();
        const float DefaultStrength=65; // niveau supposé d'un club sans effectif connu (même repli que la fiche joueur)
        string HomeDateLine(Fixture fixture)
        {
            string line=Career.Date.ToString(compact?"ddd dd MMM":"dddd dd MMMM yyyy",French);
            if(Career.world==null)return line;
            var division=Career.world.divisions.FirstOrDefault(d=>d.clubs.Contains(Career.club));if(division==null)return line;
            int round=Career.world.fixtures.Count(f=>f.league==division.id&&(f.home==Career.club||f.away==Career.club)&&(f.played||fixture!=null&&f.day<=fixture.day));
            return line+" · "+Career.CompetitionName(Database,division.id)+(round>0?", "+round+(round==1?"re":"e")+" journée":"");
        }
        // Raccourcis de l'accueil (tuiles colorées, maquette pliée) ; mêmes destinations qu'avant.
        void HomeShortcuts(VisualElement parent)
        {
            var quick=Row(parent,"tl-quick");quick.name="manager-quick-actions";quick.AddToClassList("quick-actions");
            foreach(var (id,icon,tone) in new[]{("Tactique","TA",ToneLime),("Effectif","EF",ToneBlue),("Recrutement","RE",ToneOrange),("Finances","€",ToneViolet),("Calendrier","CA",ToneBlue),("Statistiques","ST",ToneLime)}){
                var target=id;var b=Button(quick,"",()=>Navigate(target));b.AddToClassList("tl-quick-tile");b.AddToClassList("quick-action");b.name="manager-quick-"+id;b.tooltip=DirectoryHint(id);
                var mark=Text(b,icon,"tl-quick-icon");mark.AddToClassList(ToneClass(tone));mark.pickingMode=PickingMode.Ignore;
                Text(b,id=="Recrutement"?"Recrues":id=="Finances"?"Finances":PageLabel(id),"tl-quick-label").pickingMode=PickingMode.Ignore;}
        }
        // Club en un coup d'œil : trésorerie, budgets, effectif disponible, moral, confiance, supporters, objectif.
        void HomeClubGlance(VisualElement grid)
        {
            var life=Career.life;var card=SectionCard(grid,"Club en un coup d’œil","Finances",()=>Navigate("Finances"),"manager-club-glance");
            var tiles=Row(card,"tl-tiles");tiles.AddToClassList("manager-metrics");
            ManagerMetric(tiles,"TRÉSORERIE",Money(life.cash),"Finances et budgets","Finances",life.cash<0);
            ManagerMetric(tiles,"BUDGET TRANSFERTS",Money(Career.TransferBudget),"Marché des transferts","Recrutement",Career.TransferBudget<=0);
            int available=life.players.Count(p=>Career.Available(p.id));
            ManagerMetric(tiles,"DISPONIBLES",available+" / "+life.players.Count,"Consulter l’effectif","Effectif",available<MinimumAvailable);
            float morale=life.players.Count==0?0:(float)life.players.Average(p=>p.morale);
            ManagerMetric(tiles,"VESTIAIRE",morale.ToString("0")+" %","Moral moyen · contacts","Messages",morale<LowMorale);
            var trust=Button(card,"",()=>Navigate("Carrière"));trust.AddToClassList("tl-item");trust.name="manager-board-trust";trust.style.flexDirection=FlexDirection.Column;trust.style.alignItems=Align.Stretch;
            Meter(trust,"Confiance de la direction",life.boardTrust/100f,life.boardTrust.ToString("0")+" %",life.boardTrust<LowTrust?ToneOrange:ToneLime).pickingMode=PickingMode.Ignore;
            var fo=Career.world!=null?Career.EnsureFrontOffice(Database):null;
            if(fo!=null){var fans=Button(card,"",()=>Navigate("Direction"));fans.AddToClassList("tl-item");fans.name="manager-fan-mood";fans.style.flexDirection=FlexDirection.Column;fans.style.alignItems=Align.Stretch;
                Meter(fans,"Humeur des supporters",fo.fanMood/100f,fo.fanMood.ToString("0")+" / 100",fo.fanMood<LowTrust?ToneOrange:ToneBlue).pickingMode=PickingMode.Ignore;}
            var objective=Career.world!=null?Career.EnsureBoardObjective(Database):null;
            if(objective!=null){int rank=LeagueRank(Career.club);Text(card,"Objectif saison : "+objective.targetRank+(objective.targetRank==1?"re":"e")+" place ou mieux"+(rank>0?" · actuellement "+rank+(rank==1?"er":"e"):""),"muted").name="manager-season-objective";}
        }
        const int MinimumAvailable=18;const float LowMorale=50,LowTrust=40; // seuils d'alerte (joueurs, %, 0-100)
        // Recrutement : trois premiers suivis avec leur badge principal.
        void HomeScouting(VisualElement grid)
        {
            var card=SectionCard(grid,"Recrutement · suivis","Tout voir",()=>{recruitmentTab="Suivis";Navigate("Recrutement");},"manager-scouting-watch");
            var rows=Career.world==null?new System.Collections.Generic.List<ShortlistTrackRow>():Career.ShortlistTracking(Database);
            if(rows.Count==0){Text(card,"Aucun joueur suivi. Ajoutez des cibles depuis le marché ou les fiches joueurs.","muted");var open=Button(card,"Ouvrir le marché",()=>{recruitmentTab="Marché";Navigate("Recrutement");});open.AddToClassList("tl-link");return;}
            foreach(var r in rows.Take(HomeListRows)){var p=r.player;var id=p.id;string tag=r.badges.FirstOrDefault();
                string sub=p.age+" ans · "+(p.team=="free"?"libre":ClubName(p.team))+" · "+Money(p.value)+(r.valueChange>=.01f||r.valueChange<=-.01f?" ("+(r.valueChange>0?"+":"")+(r.valueChange*100).ToString("0")+" %)":"");
                ListItem(card,p.name,sub,()=>PlayerProfile(id),avatar:PositionShort(p),tag:tag,tagTone:tag=="Pépite"?ToneLime:tag=="Offre rivale"?ToneOrange:tag=="Libre"||tag=="Libéré"?ToneBlue:ToneNeutral,name:"manager-watch-"+id);}
            if(rows.Count>HomeListRows)Text(card,"+ "+(rows.Count-HomeListRows)+" autre(s) suivi(s)","muted");
        }
        // Effectif : blessés, joueurs fatigués et joueurs en forme, avec la condition physique.
        void HomeSquadForm(VisualElement grid)
        {
            var card=SectionCard(grid,"Effectif · état de forme","Effectif complet",()=>Navigate("Effectif"),"manager-squad-form");
            var squad=Database.Squad(Career.club).ToList();if(squad.Count==0){Text(card,"Effectif vide.","muted");return;}
            int year=Career.world?.year??0;
            float Form(PlayerData player){var lines=Career.PlayerStatHistory(player.id).Where(l=>l.season==year).ToList();int apps=lines.Sum(l=>l.apps);return apps==0?0:lines.Sum(l=>l.ratingSum)/apps;}
            var injured=squad.Where(p=>Career.Injury(p.id)!=null).ToList();
            var tired=squad.Where(p=>Career.Injury(p.id)==null&&PlayerFitness(p)<TiredFitness).OrderBy(PlayerFitness).ToList();
            var inForm=squad.Where(p=>Career.Injury(p.id)==null&&PlayerFitness(p)>=TiredFitness).Select(p=>(p,form:Form(p))).Where(x=>x.form>0).OrderByDescending(x=>x.form).Select(x=>x.p).ToList();
            var shown=injured.Concat(tired).Take(HomeListRows-1).Concat(inForm.Take(2)).Distinct().Take(HomeListRows+1).ToList();
            if(shown.Count==0)shown=squad.OrderByDescending(p=>p.rating+p.development).Take(HomeListRows).ToList();
            foreach(var p in shown){var id=p.id;var injury=Career.Injury(p.id);float fit=PlayerFitness(p);float form=Form(p);
                string state=injury!=null?"Blessé · "+injury.remaining+" j":fit<TiredFitness?"Fatigué":form>=HotForm?"En feu · note "+form.ToString("0.0",French):form>0?"En forme · note "+form.ToString("0.0",French):SquadStatus(p);
                string tone=injury!=null?ToneRed:fit<TiredFitness?ToneOrange:ToneLime;
                var row=ListItem(card,p.name,state,()=>PlayerProfile(id),avatar:PositionShort(p),name:"manager-form-"+id);
                var chev=row.Q<Label>(className:"tl-chevron");var gauge=new VisualElement{pickingMode=PickingMode.Ignore};gauge.AddToClassList("tl-fitness");row.Insert(chev==null?row.childCount:row.IndexOf(chev),gauge);
                Text(gauge,fit.ToString("0")+" %","tl-fitness-value").pickingMode=PickingMode.Ignore;MeterTrack(gauge,fit/100f,tone);}
            Text(card,injured.Count+" blessé(s) · "+tired.Count+" sous "+TiredFitness.ToString("0")+" % de condition","muted");
        }
        const float TiredFitness=75,HotForm=7.5f; // condition en %, note de match sur 10
        // Joueurs épinglés : état en un coup d'oeil et accès direct à la fiche.
        void ManagerFavourites(VisualElement parent)
        {
            var pinned=(Career.favouritePlayers??new System.Collections.Generic.List<string>()).Select(Database.Find).Where(p=>p!=null).Take(6).ToArray();
            var card=Card(parent,"manager-favourites");card.name="manager-favourites";Text(card,"JOUEURS SUIVIS","eyebrow");
            if(pinned.Length==0){Text(card,"Aucun joueur épinglé. Touchez l’étoile dans l’effectif pour suivre un joueur ici.","empty-state");return;}
            foreach(var p in pinned){var id=p.id;bool mine=p.team==Career.club;var row=Button(card,"",()=>PlayerProfile(id));row.AddToClassList("manager-message");row.name="manager-favourite-"+id;
                Text(row,p.name+" · "+FrenchFootballPositions.CompactList(p.positions??new[]{p.position})+" · "+p.age+" ans","manager-message-title").pickingMode=PickingMode.Ignore;
                Text(row,mine?SquadStatus(p)+" · condition "+PlayerFitness(p).ToString("0")+" %":ClubName(p.team)+" · valeur "+Money(p.value),"manager-message-meta").pickingMode=PickingMode.Ignore;}
        }
        void ManagerInbox(VisualElement parent)
        {
            var life=Career.life;var inbox=Card(parent,"manager-inbox");var heading=Row(inbox);Text(heading,"DERNIERS MESSAGES","eyebrow");
            int unread=life.messages.Count(m=>!m.read);Button(heading,"Messagerie · "+unread+" non lu(s)",()=>Navigate("Messages")).name="manager-inbox-open";
            foreach(var msg in life.messages.AsEnumerable().Reverse().Take(3)){
                var button=Button(inbox,"",()=>OpenMessage(msg.id));button.name="manager-message-"+msg.id;button.AddToClassList("manager-message");
                var meta=Text(button,Touchline.Core.Career.Epoch.AddDays(msg.day).ToString("dd MMM",French)+" · "+msg.sender+(msg.read?"":" · NON LU"),"manager-message-meta");meta.name="manager-message-meta-"+msg.id;meta.pickingMode=PickingMode.Ignore;
                Text(button,msg.subject,"manager-message-title").pickingMode=PickingMode.Ignore;
            }
            if(life.messages.Count==0)Text(inbox,"Aucun message pour le moment. Le staff vous écrira au fil de la carrière.","muted");
        }

        void RefreshManagerReadState()
        {
            int unread=Career.life.messages.Count(m=>!m.read);
            var nav=root.Q<Button>("manager-nav-Messages");
            if(nav!=null){nav.EnableInClassList("unread-nav",unread>0);nav.tooltip=unread+" message(s) non lu(s)";var badge=nav.Q<Label>(className:"manager-nav-badge");if(badge!=null){badge.text=unread>99?"99+":unread.ToString();badge.style.display=unread>0?DisplayStyle.Flex:DisplayStyle.None;}}
            var inbox=root.Q<Button>("manager-inbox-open");if(inbox!=null)inbox.text="Messagerie · "+unread+" non lu(s)";
            foreach(var msg in Career.life.messages.AsEnumerable().Reverse().Take(3)){var meta=root.Q<Label>("manager-message-meta-"+msg.id);if(meta!=null)meta.text=Touchline.Core.Career.Epoch.AddDays(msg.day).ToString("dd MMM",French)+" · "+msg.sender+(msg.read?"":" · NON LU");}
        }

        static string PositionShort(PlayerData p)=>FrenchFootballPositions.Short(p.positions!=null&&p.positions.Length>0?p.positions[0]:p.position);
        void ManagerFixtureCard(VisualElement parent,Fixture fixture,bool employed)
        {
            var card=Card(parent,"manager-fixture");card.AddToClassList("tl-card");card.AddToClassList("tl-card-hero");card.name="manager-next-fixture";var life=Career.life;
            bool active=Career.match!=null&&!Career.match.finished;
            bool scheduled=employed&&(fixture!=null||life.nextFixture!=int.MaxValue);
            int day=fixture?.day??life.nextFixture;
            string timing=!employed?"CARRIÈRE":active?"RENCONTRE EN COURS":!scheduled?"PRÉPARATION":day<=life.day?"JOUR DE MATCH":day-life.day==1?"PROCHAIN MATCH · DEMAIN":"PROCHAIN MATCH · DANS "+(day-life.day)+" JOURS";
            var tag=Text(card,timing+(scheduled?" · "+Touchline.Core.Career.Epoch.AddDays(day).ToString("ddd dd MMM",French).ToUpper(French):""),"tl-fixture-tag");tag.AddToClassList("manager-fixture-tag");
            if(!employed){Text(card,"Retrouver un banc","manager-fixture-title");Text(card,"Consultez les postes et les approches des clubs pour poursuivre votre carrière.","muted");Button(card,"Voir les opportunités",()=>Navigate("Carrière")).AddToClassList("primary");return;}
            if(!scheduled&&!active){Text(card,"Construire la préparation","manager-fixture-title");Text(card,"Aucune rencontre à venir. Consultez le calendrier pour organiser la suite.","muted");Button(card,"Ouvrir le calendrier",()=>Navigate("Calendrier")).AddToClassList("primary");return;}
            string home=fixture?.home??Career.club,away=fixture?.away??(active?Career.match.away:opponent);
            int homeSide=home==Career.club?0:1;
            var teams=Row(card,"tl-fixture-teams");teams.AddToClassList("manager-fixture-teams");
            ManagerClub(teams,home,false);Text(teams,active?Career.match.score[homeSide]+" – "+Career.match.score[1-homeSide]:"VS","tl-versus").AddToClassList("manager-versus");ManagerClub(teams,away,true);
            var homeClub=Array.Find(Database.clubs,c=>c.id==home);
            string venue=fixture?.venue;
            if(string.IsNullOrWhiteSpace(venue))venue=homeClub?.stadium;
            string weather="";if(fixture!=null&&Career.world!=null){var w=Career.ForecastFor(fixture,Database);if(w!=null)weather=" · "+w.KindLabel.ToLower(French)+", "+Math.Round(w.temperature)+" °C";}
            Text(card,(fixture?.neutral==true?"Terrain neutre":home==Career.club?"À domicile":"À l’extérieur")+(string.IsNullOrWhiteSpace(venue)?"":" · "+venue)+weather+(fixture==null?" · Rencontre de préparation":" · "+Career.CompetitionName(Database,fixture.league)),"tl-fixture-venue").AddToClassList("manager-context");
            var actions=Row(card,"tl-actions");actions.AddToClassList("manager-card-actions");
            // Match à venir : une touche avance les jours jusqu’au match (arrêt si une décision arrive) au lieu d’une touche par jour.
            if(!active&&day>life.day){var advance=Button(actions,"Jusqu’au prochain événement",AdvanceToMatch);advance.AddToClassList("primary");advance.name="manager-advance-to-match";advance.tooltip="Avancer jour après jour jusqu’au match ; s’arrête si une décision vous attend.";}
            var prepare=Button(actions,active?"Reprendre la rencontre":"Préparer le match",()=>Navigate("Match"));if(active||day<=life.day)prepare.AddToClassList("primary");prepare.name="manager-prepare-match";
            Button(actions,"Préparer la tactique",()=>Navigate("Tactique")).name="manager-prepare-tactics";
            Button(actions,"Rapport sur l’adversaire",()=>{matchLifeTab="Adversaire";Navigate("Vie du match");}).name="manager-opponent-report";
            if(!active){string rival=home==Career.club?away:home;var odds=MatchForecast.Percentages(MatchForecast.Odds(SquadStrength(Career.club),SquadStrength(rival),home==Career.club,fixture?.neutral==true));
                var forecast=Text(actions,"Pronostic : "+odds.win+" % · "+odds.draw+" % · "+odds.loss+" %","tl-forecast");forecast.name="manager-forecast";forecast.tooltip="Victoire · nul · défaite, d’après le niveau des onze les plus forts et le terrain (indicatif).";}
            Text(card,"Dernier résultat : "+life.lastResult,"manager-last-result").AddToClassList("muted");
        }

        void ManagerClub(VisualElement parent,string id,bool away)
        {
            var club=Button(parent,"",()=>{if(Career.world!=null)ClubProfile(id);});club.AddToClassList("tl-team");club.AddToClassList("manager-club");club.EnableInClassList("tl-team-away",away);club.tooltip="Ouvrir la fiche de "+ClubName(id);
            Crest(club,id,ClubName(id)).AddToClassList("manager-fixture-crest");
            var copy=new VisualElement{pickingMode=PickingMode.Ignore};copy.AddToClassList("tl-team-copy");club.Add(copy);
            Text(copy,ClubName(id),"tl-team-name").AddToClassList("manager-club-name");
            int rank=LeagueRank(id);var form=RecentForm(id);
            if(rank>0)Text(copy,rank+(rank==1?"er":"e")+(form.Length>0?" · forme":""),"tl-team-sub");
            if(form.Length>0)FormChips(copy,form);
            foreach(var child in copy.Query<VisualElement>().ToList())child.pickingMode=PickingMode.Ignore;
        }

        void ManagerDecisionCard(VisualElement parent,bool employed)
        {
            var card=Card(parent,"manager-decisions");card.AddToClassList("tl-card");card.name="manager-decisions";
            var head=Row(card,"tl-section-head");Text(head,"À faire aujourd’hui","tl-section-title");var life=Career.life;var tasks=new System.Collections.Generic.List<(string title,string detail,string key,bool urgent,Action open,string tone)>();
            if(!employed){Text(card,"Votre mandat est terminé. Les dossiers médicaux, les budgets et les négociations restent à la charge du club.","muted");Button(card,"Carrière",()=>Navigate("Carrière"));return;}
            void Decision(string title,string detail,string destination,string key,bool warning=false,Action open=null,string tone=null)=>tasks.Add((title,detail,key,warning,open??(destination=="Recrutement"?(Action)OpenRecruitmentAgreements:()=>Navigate(destination)),tone??(warning?ToneRed:ToneOrange)));
            if(Career.match!=null&&!Career.match.finished)Decision("Rencontre en cours","Reprendre là où vous l’avez laissée","Match","match",true,null,ToneLime);
            else if(life.day>=life.nextFixture)Decision("Match aujourd’hui","Composition, causerie et coup d’envoi","Match","match",true,null,ToneLime);
            int medical=life.medical.Count(c=>c.closed<0&&string.IsNullOrEmpty(c.responsibilityEndedReason)&&c.treatment=="pending"&&Career.PlayerMedicalResponsibility(c.player)&&Database.Find(c.player)?.team==Career.club);
            if(medical>0)Decision("Avis médical attendu",medical+" dossier(s) sans protocole choisi","Santé","medical",true);
            if(life.managerBanUntil>life.day)Decision("Suspension du manager","Décisions confiées au staff jusqu’au "+Touchline.Core.Career.Epoch.AddDays(life.managerBanUntil).ToString("dd MMM",French),"Staff et délégation","suspension",true);
            long payroll=Career.Payroll(Database);if(payroll>Career.WageBudget)Decision("Plafond salarial dépassé",Money(Core.Career.MonthlySalary(payroll))+" / mois · plafond "+Money(Core.Career.MonthlySalary(Career.WageBudget))+" / mois. Réduisez les charges ou demandez une révision du budget avant de recruter.","Finances","payroll",true,()=>{financeTab="Budget";Navigate("Finances");});
            if(life.cash<0)Decision("Trésorerie négative",Money(life.cash)+" · examiner les charges et recettes","Finances","cash",true);
            int approved=life.projects.Count(p=>p.status=="approved");
            if(approved>0)Decision("Financement accordé",approved+" projet(s) attendent votre engagement","Infrastructures","facilities");
            int offers=Career.world?.offers.Count(o=>o.status=="accepted"&&!Career.PlayerRetirementEffective(o.player)&&Database.Find(o.player)?.team!="retired"&&(o.destination==null||o.destination==Career.club)&&o.due+7>=life.day)??0;
            if(offers>0)Decision("Accord de principe",offers+" négociation(s) à finaliser","Recrutement","offers");
            var loans=Career.outgoingLoans.Where(o=>o.owner==Career.club&&o.status=="accepted"&&!Career.PlayerRetirementEffective(o.player)&&Database.Find(o.player)?.team!="retired"&&o.due+7>=life.day).ToArray();
            if(loans.Length>0)Decision("Prêts sortants à signer",loans.Length+" accord(s) · première échéance "+AgreementDate(loans.Min(o=>o.due+7)),"Recrutement","outgoing",loans.Min(o=>o.due+7)<=life.day+1);
            var staffOffers=Career.staffOffers.Where(o=>o.club==Career.club&&o.status=="accepted"&&o.due+7>=life.day).ToArray();
            if(staffOffers.Length>0)Decision("Contrats staff à signer",staffOffers.Length+" accord(s) · première échéance "+AgreementDate(staffOffers.Min(o=>o.due+7)),"Staff et délégation","staff",staffOffers.Min(o=>o.due+7)<=life.day+1);
            int integrity=life.investigations.Count(i=>i.status=="pending"&&i.alerted&&string.IsNullOrEmpty(i.response));if(integrity>0)Decision("Alertes internes",integrity+" dossier(s) attendent votre réponse","Coulisses","integrity",true);
            int commercial=Career.world?.sponsors.Count(Career.CanSignCommercialQuote)??0;if(commercial>0)Decision("Partenariats à confirmer",commercial+" proposition(s) · aucun délai imposé","Finances","commercial",false,()=>{financeTab="Partenaires";sponsorSlotTab="Tous";Navigate("Finances");},ToneLime);
            var approaches=Career.approaches.Where(o=>o.status=="open"&&o.club!=Career.club&&o.until>=life.day).ToArray();if(approaches.Length>0)Decision("Approches de clubs",approaches.Length+" offre(s) · première échéance "+AgreementDate(approaches.Min(o=>o.until)),"Carrière","approaches",approaches.Min(o=>o.until)<=life.day+1);
            if(Career.PendingNationalFixture()!=null)Decision("Match de sélection","Un match de sélection vous attend aujourd’hui","Sélection","national",true,()=>{nationalTab="Calendrier";Navigate("Sélection");});
            var promises=life.players.Where(p=>p.promiseUntil>=life.day&&!Career.PlayerPromiseFulfilled(p.id)).OrderBy(p=>p.promiseUntil).ToArray();if(promises.Length>0)Decision("Engagements de temps de jeu",promises.Length+" promesse(s) · première échéance "+AgreementDate(promises[0].promiseUntil),"Messages","promises",promises[0].promiseUntil<=life.day+7,()=>Conversation(promises[0].id));
            // Registre des promesses (titulaire, départ, recrue...) et parole du manager : une touche ouvre l’humeur du vestiaire, où elles se suivent.
            var word=Career.TodayOpenPromises();if(word!=null)Decision(word.count>1?word.count+" promesses à tenir":"Promesse à tenir",(Database.Find(word.firstPlayer)?.name??"Un joueur")+" · échéance "+AgreementDate(word.firstDue)+" · "+word.word+" ("+Mathf.RoundToInt(word.score)+" / 100)","Vestiaire","word",word.urgent,()=>{lockerTab="Humeur";Navigate("Vestiaire");});
            // Marché : mouvements de la semaine dans le championnat, une touche ouvre la liste des mouvements.
            if(Career.world!=null){var moves=Career.TodayMarketMoves(Database);if(moves.Count>0){var m=moves[0];Decision(moves.Count>1?moves.Count+" mouvements sur le marché":"Mouvement sur le marché",m.name+" : "+ClubName(m.from)+" → "+ClubName(m.to)+(m.loan?" (prêt)":m.fee>0?" · "+Money(m.fee):""),"Recrutement","market",false,()=>OpenMarketLists(MarketListMoves),ToneBlue);}}
            var stories=Career.OpenStories().OrderBy(e=>e.due).ToArray();if(stories.Length>0)Decision(stories[0].title+(stories.Length>1?" · +"+(stories.Length-1):""),"Réponse attendue avant le "+Touchline.Core.Career.Epoch.AddDays(stories[0].due).ToString("dd MMM",French),"Messages","story",stories[0].kind=="ultimatum"||stories[0].due-life.day<=1);
            int unread=life.messages.Count(m=>!m.read);
            if(unread>0){var latest=life.messages.LastOrDefault(m=>!m.read);Decision(unread==1?"1 message non lu":unread+" messages non lus",latest==null?"Messages du staff et des joueurs":latest.sender+" · "+latest.subject,"Messages","inbox",false,null,ToneBlue);}
            var injured=life.players.Select(p=>Career.Injury(p.id)).Where(c=>c!=null&&Database.Find(c.player)?.team==Career.club).OrderBy(c=>c.remaining).ToArray();
            if(injured.Length>0)Decision(injured.Length+(injured.Length>1?" joueurs blessés":" joueur blessé"),"Retour estimé : "+string.Join(", ",injured.Take(3).Select(c=>c.remaining+" j"))+(injured.Length>3?"…":""),"Santé","injuries",false,null,ToneRed);
            var expiring=ExpiringContracts().OrderBy(c=>c.until).ToArray();
            if(expiring.Length>0){var first=Database.Find(expiring[0].player);Decision(expiring.Length>1?expiring.Length+" contrats à prolonger":"Contrat à prolonger",(first?.name??"Un joueur")+" · fin le "+AgreementDate(expiring[0].until),"Fins de contrat","contracts",expiring[0].until<=life.day+ExpiringContractDays/2,()=>{if(first!=null&&expiring.Length==1){profileStartTab="Contrat";PlayerProfile(first.id);}else{contractsTab="Mes joueurs";Navigate("Fins de contrat");}},ToneOrange);}
            if(Career.world!=null){var press=Career.Conference("before");if(press.Available&&press.fixture!=null)Decision("Conférence de presse","Avant "+ClubName(press.fixture.home==Career.club?press.fixture.away:press.fixture.home),"Presse","press",false,null,ToneBlue);}
            var (shown,hidden)=TodayPlan.Pick(tasks,t=>t.urgent,HomeTaskLimit,homeAllTasks);
            foreach(var t in shown){KitTask(card,t.title,t.detail,t.urgent,t.tone,t.open,"manager-decision-"+t.key);TodayQuickRow(card,t.key);}
            if(tasks.Count==0){Text(card,"Aucune décision urgente détectée","manager-all-clear");Text(card,"Rien ne vous retient : avancez d’un jour ou préparez la suite.","muted");}
            if(hidden>0||homeAllTasks&&tasks.Count>HomeTaskLimit){var more=Button(card,hidden>0?"Voir les "+hidden+" autres":"Réduire la liste",()=>{homeAllTasks=hidden>0;Build();});more.AddToClassList("tl-link");more.name="manager-decisions-more";}
        }

        // Gestes rapides sous une tâche : une touche règle la décision sur place (règles : Core/Management/TodayDesk.cs).
        // Sans argent en jeu le geste s'applique tout de suite ; sinon une confirmation rappelle le montant.
        void TodayQuickRow(VisualElement card,string key)
        {
            var quicks=Career.TodayQuicks(Database,key);if(quicks.Count==0)return;
            var row=Row(card,"kit-task-quicks");row.name="manager-quick-"+key;
            foreach(var q in quicks){var quick=q;var b=Button(row,quick.label,()=>RunTodayQuick(quick));b.name="manager-quick-"+key+"-"+quick.choice;b.AddToClassList("kit-task-quick");b.EnableInClassList("primary",quick.primary);}
        }
        void RunTodayQuick(TodayQuick quick)
        {
            void Apply()
            {
                int[] unread=quick.key==Core.Career.TodayInbox?Career.life.messages.Where(m=>!m.read).Select(m=>m.id).ToArray():null;string done=null;
                RunDecision(()=>done=Career.ResolveToday(Database,quick.key,quick.choice));if(done==null)return;
                if(unread!=null)ToastUndo(done,()=>{Career.RestoreUnread(unread);SaveSoon();Build();});else Toast(done);
            }
            if(quick.confirm!=null)Confirm(quick.label,quick.confirm,Apply);else Apply();
        }

        const int HomeTaskLimit=5;bool homeAllTasks; // tâches affichées d’emblée ; les urgentes le sont toujours
        void ManagerMetric(VisualElement parent,string label,string value,string detail,string destination,bool warning)
        {
            var button=Button(parent,"",()=>Navigate(destination));button.AddToClassList("manager-metric");button.AddToClassList("tl-tile");button.EnableInClassList("manager-metric-warning",warning);button.EnableInClassList("tl-warning",warning);
            Text(button,label,"eyebrow").pickingMode=PickingMode.Ignore;Text(button,value,"manager-metric-value").pickingMode=PickingMode.Ignore;Text(button,detail+"  ›","manager-metric-detail").pickingMode=PickingMode.Ignore;
        }
    }
}
