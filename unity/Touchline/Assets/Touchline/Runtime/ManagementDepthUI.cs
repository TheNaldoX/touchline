using System;
using System.Collections.Generic;
using System.Linq;
using Touchline.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Touchline
{
    // Écran « Vestiaire » : entraînement planifié, humeur et promesses, presse, contrats (Core/Management/*).
    public sealed partial class TouchlineApp
    {
        string lockerTab="Entraînement";
        static readonly string[] LockerTabs={"Bureau","Entraînement","Humeur","Groupe","Presse","Contrats"};
        static readonly string[] WeekdayNames={"Lundi","Mardi","Mercredi","Jeudi","Vendredi","Samedi","Dimanche"};
        static readonly string[] ProgressCategories={"physical","technical","mental","defending"};
        static string CategoryLabel(string c)=>c switch{"physical"=>"Physique","technical"=>"Technique","mental"=>"Mental","defending"=>"Défense","goalkeeping"=>"Gardien","setpieces"=>"Coups de pied arrêtés","rating"=>"Note",_=>c};

        VisualElement lockerHost;
        bool TrainingDelegationRequested=>Career.life.staff?.training==true;
        bool TrainingDelegated=>TrainingDelegationRequested&&Career.Staff("fitness").wage>0;
        bool TrainingLocked=>Career.match!=null&&!Career.match.finished;
        // Raccourci de l'accueil, du calendrier et des conversations vers la charge d'entraînement.
        void OpenTraining(){lockerTab="Entraînement";Navigate("Vestiaire");}

        void LockerRoomPage()
        {
            UseLockerStyles();
            var tabs=new VisualElement{name="locker-tabs"};tabs.AddToClassList("lk-tabs");content.Add(tabs);
            foreach(var tab in LockerTabs){var captured=tab;var b=Button(tabs,tab,()=>ShowLockerTab(captured));b.name="locker-tab-"+tab;b.EnableInClassList("active",lockerTab==tab);}
            lockerHost=new VisualElement{name="locker-host"};lockerHost.AddToClassList("lk-body");content.Add(lockerHost);
            FillLockerTab();
        }
        // Changer d'onglet ne reconstruit que la zone sous les onglets ; chaque onglet garde sa position.
        void ShowLockerTab(string tab)
        {
            if(tab==lockerTab)return;
            RememberScrolls(ScrollPageKey,ScrollFormat);lockerTab=tab;stableOrder.Forget();
            foreach(var b in root.Q("locker-tabs").Query<Button>().ToList())b.EnableInClassList("active",b.name=="locker-tab-"+tab);
            FillLockerTab();builtScrollKey=ScrollPageKey;RestoreScrolls(builtScrollKey);
        }
        void FillLockerTab()
        {
            lockerHost.Clear();
            var s=Scroll(lockerHost);s.name="locker-workspace";s.AddToClassList("lk-scroll");
            if(Career.world==null||Career.life==null){Text(s,"Le vestiaire s’ouvre avec une carrière en cours.","empty-state");return;}
            Career.EnsureManagement();
            switch(lockerTab){
                case "Bureau":CoachOfficePage(s);break;
                case "Humeur":LockerMood(s);break;
                case "Groupe":LockerGroup(s);break;
                case "Presse":LockerPress(s);break;
                case "Contrats":LockerContracts(s);break;
                default:LockerTraining(s);break;
            }
        }

        // Charge et thème de la prochaine journée (déplacés depuis l'accueil).
        void TrainingLoadCard(VisualElement s)
        {
            var life=Career.life;bool employed=Career.world.managerStatus=="employed",requested=TrainingDelegationRequested,delegated=TrainingDelegated;
            bool editable=employed&&!delegated&&!TrainingLocked&&life.managerBanUntil<=life.day;
            var card=SectionCard(s,"La charge du groupe",null,null,"training-load");
            Text(card,delegated?"Entraînement délégué au préparateur : le staff ajuste la charge selon la condition et le prochain match.":requested?"Délégation inactive · poste de préparateur vacant. Vous réglez la charge en attendant.":"Vous définissez la charge d’entraînement.","muted");
            float fitness=life.players.Count==0?100:(float)life.players.Average(p=>p.fitness);
            Text(card,"Condition moyenne : "+fitness.ToString("0")+" % · "+life.players.Count(p=>p.fitness<75)+" joueur(s) sous 75 %","body-text");
            Text(card,"Charge","lk-caption");
            Segments(card,"manager-training-load",TrainingLoadLabels,TrainingLoadIndex,i=>RunDecision(()=>{if(TrainingLocked)throw new InvalidOperationException("Terminez la rencontre.");if(life.managerBanUntil>life.day)throw new InvalidOperationException("L’adjoint gère la charge pendant votre suspension.");life.training=TrainingLoadCodes[i];}),i=>"manager-training-load-"+i,editable);
            Text(card,"Récupération : retrouver de la fraîcheur. Intensif : davantage de travail, avec un risque de blessure accru.","footnote");
            Text(card,"Thème collectif","lk-caption");
            var codes=Core.Career.TrainingFocuses;
            Segments(card,"manager-training-focus",codes.Select(Core.Career.TrainingFocusLabel).ToArray(),Array.IndexOf(codes,Career.TrainingFocus),i=>RunDecision(()=>Career.SetTrainingFocus(codes[i])),i=>"manager-training-focus-"+codes[i],editable);
            Career.TrackPreparation();
            Text(card,"Familiarité "+Career.tactic.formation+" : "+Mathf.RoundToInt(Career.TacticalFamiliarity())+" % · cohésion du onze : "+Mathf.RoundToInt(Career.Cohesion(Career.lineup))+" % · "+Core.Career.TrainingFocusHint(Career.TrainingFocus),"muted").name="manager-preparation";
            var actions=Row(card,"lk-actions");Button(actions,"Travail individuel",TrainingSheet).name="manager-individual-training";Button(actions,"Staff et délégation",()=>Navigate("Staff et délégation"));Button(actions,"Santé",()=>Navigate("Santé"));
        }
        static readonly string[] TrainingLoadCodes={"rest","balanced","heavy"};
        static readonly string[] TrainingLoadLabels={"Récupération","Équilibré","Intensif"};
        int TrainingLoadIndex=>Career.life.training=="rest"?0:Career.life.training=="heavy"?2:1;

        void LockerTraining(VisualElement s)
        {
            var m=Career.management;
            TrainingLoadCard(s);
            StatStrip(s,"training-stats",
                ("condition sur la semaine",Career.WeekFitnessBalance().ToString("+0.0;-0.0;0.0"),null),
                ("risque de blessure","x"+Career.WeekInjuryFactor().ToString("0.00"),null),
                ("familiarité "+Career.tactic.formation,Mathf.RoundToInt(Career.TacticalFamiliarity())+" %",null));
            var toggle=Button(s,m.scheduleOn?"Désactiver le planning (revenir au thème collectif)":"Activer le planning hebdomadaire",()=>RunDecision(()=>Career.SetTrainingSchedule(!m.scheduleOn)));toggle.name="training-schedule-toggle";
            Text(s,m.scheduleOn?"Planning actif : la progression suit les séances ci-dessous. Le jour de match, la séance est remplacée par le match.":"Planning inactif : la progression suit le thème collectif. Les séances ci-dessous s’appliqueront à l’activation.","muted");
            int today=Core.Career.WeekdayOf(Career.life.day);
            for(int d=0;d<7;d++){
                int day=d;var slot=Career.TrainingSlotOfWeekday(d);var card=Card(s,"lk-day");card.name="training-day-"+d;
                Text(card,WeekdayNames[d]+(d==today?"\naujourd’hui":""),"lk-day-name");
                var session=new DropdownField(TrainingSessions.Labels.ToList(),Math.Max(0,Array.IndexOf(TrainingSessions.All,slot.session))){name="training-day-"+d+"-session",tooltip="Séance du "+WeekdayNames[d].ToLowerInvariant()};card.Add(session);
                session.RegisterValueChangedCallback(_=>RunDecision(()=>Career.SetTrainingSlot(day,TrainingSessions.All[session.index],Career.TrainingSlotOfWeekday(day).intensity)));
                Segments(card,"training-day-"+d+"-intensity",TrainingSessions.IntensityLabels,slot.intensity,i=>RunDecision(()=>Career.SetTrainingSlot(day,Career.TrainingSlotOfWeekday(day).session,i)),i=>"training-day-"+day+"-intensity-"+i);
                var e=TrainingSessions.Get(slot.session,slot.intensity);
                Text(card,"Condition "+e.fitness.ToString("+0.0;-0.0;0.0")+" · risque x"+e.injury.ToString("0.00")+(string.IsNullOrEmpty(e.category)?"":" · travaille "+CategoryLabel(e.category).ToLowerInvariant()),"footnote").AddToClassList("lk-day-effect");
            }
            Heading(s,"Progression des jeunes");
            Text(s,"Les coachs spécialisés améliorent la progression de leur catégorie.","muted");
            var young=Career.life.players.Select(p=>Database.Find(p.id)).Where(p=>p!=null&&p.team==Career.club&&p.age<=23).OrderByDescending(p=>p.potential-p.rating).Take(8).ToList();
            if(young.Count==0)Text(s,"Aucun joueur de 23 ans ou moins dans l’effectif.","empty-state");
            foreach(var p in young){var card=Card(s);Text(card,p.name+" · "+p.age+" ans · "+Mathf.RoundToInt(p.rating)+" / "+Mathf.RoundToInt(p.potential),"section-title");ProgressBars(card,p);}
        }

        void ProgressBars(VisualElement parent,PlayerData p)
        {
            foreach(var cat in ProgressCategories){
                float now=Core.Career.CategoryAverage(p,cat),delta=Career.ProgressDelta(Database,p.id,cat);
                var row=Row(parent,"profile-gauge");Text(row,CategoryLabel(cat));Text(row,Mathf.RoundToInt(now)+" ("+Core.Career.TrendSymbol(delta)+delta.ToString("0.0;0.0;0.0")+")","profile-gauge-value");
                var bar=new ProgressBar{lowValue=0,highValue=100,value=now};bar.AddToClassList("profile-gauge-bar");parent.Add(bar);
            }
            var e=Career.management?.progress?.FirstOrDefault(x=>x.player==p.id);
            if(e!=null&&e.points.Count>=2){
                Text(parent,"Note au fil du temps","eyebrow");var chart=Row(parent);chart.style.alignItems=Align.FlexEnd;chart.style.height=48;
                float lo=e.points.Min(x=>x.rating),hi=Math.Max(lo+1,e.points.Max(x=>x.rating));
                foreach(var pt in e.points.Skip(Math.Max(0,e.points.Count-12))){var col=new VisualElement();col.style.width=12;col.style.marginRight=3;col.style.height=8+40*(pt.rating-lo)/(hi-lo);col.style.backgroundColor=new Color(.66f,.97f,.87f);chart.Add(col);}
            }
        }
        void ProfileProgress(VisualElement body,PlayerData p)
        {
            if(p.team!=Career.club){Text(body,"La progression n’est suivie que pour votre effectif.","notice");return;}
            Text(body,"Évolution des catégories d’attributs sur 6 mois ; + monte, - baisse, = stable.","muted");ProgressBars(body,p);
            string focus=Career.IndividualTrainingOf(p.id);
            Text(body,string.IsNullOrEmpty(focus)?"Aucun travail individuel (voir Tactique, Travail individuel).":"Travail individuel : "+IndividualTrainingFocus.Labels[Math.Max(0,Array.IndexOf(IndividualTrainingFocus.Codes,focus))],"footnote");
        }
        void LockerMood(VisualElement s)
        {
            Career.EnsureManagement();
            var squad=Career.life.players.Select(p=>(person:p,data:Database.Find(p.id))).Where(x=>x.data!=null&&x.data.team==Career.club).OrderBy(x=>Career.Happiness(Database,x.person.id)).ToList();
            squad=stableOrder.Apply("mood",squad,x=>x.person.id);
            StatStrip(s,"mood-stats",
                ("humeur moyenne",squad.Count==0?"-":Mathf.RoundToInt(squad.Average(x=>Career.Happiness(Database,x.person.id)))+" / 100",null),
                ("mécontents (sous 45)",squad.Count(x=>Career.Happiness(Database,x.person.id)<45).ToString(),null),
                ("promesses en cours",Career.OpenPromises().Count().ToString(),null),
                ("votre parole",Mathf.RoundToInt(Career.ManagerWord().score)+" / 100",Career.ManagerWord().score<WordRules.Doubted?ToneOrange:null));
            {var word=Career.ManagerWord();Text(s,word.label+" : "+word.kept+" promesse(s) tenue(s), "+word.broken+" rompue(s) sur un an. Une parole entamée rassure moins et les explications ne passent plus ; un joueur trahi n’accepte plus de promesse pendant trois mois.","muted").name="mood-word";}
            Text(s,"Le moral dérive chaque jour vers l’humeur : temps de jeu par rapport au rôle, contrat, résultats de l’équipe et promesses. La personnalité change le poids de chaque raison.","muted");
            var open=Career.Promises().OrderByDescending(r=>r.made).Take(8).ToList();
            if(open.Count>0){Heading(s,"Registre des promesses");foreach(var r in open){var d=Database.Find(r.player);var card=Card(s);Text(card,(d?.name??r.player)+" · "+PromiseKinds.Label(r.kind),"section-title");Text(card,r.detail+" Échéance : "+Core.Career.Epoch.AddDays(r.due).ToString("dd/MM/yyyy"));Text(card,Career.PromiseProgress(Database,r),r.status=="broken"?"status-warning":r.status=="kept"?"positive":"muted");}}
            Heading(s,"Vestiaire");
            foreach(var x in squad.Take(14)){
                var id=x.person.id;var card=Card(s);card.name="mood-"+id;
                Text(card,x.data.name+" · "+Career.CareerPersonality(id)+" · "+Career.HappinessLabel(Database,id)+" ("+Mathf.RoundToInt(Career.Happiness(Database,id))+")","section-title");
                var reasons=Career.MoodBreakdown(Database,id);Text(card,reasons.Count==0?"Aucune raison marquante.":string.Join(" · ",reasons.Select(r=>r.label+" "+r.value.ToString("+0.0;-0.0"))),"muted");
                Text(card,"Moral "+Mathf.RoundToInt(x.person.morale)+" · confiance "+Mathf.RoundToInt(x.person.trust)+" · promesses : "+Career.PromiseMemory(Database,id),"footnote");
                var chats=Row(card);
                foreach(var kind in PrivateChats.All){var k=kind;var b=Button(chats,PrivateChats.Label(kind),()=>RunDecision(()=>{var o=Career.PrivateChat(Database,id,k);Message(x.data.name+" : « "+o.response+" »");}));b.name="chat-"+kind+"-"+id;b.SetEnabled(PlayerManagementAvailable);}
                var promises=Row(card);
                var starts=Button(promises,"Promettre 2 apparitions",()=>Confirm("Promesse",x.data.name+" : 2 apparitions en match officiel sous six semaines. Une promesse rompue coûte plus de confiance qu’une promesse tenue n’en rapporte.",()=>RunDecision(()=>Career.MakePromise(Database,id,PromiseKinds.Starts,2))));starts.SetEnabled(PlayerManagementAvailable);
                var renew=Button(promises,"Promettre un renouvellement",()=>Confirm("Promesse",x.data.name+" : proposer une prolongation avant l’échéance (six semaines).",()=>RunDecision(()=>Career.MakePromise(Database,id,PromiseKinds.Renewal,0))));renew.SetEnabled(PlayerManagementAvailable);
                var signing=Button(promises,"Promettre un renfort",()=>SigningPromiseDialog(id,x.data.name));signing.SetEnabled(PlayerManagementAvailable);
                var role=Button(promises,"Promettre une place de titulaire",()=>Confirm("Promesse",x.data.name+" : au moins "+PromiseKinds.RoleSharePercent+" % des matchs officiels sous six semaines. Jugée à l’échéance.",()=>RunDecision(()=>Career.MakePromise(Database,id,PromiseKinds.Role,0))));role.name="promise-role-"+id;role.SetEnabled(PlayerManagementAvailable);
                var sale=Button(promises,"Promettre un départ",()=>Confirm("Promesse",x.data.name+" : placé sur la liste des transferts ou vendu avant la clôture du prochain mercato.",()=>RunDecision(()=>Career.MakePromise(Database,id,PromiseKinds.Sale,0))));sale.name="promise-sale-"+id;sale.SetEnabled(PlayerManagementAvailable);
            }
        }
        void SigningPromiseDialog(string id,string name)
        {
            var panel=Modal("Promettre un renfort");Text(panel,name+" attend un joueur à son poste. Sans arrivée conforme d’ici six semaines, la promesse est rompue.","muted");
            var codes=new[]{"GK","DF","MF","FW"};var group=new DropdownField("Poste",new List<string>{"Gardien","Défenseur","Milieu","Attaquant"},2);group.style.minHeight=48;panel.Add(group);var rating=new NumberField("Note minimale du renfort",NumberSpec.Count(50,95)){value=70,name="promise-min-rating"};panel.Add(rating);
            Button(panel,"Promettre",()=>{CloseModal();RunDecision(()=>Career.MakePromise(Database,id,PromiseKinds.Signing,rating.intValue,codes[group.index]));});
        }
        void LockerPress(VisualElement s)
        {
            StatStrip(s,"press-stats",("confiance du conseil",Career.life.boardTrust.ToString("0")+" / 100",null),("confiance des tribunes",Career.world.supporterTrust.ToString("0")+" / 100",null));
            Text(s,"Cinq réponses sont possibles à chaque question : mesuré, ambitieux, protecteur, féliciter l’adversaire ou critiquer l’arbitrage. Chaque réponse touche l’équipe, le conseil et les supporteurs différemment ; une conférence compte une fois par rencontre et par phase.","muted");
            Button(s,"Ouvrir la salle de presse",()=>Navigate("Presse")).name="locker-open-press";
            Heading(s,"Dernières conférences");
            foreach(var a in Career.world.press.AsEnumerable().Reverse().Take(6)){var card=Card(s);Text(card,(a.phase=="before"?"Avant-match":"Après-match")+" · "+Core.Career.Epoch.AddDays(a.day).ToString("dd/MM/yyyy"),"section-title");foreach(var r in a.replies??new string[0])Text(card,"« "+r+" »","muted");}
        }
        void LockerContracts(VisualElement s)
        {
            var life=Career.life;var rows=Career.world.contracts.Where(c=>c.club==Career.club&&!c.IsLoan&&Database.Find(c.player)?.team==Career.club).OrderBy(c=>c.until).ToList();
            StatStrip(s,"contract-stats",
                ("salaires / mois",Money(Core.Career.MonthlySalary(Career.Payroll(Database))),null),
                ("plafond du conseil",Money(Core.Career.MonthlySalary(Career.WageBudget)),null),
                ("fins de contrat < 12 mois",rows.Count(c=>c.until-life.day<=365).ToString(),null));
            Text(s,"Un renouvellement peut comporter : salaire, durée, statut, prime de présence, de but et de clean sheet, prime de signature, hausse annuelle, clause libératoire et indemnité minimale pour une division supérieure. L’agent réclame une commission selon le niveau du joueur ; le joueur évalue l’ensemble des avantages.","muted");
            foreach(var c in rows.Take(30)){
                var p=Database.Find(c.player);var card=Card(s);card.name="contract-"+c.player;
                Text(card,p.name+" · "+p.age+" ans · "+Mathf.RoundToInt(p.rating),"section-title");
                Text(card,PlayingTimeRoles.Label(c.role)+" · "+Money(Core.Career.MonthlySalary(c.wage))+" / mois · jusqu’au "+Core.Career.Epoch.AddDays(c.until).ToString("dd/MM/yyyy"));
                var rec=Career.ClausesOf(c.player);var bits=new List<string>();
                if(c.appearanceBonus>0)bits.Add("présence "+Money(c.appearanceBonus));if(c.releaseClause>0)bits.Add("clause libératoire "+Money(c.releaseClause));
                if(rec!=null){if(rec.goalBonus>0)bits.Add("but "+Money(rec.goalBonus));if(rec.cleanSheetBonus>0)bits.Add("clean sheet "+Money(rec.cleanSheetBonus));if(rec.yearlyRisePercent>0)bits.Add("hausse "+rec.yearlyRisePercent.ToString("0.#")+" %/an");if(rec.minFeeHigherDivision>0)bits.Add("minimum division sup. "+Money(rec.minFeeHigherDivision));}
                Text(card,bits.Count==0?"Aucune prime ni clause particulière.":string.Join(" · ",bits),"muted");
                Text(card,"Humeur : "+Career.HappinessLabel(Database,c.player),"footnote");
                var offer=Career.world.offers.LastOrDefault(o=>o.player==c.player&&o.renewal&&o.destination==Career.club);
                if(offer!=null&&(offer.status=="pending"||offer.status=="accepted"||offer.status=="counter"||offer.status=="withdrawn"))Text(card,"Négociation : "+(offer.status=="pending"?"réponse attendue":offer.status=="accepted"?"accord de principe":offer.status=="counter"?"contre-proposition "+Money(Core.Career.MonthlySalary(offer.wage))+" / mois":"offre rejetée"),offer.status=="withdrawn"?"status-warning":"notice");
                var actions=Row(card);var open=Button(actions,"Négocier un renouvellement",()=>ContractDepthDialog(c.player));open.name="contract-negotiate-"+c.player;open.SetEnabled(PlayerManagementAvailable);
                if(offer!=null&&offer.status=="accepted"){var sign=Button(actions,"Signer",()=>RunDecision(()=>Career.SignTransfer(Database,c.player)));sign.name="contract-sign-"+c.player;}
            }
        }
        void ContractDepthDialog(string id)
        {
            var p=Database.Find(id);var contract=Career.Contract(Database,id);UseLockerStyles();var panel=Modal("Renouvellement · "+p.name);panel.AddToClassList("lk-sheet");var (form,bar)=KitScreen(panel,"contract-form");
            var legacy=(long)(p.wage*1.08f);var ctx=Career.ContractContextFor(Database,id,contract.role,3,true,legacy);
            Text(form,"Ses attentes dépendent de : "+ContractModel.Reasons(ctx)+". Repère mensuel : "+Money(Core.Career.MonthlySalary(ContractModel.DemandedWeekly(ctx)))+".","muted");
            // Champs de nombre : salaire avec le souhait du joueur en repère, durée en boutons, primes et clauses en euros.
            long demanded=Core.Career.MonthlySalary(ContractModel.DemandedWeekly(ctx)),currentMonthly=Core.Career.MonthlySalary(contract.wage);
            long wageCap=NumberStepping.NiceCeiling(Math.Max(Math.Max(demanded*3,currentMonthly*3),100000L));
            long bonusCap=NumberStepping.NiceCeiling(Math.Max(100000L,demanded));
            var wage=new NumberField("Salaire mensuel",NumberSpec.Euro(0,wageCap).Recommend(demanded,"Souhait du joueur").Preset("Salaire actuel",currentMonthly).NoMax()){value=demanded,name="contract-wage"};form.Add(wage);
            var years=new NumberField("Durée du contrat",NumberSpec.Years(1,5)).Segmented();years.value=3;years.name="contract-years";form.Add(years);
            var roles=PlayingTimeRoles.All.ToList();var role=new DropdownField("Statut promis",roles.Select(PlayingTimeRoles.Label).ToList(),Math.Max(0,roles.IndexOf(PlayingTimeRoles.Normalize(contract.role))));role.style.minHeight=48;form.Add(role);
            NumberField Money1(string label,long current,long cap,string name,Action<NumberSpec> tune=null)
            {
                var spec=NumberSpec.Euro(0,NumberStepping.NiceCeiling(Math.Max(cap,current))).Zero("Aucune").NoRelative();tune?.Invoke(spec);
                var f=new NumberField(label,spec){value=current,name=name};form.Add(f);return f;
            }
            var appearance=Money1("Prime de présence (par apparition)",contract.appearanceBonus,bonusCap,"contract-appearance");
            var goal=Money1("Prime par but",Career.ClausesOf(id)?.goalBonus??0,bonusCap,"contract-goal");
            var clean=Money1("Prime de clean sheet",Career.ClausesOf(id)?.cleanSheetBonus??0,bonusCap,"contract-clean");
            var signing=Money1("Prime de signature (payée une fois)",0,Math.Max(100000L,demanded*6),"contract-signing");
            var rise=new NumberField("Hausse annuelle du salaire",NumberSpec.Percent(0,20).WithStep(1)){value=0,name="contract-rise"};form.Add(rise);
            var release=Money1("Clause libératoire (au moins la valeur du joueur)",contract.releaseClause,Math.Max(1000000L,p.value*5),"contract-release",sp=>sp.Preset("Valeur du joueur",p.value).Preset("2 x sa valeur",p.value*2));
            var minFee=Money1("Indemnité minimale vers une division supérieure",Career.ClausesOf(id)?.minFeeHigherDivision??0,Math.Max(1000000L,p.value*3),"contract-minfee",sp=>sp.Preset("Valeur du joueur",p.value));
            var quote=Text(form,"","footnote");
            void Refresh(){long weekly=Core.Career.WeeklySalary(wage.value);quote.text="Commission de l’agent : "+Money(Career.AgentFeeQuote(Database,id,weekly,Math.Max(1,years.intValue)))+" ; prime de signature : "+Money(signing.value)+". Payées à la signature.";
                long payroll=Career.Payroll(Database)-contract.wage+weekly,ceiling=Career.WageBudget;string ending=" Masse salariale après ce contrat : "+Money(Core.Career.MonthlySalary(payroll))+" / mois pour un plafond de "+Money(Core.Career.MonthlySalary(ceiling))+".";
                string wish=wage.value<demanded?"Sous le souhait du joueur ("+Money(demanded)+" / mois).":wage.value>demanded?"Au-dessus du souhait du joueur ("+Money(demanded)+" / mois).":"Conforme au souhait du joueur.";
                // Dépassement du plafond en tête : c'est lui qui justifie la couleur rouge.
                wage.SetHint(payroll>ceiling?"Plafond salarial dépassé."+ending+" "+wish:wish+ending,payroll>ceiling?"bad":wage.value<demanded?"warn":"ok");
                release.SetHint(release.value>0&&release.value<p.value?"La clause doit être au moins égale à sa valeur ("+Money(p.value)+").":null,"warn");}
            foreach(var f in new INotifyValueChanged<long>[]{wage,appearance,goal,clean,signing,release,minFee,years,rise})f.RegisterValueChangedCallback(_=>Refresh());Refresh();
            var send=Button(bar,"Envoyer à l’agent",()=>{CloseModal();RunDecision(()=>Career.ProposeTransfer(Database,id,0,Core.Career.WeeklySalary(wage.value),years.intValue,roles[role.index],bonus:appearance.value,clause:release.value,
                extras:new ContractExtras{signingFee=signing.value,goalBonus=goal.value,cleanSheetBonus=clean.value,yearlyRisePercent=(float)rise.value,minFeeHigherDivision=minFee.value}));});send.name="contract-send";send.AddToClassList("primary");
        }
    }
}
