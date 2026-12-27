using System;
using System.Linq;
using System.Globalization;
using UnityEngine;
using UnityEngine.UIElements;
using Touchline.Core;

namespace Touchline
{
    public sealed partial class TouchlineApp
    {
        static readonly CultureInfo French=CultureInfo.GetCultureInfo("fr-FR");
        bool compact;string inboxFilter="Tous";
        static string Money(long value)=>Math.Abs(value)>=1000000?(value/1000000f).ToString("0.00",French)+" M€":value.ToString("N0",French)+" €";
        static Label Text(VisualElement parent,string text,string cls="body-text"){var l=new Label(text);l.AddToClassList(cls);parent.Add(l);return l;}
        static VisualElement Card(VisualElement parent,string cls=""){var c=new VisualElement();c.AddToClassList("card");if(cls!="")c.AddToClassList(cls);parent.Add(c);return c;}
        // Pastilles du menu : messages non lus, blessés, contrats à moins de six mois.
        int NavigationBadge(string id)
        {
            var life=Career.life;if(life==null)return 0;
            switch(id){
                case "Messages":return life.messages.Count(m=>!m.read);
                case "Santé":return life.players.Count(p=>Career.Injury(p.id)!=null);
                case "Fins de contrat":return ExpiringContracts().Count();
                default:return 0;}
        }
        const int ExpiringContractDays=183; // « six derniers mois » de contrat
        System.Collections.Generic.IEnumerable<Employment> ExpiringContracts()=>Career.world?.contracts.Where(c=>c.club==Career.club&&c.until>=Career.life.day&&c.until-Career.life.day<=ExpiringContractDays&&Database.Find(c.player)?.team==Career.club)??Enumerable.Empty<Employment>();
        void MoreMenu()=>ClubDirectory();
        void RunDecision(Action action)=>RunDecision(action,Message);
        bool deferNextSave;
        void RunDecision(Action action,Action<string> onError){try{action();Career.ApplyLife(Database);if(deferNextSave){deferNextSave=false;QueuePreferenceSave();}else SaveSoon();if(!delegatingMatch){Build();PlayPendingShowcase();}}catch(Exception e){onError(FriendlyError(e));}}
        // Match de sélection : la sortie du match mène au calendrier de la sélection (résultat, Elo), pas au bureau du club.
        bool NationalMatchLive=>Career.match!=null&&!Career.match.finished&&Career.match.homeSquad.Count>0;
        static string FinishedMatchExit(MatchState m)=>m.homeSquad.Count>0?"Retour à la sélection":"Retour au club";
        void LeaveFinishedMatch(){if(Career.match?.homeSquad.Count>0){nationalTab="Calendrier";Navigate("Sélection");}else Navigate("Club");}
        void CloseFinishedMatch(){if(Career.match?.finished!=true)return;bool national=Career.match.homeSquad.Count>0;Career.RecordMatch(Database);if(!national)Career.lineup=Career.match.actors.Where(p=>p.side==0).OrderBy(p=>p.slot).Select(p=>p.id).ToArray();Career.match=null;if(arena!=null)Destroy(arena.gameObject);arena=null;}
        void ContinueDay()
        {
            if(Time.unscaledTime<continueAllowedAt)return;continueAllowedAt=Time.unscaledTime+.4f;
            try{CloseFinishedMatch();int before=Career.life.serial;Career.AdvanceDay(Database);newMessageIds=Career.life.messages.Where(m=>m.id>before).Select(m=>m.id).ToArray();NotifyInForeground(before);RecordNavigation("Club");page="Club";SaveSoon();Build();var go=root.Q<Button>("manager-continue");if(go!=null){go.SetEnabled(false);go.schedule.Execute(()=>go.SetEnabled(true)).StartingIn(400);}PlayPendingShowcase();}
            catch(Exception e){Message(FriendlyError(e));if(Career.life.day>=Career.life.nextFixture)Button(modal.Q(className:"modal-panel"),"Préparer le match",()=>Navigate("Match"));else if(Career.PendingNationalFixture()!=null)Button(modal.Q(className:"modal-panel"),"Match de sélection",()=>{CloseModal();nationalTab="Calendrier";Navigate("Sélection");});}
        }
        void AdvanceToMatch()
        {
            if(Time.unscaledTime<continueAllowedAt)return;continueAllowedAt=Time.unscaledTime+.4f;
            string failure=null;SimulationSummary summary=null;
            try{CloseFinishedMatch();int before=Career.life.serial;summary=Career.SimulateUntilImportant(Database,PhoneShortcuts.MaxAdvanceDays);
                newMessageIds=Career.life.messages.Where(m=>m.id>before).Select(m=>m.id).ToArray();NotifyInForeground(before);}
            catch(Exception e){failure=FriendlyError(e);}
            RecordNavigation("Club");page="Club";SaveSoon();Build();
            if(failure!=null){Message(failure);if(Career.PendingNationalFixture()!=null)Button(modal.Q(className:"modal-panel"),"Match de sélection",()=>{CloseModal();nationalTab="Calendrier";Navigate("Sélection");});}
            else if(summary!=null&&summary.days>0)SimulationSummaryModal(summary);
            else if(!PlayPendingShowcase()&&Career.life.day>=Career.life.nextFixture)Navigate("Match");
        }
        void StartCareerMatch(bool delegated,bool quick=false)
        {
            if(Career.life.nextFixture==int.MaxValue)throw new InvalidOperationException("Aucune rencontre programmée. Continuez la préparation depuis Calendrier.");
            if(Career.life.day<Career.life.nextFixture)throw new InvalidOperationException("Le prochain match est prévu le "+Touchline.Core.Career.Epoch.AddDays(Career.life.nextFixture).ToString("dd MMMM",French)+". Utilisez Continuer pour avancer jour par jour.");
            if(Career.life.managerBanUntil>Career.life.day&&!delegated)throw new InvalidOperationException("Votre suspension impose de déléguer cette rencontre à l’adjoint.");
            CloseFinishedMatch();if(Career.world!=null){if(Career.world.managerStatus!="employed")throw new InvalidOperationException("Vous devez retrouver un poste.");var fixture=Career.NextFixture();if(fixture==null||fixture.day>Career.life.day)throw new InvalidOperationException("Aucun match prévu aujourd’hui.");opponent=fixture.home==Career.club?fixture.away:fixture.home;Career.world.activeFixture=fixture.id;}
            using(QaProbe.Stage("match.prepareLineup"))Career.PrepareLineup(Database);MatchSimulation simulation;using(QaProbe.Stage("match.create"))simulation=MatchSimulation.Create(Database,Career,opponent,VisualValidation?731:QaProbe.Requested&&QaProbe.IntValue("-qa-seed",0)!=0?unchecked((uint)QaProbe.IntValue("-qa-seed",0)):unchecked((uint)DateTime.UtcNow.Ticks),2700);Career.match=simulation.State;using(QaProbe.Stage("match.context"))Career.ApplyMatchContext(simulation);
            if(delegated){page="Match";CreateArena(simulation);SaveSoon();Build();if(quick)QuickMatchRun(simulation);else DelegateMatch(simulation);return;}
            else{
                // Arène construite sur plusieurs images derrière un écran « Préparation du match » ; la page Match s'ouvre à la fin.
                deferNextSave=true;var loading=Modal("Préparation du match");Text(loading,"Mise en place du stade, des joueurs et des tribunes…","muted");
                StartCoroutine(CreateArenaSteps(simulation,()=>{CloseModal();page="Match";bool direct=lobbyKickoff;lobbyKickoff=false;if(Career.world!=null){ApplyLobbyTalk();arena.Paused=true;presentationPending=!direct;}Build();if(direct&&arena!=null)arena.Paused=false;QueuePreferenceSave();}));
            } // RunDecision fait la sauvegarde (différée, hors de l'image de construction de l'arène) puis Build : une seule fois au lieu de deux
        }
        void Dashboard()=>ManagerDashboard();
        static void Metric(VisualElement parent,string label,string value,string detail){var c=Card(parent,"metric-card");Text(c,label,"eyebrow");Text(c,value,"metric-value");Text(c,detail,"muted");}
        void Messages()=>InboxWorkspace();
        void OpenMessage(int id)=>OpenMessageThread(id);
        void ContactPicker()=>InboxContactPicker();
        void Conversation(string id)=>PlayerConversationWorkspace(id);
        // Blessés triés par date de retour ; la décision se prend sur la carte, avec ses conséquences écrites.
        void Medical()
        {
            UseLockerStyles();
            var s=Scroll(content);s.name="medical-workspace";
            var active=stableOrder.Apply("medical",Career.life.medical.Where(c=>c.closed<0&&string.IsNullOrEmpty(c.responsibilityEndedReason)&&Career.PlayerMedicalResponsibility(c.player)&&Database.Find(c.player)?.team==Career.club).OrderBy(c=>c.remaining),c=>c.id.ToString());
            StatStrip(s,"medical-stats",("dossiers actifs",active.Count.ToString(),null),("à décider",active.Count(c=>c.treatment=="pending").ToString(),null),("pôle médical",Career.Level("medical")+" / 5",null));
            var grid=new VisualElement{name="medical-grid"};grid.AddToClassList("lk-grid");grid.EnableInClassList("lk-two",shellPlan.twoPane);s.Add(grid);
            foreach(var c in active){
                var card=Card(grid);card.name="medical-"+c.player;var id=c.player;
                Text(card,Database.Find(c.player).name,"section-title");
                Text(card,"Retour estimé dans "+c.remaining+" j ("+Touchline.Core.Career.Epoch.AddDays(Career.life.day+c.remaining).ToString("dd MMM",French)+")","status-warning");
                Text(card,c.diagnosis);Text(card,c.treatment=="pending"?"Le staff attend votre décision":"Protocole : "+Treatment(c.treatment),"muted");
                MedicalOptions(card,c,true);
                var detail=Button(card,"Consulter / décider",()=>MedicalDetail(id));detail.name="medical-detail-"+c.player;
            }
            if(active.Count==0)Text(Card(grid),"Aucune blessure en cours. Le staff vous écrira dès qu’un joueur a besoin d’un suivi.","empty-state");
            var external=Career.life.medical.Where(c=>c.closed<0&&(!string.IsNullOrEmpty(c.responsibilityEndedReason)||!Career.PlayerMedicalResponsibility(c.player)||Database.Find(c.player)?.team!=Career.club)).Reverse().ToArray();
            if(external.Length>0){Heading(s,"Dossiers conservés hors effectif");foreach(var c in external){var card=Card(s);Text(card,Database.Find(c.player)?.name??"Joueur non disponible","section-title");Text(card,c.diagnosis);Text(card,"Dossier historique : votre staff n’actualise plus ce suivi. Aucune guérison ni date de reprise n’est déduite.","muted");Button(card,"Consulter l’historique",()=>MedicalDetail(c.player));}}
            Heading(s,"Retours récents");foreach(var c in Career.life.medical.Where(c=>c.closed>=0).Reverse().Take(8)){var r=Row(s,"list-row");Text(r,Database.Find(c.player)?.name+" · "+c.diagnosis);Text(r,"Reprise le "+Touchline.Core.Career.Epoch.AddDays(c.closed).ToString("dd MMM",French),"muted");}
        }
        // Décisions ouvertes pour une blessure : une touche, la conséquence sous le bouton. Confirmation seulement si de l'argent est engagé.
        void MedicalOptions(VisualElement parent,MedicalCase c,bool named)
        {
            void Option(string key,string label,string consequence,Action action,bool enabled,bool primary)
            {
                var box=new VisualElement();box.AddToClassList("lk-option");parent.Add(box);
                var b=PlayerManagementButton(box,label,action);b.name="medical-"+key+"-"+(named?c.id.ToString():"sheet-"+c.id);if(primary)b.AddToClassList("primary");b.SetEnabled(enabled&&PlayerManagementAvailable);Text(box,consequence);
            }
            if(c.treatment=="pending")Option("conservative","Soins conservateurs","La récupération commence aujourd’hui, sans coût (sans réponse, le staff les engage après deux jours). Confiance du joueur +1.",()=>RunDecision(()=>Career.Treat(Database,c.id,"conservative")),true,true);
            if(c.surgery&&c.treatment!="surgery"&&Career.life.day-c.opened<=10){
                var cost=Money(Math.Max(2500,Career.life.revenue/15000));
                Option("surgery","Retenir l’intervention",(c.consent?"":"Le joueur refuse l’intervention. ")+"55 à 80 jours de rééducation (estimation actuelle : "+c.remaining+" j). Coût : "+cost+".",()=>Confirm("Intervention proposée","Engager l’intervention avec l’accord du joueur et le suivi du staff ? Coût : "+cost+".",()=>RunDecision(()=>Career.Treat(Database,c.id,"surgery"))),c.consent,false);
            }
            if(c.injection&&c.reliefUntil<0){
                var cost=Money(Math.Max(200,Career.life.revenue/200000));
                Option("injection","Demander la prise en charge antalgique",(c.remaining>7?"Possible à 7 jours du retour. ":c.consent?"":"Le joueur refuse. ")+"Disponible jusqu’au lendemain, guérison inchangée, 28 % d’aggravation s’il joue. Coût : "+cost+", confiance du joueur -2.",()=>Confirm("Disponibilité temporaire","Cette décision ne guérit pas la blessure. Confirmer l’option validée par le staff ? Coût : "+cost+".",()=>RunDecision(()=>Career.Treat(Database,c.id,"injection"))),c.consent&&c.remaining<=7,false);
            }
        }
        static string Treatment(string t)=>t=="surgery"?"Intervention et rééducation":t=="injection"?"Antalgie temporaire":t=="conservative"?"Soins conservateurs":"À décider";
        void MedicalDetail(string id)
        {
            var player=Database.Find(id);bool responsible=Career.PlayerMedicalResponsibility(id)&&player?.team==Career.club;
            var c=responsible?Career.Injury(id):Career.life.medical.LastOrDefault(m=>m.player==id);var panel=Modal("Dossier · "+(player?.name??"Joueur non disponible"));panel.name="medical-player-detail";
            if(c==null&&responsible){var previous=Career.life.medical.LastOrDefault(m=>m.player==id&&!string.IsNullOrEmpty(m.responsibilityEndedReason));if(previous!=null){c=previous;responsible=false;}}
            if(!responsible){var history=Scroll(panel);Text(history,"Dossier historique hors effectif","section-title");Text(history,"Votre staff n’actualise plus ce suivi. Aucune guérison ni date de reprise n’est déduite.","notice");if(c!=null){if(!string.IsNullOrEmpty(c.responsibilityEndedReason))Text(history,"Fin de responsabilité constatée le "+Touchline.Core.Career.Epoch.AddDays(c.responsibilityEndedDay).ToString("dd MMM yyyy",French)+" · "+(c.responsibilityEndedReason=="retirement"?"retraite effective":"sortie du suivi club"),"muted");Text(history,c.diagnosis);Text(history,"Dernière estimation conservée : "+c.remaining+" jours, non actualisée par votre club.","muted");Text(history,"Protocole enregistré : "+Treatment(c.treatment),"muted");}else Text(history,"Aucun dossier médical n’a été conservé pour ce joueur.");return;}
            if(c==null){Text(panel,"Le joueur est disponible. Le retour peut nécessiter une reprise progressive.");return;}
            UseLockerStyles();panel.AddToClassList("lk-sheet");var s=Scroll(panel);s.AddToClassList("lk-scroll");Text(s,c.diagnosis,"section-title");Text(s,c.remaining+" jours d’absence estimés","medical-duration");Text(s,"Protocole : "+Treatment(c.treatment)+". Réévaluation possible selon l’évolution.");Text(s,c.consent?"Le joueur accepte les options validées par le staff.":"Le joueur ne consent pas à une intervention. Poursuite des soins conservateurs.","muted");
            MedicalOptions(s,c,false);
            if(!c.injection)Text(s,"L’infiltration n’est pas proposée pour cette lésion.","muted");Text(s,"Les diagnostics, durées et risques sont des paramètres de simulation, pas des recommandations médicales.","footnote");
        }
        void Facilities()
        {
            var s=Scroll(content);s.name="facility-workspace";Text(s,"Trésorerie "+Money(Career.life.cash)+" · Deux projets simultanés maximum","muted");var grid=Row(s,"facility-grid");
            foreach(var f in Career.life.facilities){var card=Card(grid,"facility-card");Text(card,f.kind=="training"?"01 / PERFORMANCE":f.kind=="medical"?"02 / SANTÉ":f.kind=="academy"?"03 / AVENIR":"04 / ACCUEIL","eyebrow");Text(card,Core.Career.FacilityName(f.kind),"section-title");Text(card,"NIVEAU "+f.level+" / 5","facility-level");var progress=new ProgressBar{lowValue=0,highValue=5,value=f.level};card.Add(progress);
                Text(card,f.kind=="training"?"Accélère la progression : +"+Mathf.RoundToInt((Career.TrainingFacilityGrowth()-1)*100)+" % aujourd’hui, +"+Mathf.RoundToInt(Core.Career.TrainingGrowthPerLevel*100)+" % par niveau.":f.kind=="stadium"?Career.StadiumSeats().ToString("N0",French)+" places"+(f.level<5?" → "+Career.StadiumSeatsNextLevel().ToString("N0",French)+" au niveau suivant (recettes de billetterie en hausse).":" (niveau maximal)."):f.kind=="medical"?"Améliore la récupération et réduit le risque à l’entraînement.":f.kind=="academy"?"Renforce le développement des joueurs de moins de 24 ans.":"Augmente les recettes d’accueil des rencontres.","muted");
                var project=Career.life.projects.LastOrDefault(p=>p.kind==f.kind&&new[]{"requested","approved","building"}.Contains(p.status));
                if(project!=null){Text(card,project.status=="requested"?"Demande au propriétaire • réponse le "+Touchline.Core.Career.Epoch.AddDays(project.due).ToString("dd MMM",French):project.status=="approved"?"Accord : le propriétaire couvre "+Money(project.contribution):"Travaux en cours • livraison le "+Touchline.Core.Career.Epoch.AddDays(project.due).ToString("dd MMM",French),"status-warning");if(project.status=="approved")Button(card,"Engager ma part · "+Money(project.cost-project.contribution),()=>RunDecision(()=>Career.StartApprovedProject(f.kind))).AddToClassList("primary");}
                else if(f.level<5){Text(card,"Prochain niveau : "+Money(Career.ProjectCost(f.kind)),"project-price");Text(card,(30*(f.level+1)+(f.kind=="stadium"?60:0))+" jours de travaux","muted");Button(card,"Demander au propriétaire",()=>RunDecision(()=>Career.RequestProject(f.kind,true)));Button(card,"Financer avec le club",()=>Confirm("Investissement du club",Core.Career.FacilityName(f.kind)+" : engager "+Money(Career.ProjectCost(f.kind))+" ?",()=>RunDecision(()=>Career.RequestProject(f.kind,false))));}
            }
            var journal=new Foldout{text="Journal financier",value=false,name="facility-ledger"};s.Add(journal);
            Text(journal,"Revenus de référence : "+Money(Career.life.revenue)+" / an · "+Career.life.financeSource+". La trésorerie et les coûts des projets sont des paramètres de carrière estimés.","footnote");foreach(var entry in Career.life.ledger.AsEnumerable().Reverse().Take(16)){var row=Row(journal,"list-row");Text(row,Touchline.Core.Career.Epoch.AddDays(entry.day).ToString("dd MMM",French)+" · "+entry.label);Text(row,Money(entry.amount),entry.amount<0?"negative":"positive");}
        }
        void SuspendedPanel(){Heading(content,"Décisions déléguées");Text(content,"Votre suspension court jusqu’au "+Touchline.Core.Career.Epoch.AddDays(Career.life.managerBanUntil).ToString("dd MMM",French)+". Continuer reste disponible ; l’adjoint dispute les rencontres.");}
        void Integrity()
        {
            var page=Scroll(content);page.name="integrity-workspace";page.AddToClassList("cr-page");var (s,files)=SplitColumns(page,"integrity-columns");Text(s,"CHOIX, PRESSION ET INTÉGRITÉ","eyebrow");Heading(s,"Zone grise");Text(s,"Intrigues fictives : pression d’intermédiaires, alertes internes et responsabilité du manager. Vos décisions ont un coût, modifient la confiance et peuvent conduire à une enquête.","notice");
            var governance=Card(s,"scout-summary");Text(governance,"Gouvernance et prévention","section-title");Text(governance,"Un contrôle indépendant peut réduire progressivement la suspicion et restaurer la confiance. Il ne ferme aucune enquête ni n’annule les sanctions.","muted");Button(governance,"Financer un contrôle indépendant · "+Money(Career.IntegrityReviewCost),()=>RunDecision(()=>Career.ReviewIntegrity())).SetEnabled(Career.life.day>=Career.integrityReviewUntil);
            var toggle=new Toggle("Activer les scénarios de pratiques interdites"){value=Career.life.corruptionEnabled};s.Add(toggle);toggle.RegisterValueChangedCallback(e=>RunDecision(()=>Career.life.corruptionEnabled=e.newValue));Text(s,"Désactiver ferme les nouvelles propositions ; les enquêtes déjà ouvertes continuent.","muted");
            var stats=Row(s,"metric-grid");Metric(stats,"SUSPICION",Career.life.suspicion.ToString("0")+" %","Risque cumulé");Metric(stats,"RÉPUTATION",Career.life.reputation.ToString("0")+" / 100","Image du club");
            if(Career.life.corruptionEnabled){var card=Card(s);Text(card,"Dopage","section-title");Text(card,"Un dossier individuel abstrait : bénéfice physique faible et temporaire, refus possible, confiance dégradée. Une enquête peut entraîner une amende, un problème de santé et une suspension de 90 jours. Aucun produit ou protocole réel n’est détaillé.");var people=Database.Squad(Career.club).Where(p=>Career.Available(p.id)).ToList();if(people.Count>0){var picker=new DropdownField("Joueur",people.Select(p=>p.name).ToList(),0);card.Add(picker);Button(card,"Ouvrir le dossier · "+Money(Math.Max(5000,Career.life.revenue/2000)),()=>Confirm("Scénario de dopage", "Coût immédiat, résultat incertain et enquête possible. Confirmer ce choix de jeu ?",()=>RunDecision(()=>Career.StartScheme("doping",people[picker.index].id))));}
                var fixing=Card(s);Text(fixing,"Achat de match","section-title");Text(fixing,"Un intermédiaire fictif propose une influence limitée sur une seule rencontre. Refus fréquent ; aucune victoire assurée. Les fonds sont perdus même en cas de refus, et le risque disciplinaire demeure.");Button(fixing,"Ouvrir le dossier · "+Money(Math.Max(5000,Career.life.revenue/250)),()=>Confirm("Scénario d’achat de match","Engager ces fonds et accepter les conséquences possibles ?",()=>RunDecision(()=>Career.StartScheme("fixing"))));Text(s,"Un dossier tous les 30 jours au maximum, sans cumul. La probabilité d’une sanction augmente avec la suspicion. Les sanctions sont des règles de jeu simplifiées.","footnote");}
            ExtendedIntegrityCards(s);Heading(files,"Dossiers et enquêtes");if(Career.life.investigations.Count==0)Text(files,"Aucun dossier ouvert.","muted");foreach(var c in Career.life.investigations.AsEnumerable().Reverse()){var card=Card(files);Text(card,Core.Career.SchemeName(c.kind),"section-title");Text(card,c.status=="pending"?"Enquête possible / dossier en cours":c.status=="sanctioned"?"Sanction prononcée":"Classé sans sanction");Text(card,"Ouvert le "+Touchline.Core.Career.Epoch.AddDays(c.opened).ToString("dd MMM",French),"muted");if(c.status=="pending"&&c.alerted&&string.IsNullOrEmpty(c.response)){Text(card,"Une alerte interne attend votre réponse.","notice");Button(card,"Protéger le témoin · "+Money(Math.Max(1000,Career.life.revenue/10000)),()=>RunDecision(()=>Career.RespondIntegrity(c.opened,"protect")));Button(card,"Reconnaître les faits",()=>RunDecision(()=>Career.RespondIntegrity(c.opened,"cooperate")));Button(card,"Ne pas intervenir",()=>RunDecision(()=>Career.RespondIntegrity(c.opened,"ignore")));}}
        }
    }
}
