using System;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UIElements;
using Touchline.Core;

namespace Touchline
{
    public sealed partial class TouchlineApp
    {
        float continueAllowedAt;
        int[] newMessageIds=Array.Empty<int>();
        string inboxSearch="",contactSearch="";
        readonly HashSet<int> dismissedNotifications=new HashSet<int>();
        ClubLife notificationLife;
        bool conversationPhone;
        static bool MessageContains(string value,string query)=>French.CompareInfo.IndexOf(value??"",query??"",CompareOptions.IgnoreCase|CompareOptions.IgnoreNonSpace)>=0;
        string MessageDate(ClubMessage m)=>Core.Career.Epoch.AddDays(m.day).ToString("ddd dd MMM yyyy",French);
        void ShowManagerNotifications()
        {
            if(launchMenuVisible||Career?.life==null){root?.Q("manager-notification")?.RemoveFromHierarchy();return;}
            if(!ReferenceEquals(notificationLife,Career.life)){notificationLife=Career.life;dismissedNotifications.Clear();newMessageIds=Array.Empty<int>();}
            root.Q("manager-notification")?.RemoveFromHierarchy();
            if(modal!=null||page=="Messages"||page=="Club"||page=="Match"&&Career.match!=null)return; // l’accueil liste déjà ce qui attend
            var candidates=Career.life.messages.Where(m=>!dismissedNotifications.Contains(m.id)&&(!m.read||Career.MessageNeedsDecision(m)));
            var message=Career.OrderedMessages(candidates).FirstOrDefault(m=>Career.MessagePriority(m)>=2||newMessageIds.Contains(m.id));
            if(message==null)return;
            bool decision=Career.MessageNeedsDecision(message);bool today=decision&&Career.MessageDecisionDeadline(message)==Career.life.day;
            var banner=Row(NotificationHost,"manager-notification");banner.name="manager-notification";banner.EnableInClassList("manager-notification-urgent",today);
            var copy=new VisualElement();copy.AddToClassList("manager-notification-copy");banner.Add(copy);
            Text(copy,today?"ÉCHÉANCE AUJOURD’HUI":decision?"DÉCISION ATTENDUE":"MESSAGE IMPORTANT","eyebrow");
            Text(copy,message.sender+" · "+message.subject,"section-title");
            if(decision)Text(copy,Career.MessageDecisionTiming(message),"manager-notification-timing").name="manager-notification-timing";
            int arrived=Career.life.messages.Count(m=>newMessageIds.Contains(m.id)&&!m.read);Text(copy,(arrived>0?arrived+" nouveau(x) message(s) · ":"")+MessageDate(message),"muted");
            Button(banner,"Lire / agir",()=>{Navigate("Messages");OpenMessage(message.id);}).name="manager-notification-open";
            var dismiss=Button(banner,"×",()=>{dismissedNotifications.Add(message.id);ShowManagerNotifications();});dismiss.tooltip="Masquer cette notification. Le dossier reste dans la messagerie.";
            AnimateEntry(banner,false);
        }
        // Messagerie : fils à gauche, conversation à droite ; en plié la conversation s'ouvre en fenêtre.
        const float InboxRowHeight=84,InboxShortRowHeight=72; // écran bas (paysage) : lignes resserrées pour garder 5 fils
        int inboxSelected,inboxPending; // conversation affichée ; message dont la décision est attendue à l'écran
        VisualElement inboxDetail;Action inboxRefresh;
        sealed class InboxRow:VisualElement
        {
            public InboxThread thread;public int version;public Button open;public Image photo;public Label initials,contact,date,subject,status;
            public InboxRow(TouchlineApp app)
            {
                AddToClassList("msg-row");
                open=Button(this,"",()=>{if(thread!=null)app.OpenMessageThread(thread.shown.id);});open.AddToClassList("msg-open");
                var portrait=new VisualElement{pickingMode=PickingMode.Ignore};portrait.AddToClassList("msg-portrait");open.Add(portrait);initials=Text(portrait,"","squad-row-initials");
                photo=new Image{scaleMode=ScaleMode.ScaleToFit,pickingMode=PickingMode.Ignore};photo.AddToClassList("msg-photo");portrait.Add(photo);
                var copy=new VisualElement{pickingMode=PickingMode.Ignore};copy.AddToClassList("msg-copy");open.Add(copy);
                var head=Row(copy,"msg-row-head");head.pickingMode=PickingMode.Ignore;contact=Text(head,"","msg-name");date=Text(head,"","msg-date");
                subject=Text(copy,"","msg-subject");status=Text(copy,"","msg-status");
                foreach(var label in copy.Query<Label>().ToList())label.pickingMode=PickingMode.Ignore;
                RegisterCallback<DetachFromPanelEvent>(_=>Release());
            }
            public void Release(){version++;thread=null;photo.image=null;photo.style.display=DisplayStyle.None;initials.style.display=DisplayStyle.Flex;}
        }
        static string Initials(string name)=>string.Concat((name??"").Split(' ').Where(x=>x.Length>0).Take(2).Select(x=>x.Substring(0,1)));
        string InboxContact(ClubMessage m)=>Database.Find(m.player)?.name??m.sender;
        void BindInboxRow(InboxRow row,InboxThread t)
        {
            row.Release();row.thread=t;var m=t.shown;var player=Database.Find(m.player);
            row.name="inbox-thread-"+t.latest.id;row.EnableInClassList("msg-unread",t.unread>0);row.EnableInClassList("msg-decision",t.decision);
            row.EnableInClassList("msg-selected",inboxDetail!=null&&Career.life.messages.Any(x=>x.id==inboxSelected&&Career.MessageThreadKey(x)==t.key));
            row.contact.text=InboxContact(t.latest);row.date.text=Core.Career.Epoch.AddDays(m.day).ToString("dd MMM",French);row.subject.text=m.subject;
            row.status.text=(t.decision?"À traiter":t.unread>0?t.unread+" non lu(s)":"Lu")+(t.count>1?" · "+t.count+" échanges":"")+(t.pinned?" · Épinglé":"");
            row.initials.text=Initials(row.contact.text);row.open.name="inbox-open-"+m.id;
            if(player==null)return;
            portraits??=gameObject.AddComponent<PortraitStore>();int version=row.version;
            portraits.Load(player.id,texture=>{if(row.version!=version||texture==null)return;row.photo.image=texture;row.photo.style.display=DisplayStyle.Flex;row.initials.style.display=DisplayStyle.None;});
        }
        void InboxWorkspace()
        {
            content.AddToClassList("msg-page");var page=new VisualElement{name="inbox-workspace"};page.AddToClassList("msg-workspace");content.Add(page);
            if(!Core.Career.InboxFilters.Contains(inboxFilter))inboxFilter="Tous";
            bool wide=shellPlan.rail;var tools=Row(page,"msg-tools");
            var search=new TextField{value=inboxSearch,name="inbox-search",tooltip="Contact, sujet ou texte du message"};search.textEdition.placeholder="Rechercher";search.AddToClassList("msg-search");tools.Add(search);
            var markAll=Button(tools,wide?"Tout marquer comme lu":"Tout lu",()=>{var unread=Career.life.messages.Where(m=>!m.read).ToArray();if(unread.Length==0)return;foreach(var m in unread)m.read=true;SaveSoon();RefreshManagerReadState();RefreshInboxReadState();Toast(unread.Length+" message(s) marqué(s) lu(s)");});
            markAll.name="inbox-mark-all-read";markAll.tooltip="Marque tous les messages lus. Une décision attendue reste à traiter jusqu’à votre choix.";
            var contact=PlayerManagementButton(tools,wide?"Contacter un joueur":"Contacter",ContactPicker);contact.name="inbox-contact-open";
            var chips=Row(shellPlan.shortHeight?tools:page,"msg-chips");chips.name="inbox-primary-filters";var chipButtons=new List<Button>();
            var (host,detail)=KitMasterDetail(page,"inbox-panes");inboxDetail=detail;
            var threads=new List<InboxThread>();
            var list=new ListView{name="inbox-thread-list",fixedItemHeight=shellPlan.shortHeight?InboxShortRowHeight:InboxRowHeight,selectionType=SelectionType.None,virtualizationMethod=CollectionVirtualizationMethod.FixedHeight};list.AddToClassList("msg-list");host.Add(list);
            list.makeItem=()=>new InboxRow(this);
            list.bindItem=(element,index)=>BindInboxRow((InboxRow)element,threads[index]);
            list.unbindItem=(element,index)=>((InboxRow)element).Release();
            var empty=new VisualElement{name="inbox-empty"};host.Add(empty);
            void Populate()
            {
                string query=inboxSearch.Trim();
                threads=Career.InboxThreads(inboxFilter,query.Length==0?null:m=>MessageContains(m.sender+" "+m.subject+" "+m.text+" "+Database.Find(m.player)?.name,query));
                list.itemsSource=threads;list.RefreshItems();
                list.style.display=threads.Count>0?DisplayStyle.Flex:DisplayStyle.None;empty.style.display=threads.Count>0?DisplayStyle.None:DisplayStyle.Flex;empty.Clear();
                if(threads.Count==0)KitEmpty(empty,inboxFilter=="À traiter"&&query.Length==0?"Rien à traiter":"Aucun message",
                    query.Length>0?"Aucun message ne contient cette recherche.":inboxFilter=="À traiter"?"Aucune décision n’attend votre réponse.":"Aucun message dans cette sélection.",
                    inboxFilter!="Tous"?"Voir tous les messages":null,()=>SelectFilter("Tous"));
                foreach(var chip in chipButtons){string filter=(string)chip.userData;int count=filter=="Tous"?0:Career.life.messages.Count(m=>Career.InboxMatches(m,filter)&&(filter=="À traiter"||!m.read));
                    chip.text=count>0?filter+"\n"+count:filter;chip.EnableInClassList("active",filter==inboxFilter);}
            }
            void SelectFilter(string filter){inboxFilter=filter;Populate();ListToTop(list);}
            foreach(var filter in Core.Career.InboxFilters){var f=filter;var chip=Button(chips,f,()=>SelectFilter(f));chip.userData=f;chip.name="inbox-chip-"+f;chip.AddToClassList("msg-chip");chipButtons.Add(chip);}
            IVisualElementScheduledItem pendingSearch=null;
            search.RegisterValueChangedCallback(e=>{inboxSearch=e.newValue;pendingSearch?.Pause();pendingSearch=search.schedule.Execute(()=>{Populate();ListToTop(list);}).StartingIn(120);});
            inboxRefresh=Populate;
            AdvanceInbox();
            Populate();
            if(inboxDetail==null)return;
            var shown=Career.life.messages.FirstOrDefault(m=>m.id==inboxSelected);
            if(shown==null){shown=threads.FirstOrDefault()?.shown;inboxSelected=shown?.id??0;list.RefreshItems();}
            if(shown!=null)ShowInboxPane(shown);
            else KitEmpty(inboxDetail,"Aucune conversation","Les messages du club apparaîtront ici.");
        }
        // Après une décision, la conversation à traiter suivante s'affiche sans repasser par la liste.
        void AdvanceInbox()
        {
            if(inboxPending==0)return;
            var was=Career.life.messages.FirstOrDefault(m=>m.id==inboxPending);
            if(was!=null&&Career.MessageNeedsDecision(was))return;
            inboxPending=0;var next=Career.NextPendingThread(null);if(next==null)return;
            int id=next.shown.id;inboxSelected=id;
            if(shellPlan.twoPane){if(!next.shown.read){next.shown.read=true;SaveSoon();RefreshManagerReadState();}inboxPending=id;}
            else root.schedule.Execute(()=>{if(modal==null&&page=="Messages")OpenMessageThread(id);});
        }
        void RefreshInboxReadState(){if(root?.Q("inbox-workspace")!=null)inboxRefresh?.Invoke();}
        void ShowInboxPane(ClubMessage selected)
        {
            inboxDetail.Clear();var box=new VisualElement{name="inbox-conversation"};box.AddToClassList("msg-conversation");inboxDetail.Add(box);
            BuildInboxThread(box,selected,true);
        }
        void OpenMessageThread(int id)
        {
            var selected=Career.life.messages.FirstOrDefault(m=>m.id==id);if(selected==null){Message("Ce message n’est plus dans l’historique conservé.");return;}
            if(!selected.read){selected.read=true;SaveSoon();}
            RefreshManagerReadState();inboxSelected=id;
            if(page=="Messages"&&inboxDetail!=null&&inboxDetail.panel!=null){CloseModal();ShowInboxPane(selected);RefreshInboxReadState();return;}
            RefreshInboxReadState();
            var panel=Modal(InboxContact(selected));panel.name="inbox-conversation";panel.AddToClassList("msg-sheet");
            panel.Q<Button>().clicked+=()=>inboxPending=0; // « Fermer » : on reste sur la liste
            var box=new VisualElement();box.AddToClassList("msg-conversation");panel.Add(box);BuildInboxThread(box,selected,false);
        }
        void BuildInboxThread(VisualElement box,ClubMessage selected,bool header)
        {
            string key=Career.MessageThreadKey(selected);var thread=Career.life.messages.Where(m=>Career.MessageThreadKey(m)==key).OrderBy(m=>m.day).ThenBy(m=>m.id).ToArray();
            if(header)Text(box,InboxContact(selected),"msg-title").name="inbox-thread-title";
            var extra=Row(box,"msg-extra");
            var pin=Button(extra,selected.pinned?"Désépingler":"Épingler",()=>{selected.pinned=!selected.pinned;SaveSoon();RefreshInboxReadState();OpenMessageThread(selected.id);});pin.name="inbox-pin";
            if(thread.Any(m=>!m.read))Button(extra,"Marquer lu",()=>{foreach(var m in thread)m.read=true;SaveSoon();RefreshManagerReadState();RefreshInboxReadState();OpenMessageThread(selected.id);}).name="inbox-mark-thread-read";
            var (body,bar)=KitScreen(box,"inbox-thread");body.name="inbox-thread-scroll";bar.AddToClassList("msg-bar");
            var shown=thread.TakeLast(30).ToList();if(!shown.Contains(selected)){shown.RemoveAt(0);shown.Add(selected);shown=shown.OrderBy(m=>m.id).ToList();}
            if(thread.Length>30)Text(body,"Les 30 derniers échanges sont affichés, ainsi que le message sélectionné.","footnote");
            VisualElement selectedCard=null;
            foreach(var m in shown)
            {
                var card=Card(body,m.sender=="Vous"?"conversation-outgoing":"conversation-incoming");card.AddToClassList("msg-card");card.name="inbox-message-"+m.id;card.EnableInClassList("conversation-selected",m.id==selected.id);
                Text(card,m.sender+" · "+MessageDate(m),"eyebrow");Text(card,m.subject,"section-title");Text(card,m.text);if(!m.read)Text(card,"Non lu","muted");if(m.id==selected.id)selectedCard=card;
            }
            if(selectedCard!=null&&shown.Count>1)body.schedule.Execute(()=>{if(selectedCard.panel!=null)body.ScrollTo(selectedCard);}).StartingIn(120);
            bool needed=Career.MessageNeedsDecision(selected);inboxPending=needed?selected.id:0;
            if(needed)Text(bar,Career.MessageDecisionTiming(selected),"msg-timing").name="inbox-decision-timing";
            var decide=new VisualElement{name="inbox-decide"};decide.AddToClassList("msg-decide");bar.Add(decide);
            MessageActions(decide,extra,selected);
            var next=Career.NextPendingThread(key);
            if(next!=null){int id=next.shown.id;Button(decide,"Suivant à traiter",()=>OpenMessageThread(id)).name="inbox-next-pending";}
            if(!needed&&decide.childCount==0)bar.style.display=DisplayStyle.None;
        }
        // `decide` : ce qui répond au message (barre fixe) ; `extra` : consulter ou aller voir ailleurs.
        void MessageActions(VisualElement decide,VisualElement extra,ClubMessage m)
        {
            var p=Database.Find(m.player);bool retired=p!=null&&(p.team=="retired"||Career.PlayerRetirementEffective(p.id));bool own=!retired&&p?.team==Career.club&&Career.life.players.Any(l=>l.id==p.id);
            bool needed=Career.MessageNeedsDecision(m);
            if(needed&&m.action=="talk"&&(m.reference?.StartsWith("departure/",StringComparison.Ordinal)??false))
            {
                PlayerManagementButton(decide,"Étudier les offres",()=>RunDecision(()=>Career.AnswerDeparture(Database,m.player,true))).name="departure-allow";
                PlayerManagementButton(decide,"Refuser le départ",()=>RunDecision(()=>Career.AnswerDeparture(Database,m.player,false))).name="departure-refuse";
            }
            if(own&&m.action=="medical"){
                if(needed){
                    PlayerManagementButton(decide,"Soins conservateurs",()=>RunDecision(()=>Career.Treat(Database,Career.Injury(p.id).id,"conservative"))).name="inbox-medical-conservative";
                    Button(decide,"Dossier médical",()=>MedicalDetail(p.id)).name="inbox-medical-decide";
                }
                else Button(extra,"Dossier médical",()=>MedicalDetail(p.id)).name="inbox-medical-current";
            }
            if(own&&(m.action=="talk"||m.action=="medical"))PlayerManagementButton(needed?extra:decide,"Discuter",()=>Conversation(p.id)).name="inbox-discuss";
            else if(own)PlayerManagementButton(extra,"Répondre",()=>Conversation(p.id)).name="inbox-reply";
            if(p!=null)Button(extra,"Fiche",()=>PlayerProfile(p.id,()=>OpenMessageThread(m.id),"Retour au message")).name="inbox-profile";
            if(own&&Career.Person(p.id).discussionFocus=="development")PlayerManagementButton(extra,"Parcours",()=>DevelopmentConversationPlan(p.id)).name="conversation-open-development";
            string target=m.action=="staff"?"Staff et délégation":m.action=="calendar"?"Calendrier":m.action=="facilities"?"Infrastructures":m.action=="integrity"?"Coulisses":m.action=="scout"||m.action=="transfer"?"Recrutement":m.action=="jobs"?"Carrière":m.action=="national"?"Sélection":m.action=="academy"?"Formation":m.action=="finance"||m.sender=="Direction financière"?"Finances":m.action=="direction"?"Direction":m.action=="press"?"Presse":m.action=="registration"?"Vie du match":m.action=="medical"?"Santé":null;
            if(p!=null&&m.action=="medical"&&(!Career.PlayerMedicalResponsibility(p.id)||p.team!=Career.club))Button(extra,"Dossier médical historique",()=>MedicalDetail(p.id)).name="inbox-medical-history";
            if(Career.PendingCommercialAgreement(m)!=null)PlayerManagementButton(decide,"Vérifier le partenariat",()=>CommercialAgreementReview(m)).name="inbox-review-commercial";
            if(Career.PendingJobApproach(m)!=null)Button(decide,"Examiner l’approche",()=>JobApproachReview(m)).name="inbox-review-approach";
            if(m.action=="show"&&!string.IsNullOrEmpty(m.reference)){string show=m.reference;Button(extra,show.StartsWith(Showcases.GalaPrefix,StringComparison.Ordinal)?"Revoir la cérémonie":"Revoir la présentation",()=>ReplayShowcase(show)).name="inbox-showcase";}
            StoryActions(decide,m);
            var transfer=Career.PendingTransferAgreement(m);var outgoing=Career.PendingOutgoingLoanAgreement(m);var staff=Career.PendingStaffAgreement(m);
            if(transfer!=null)PlayerManagementButton(decide,"Vérifier et signer l’accord",()=>TransferAgreementReview(transfer)).name="inbox-sign-transfer";
            else if(outgoing!=null)PlayerManagementButton(decide,"Vérifier et signer le prêt",()=>OutgoingLoanAgreementReview(outgoing)).name="inbox-sign-outgoing";
            else if(staff!=null)PlayerManagementButton(decide,"Vérifier et signer le contrat staff",()=>StaffAgreementReview(staff)).name="inbox-sign-staff";
            else if(p!=null&&!retired&&m.action=="transfer"&&!(m.reference?.StartsWith("outgoing-loan/",StringComparison.Ordinal)??false)&&m.subject!="Accord de prêt"&&m.subject!="Prêt proposé")PlayerManagementButton(decide,"Négocier",()=>TransferDialog(p.id)).name="inbox-negotiate";
            if(target!=null)Button(extra,m.action=="scout"?"Rapports de recrutement":PageLabel(target),()=>{
                if(m.action=="scout"){recruitmentTab="Rapports";scoutReportFilter="Tous";Navigate("Recrutement");if(p!=null)root.schedule.Execute(()=>{var report=root.Q("scout-report-"+p.id);var scroll=content.Q<ScrollView>();if(report!=null&&scroll!=null){CancelScrollRestore();var viewport=scroll.contentViewport.worldBound;scroll.scrollOffset=new Vector2(0,Mathf.Max(0,scroll.scrollOffset.y+report.worldBound.yMin-viewport.yMin));}}).StartingIn(100);}
                else if(target=="Recrutement")OpenRecruitmentAgreements();else Navigate(target);
            }).name="inbox-open-destination";
        }
        void InboxContactPicker()
        {
            var panel=Modal("Contacter un joueur");var search=new TextField("Rechercher dans mon effectif"){value=contactSearch,name="inbox-contact-search"};panel.Add(search);var scroll=Scroll(panel);
            void Populate(){scroll.Clear();foreach(var player in Database.Squad(Career.club).Where(p=>!Career.PlayerRetirementEffective(p.id)&&Career.life.players.Any(l=>l.id==p.id)&&MessageContains(p.name,contactSearch)).OrderBy(p=>p.name)){var id=player.id;var state=Career.Person(id);var row=ListItem(scroll,player.name,Career.PlayerSituation(Database,id)+" · moral "+state.morale.ToString("0")+" · confiance "+state.trust.ToString("0"),()=>Conversation(id),name:"inbox-contact-"+id);row.AddToClassList("msg-contact");row.SetEnabled(PlayerManagementAvailable);}if(scroll.contentContainer.childCount==0)Text(scroll,"Aucun joueur dans cette recherche.","empty-state");}
            search.RegisterValueChangedCallback(e=>{contactSearch=e.newValue;Populate();});Populate();
        }
        void PlayerConversationWorkspace(string id)=>PlayerDiscussionWorkspace(id);
        void DevelopmentConversationPlan(string id)
        {
            var player=Database.Find(id);if(player?.team!=Career.club||!Career.life.players.Any(p=>p.id==id)){Message("Ce joueur n’appartient plus à votre effectif.");return;}
            var panel=Modal("Parcours · "+player.name);panel.name="conversation-development-plan";panel.AddToClassList("conversation-development-dialog");var body=Scroll(panel);var card=Card(body);Text(card,"Conseil du formateur","conversation-plan-title");Text(card,Career.PlayerDevelopmentAdvice(Database,id),"conversation-plan-advice");var coach=Career.Staff("youth");Text(card,coach.wage>0?coach.name+" · entraînement "+coach.coaching+" / 20 · avis de simulation, sans garantie de résultat.":"Responsable de formation : poste vacant. L’encadrement ne peut pas fournir d’avis individuel précis.","footnote");
            var actions=Row(body,"inbox-thread-actions");Button(actions,"Entraînement",OpenTraining).name="conversation-development-training";Button(actions,"Staff / délégation",()=>Navigate("Staff et délégation"));
            if(player.age>=18&&player.age<24)Button(actions,"Proposer un prêt",()=>YouthLoanDialog(id)).name="conversation-development-loan";
            Button(actions,"Tactique",()=>Navigate("Tactique"));
            var path=Career.world?.youth.FirstOrDefault(y=>y.player==id);
            if(path!=null)
            {
                var plan=Card(body);Text(plan,"Parcours de formation","conversation-plan-title");
                var keys=new[]{"balanced","physical","technical","tactical"};var labels=new[]{"Équilibré","Physique","Technique","Tactique"};int focus=Array.IndexOf(keys,path.focus);
                Text(plan,"Axe conservé au dossier : "+(focus>=0?labels[focus]:"Non renseigné"),"muted").name="conversation-development-history";
                Text(plan,"Ce joueur évolue chez les professionnels. Cet axe reste un repère dans son dossier ; il ne constitue pas un programme du centre. Son travail dépend du groupe professionnel, de sa charge et de ses apparitions.","footnote");
                Button(plan,"Ouvrir son parcours",()=>AcademyPlayerPlan(id)).name="conversation-development-path";
            }
            else Text(card,"Ce joueur évolue déjà chez les professionnels. Son entraînement, sa charge et ses sélections sont les leviers disponibles ; aucun programme de centre ne lui est attribué automatiquement.","footnote");
            Button(body,"Retour à l’échange",()=>Conversation(id));
        }
    }
}
