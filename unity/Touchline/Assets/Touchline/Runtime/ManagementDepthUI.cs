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
        static readonly string[] LockerTabs={"Entraînement","Humeur","Presse","Contrats"};
        static readonly string[] WeekdayNames={"Lundi","Mardi","Mercredi","Jeudi","Vendredi","Samedi","Dimanche"};
        static readonly string[] ProgressCategories={"physical","technical","mental","defending"};
        static string CategoryLabel(string c)=>c switch{"physical"=>"Physique","technical"=>"Technique","mental"=>"Mental","defending"=>"Défense","goalkeeping"=>"Gardien","rating"=>"Note",_=>c};

        void LockerRoomPage()
        {
            Heading(content,"Vestiaire");
            var tabsScroll=new ScrollView(ScrollViewMode.Horizontal){name="locker-tab-scroll"};tabsScroll.AddToClassList("direction-tabs");tabsScroll.horizontalScrollerVisibility=ScrollerVisibility.Hidden;content.Add(tabsScroll);var tabs=tabsScroll.contentContainer;tabs.style.flexDirection=FlexDirection.Row;
            foreach(var tab in LockerTabs){var captured=tab;var b=Button(tabs,tab,()=>{lockerTab=captured;Build();});b.name="locker-tab-"+tab;b.EnableInClassList("active",lockerTab==tab);}
            var s=Scroll(content);s.name="locker-workspace";s.AddToClassList("direction-body");
            if(Career.world==null||Career.life==null){Text(s,"Le vestiaire s’ouvre avec une carrière en cours.","empty-state");return;}
            Career.EnsureManagement();
            switch(lockerTab){
                case "Humeur":LockerMood(s);break;
                case "Presse":LockerPress(s);break;
                case "Contrats":LockerContracts(s);break;
                default:LockerTraining(s);break;
            }
        }

        void LockerTraining(VisualElement s)
        {
            var m=Career.management;
            var metrics=Row(s,"metric-grid");
            Metric(metrics,"PLANNING",m.scheduleOn?"Actif":"Thème collectif","Bureau : "+Core.Career.TrainingFocusLabel(Career.TrainingFocus));
            Metric(metrics,"CONDITION / SEMAINE",Career.WeekFitnessBalance().ToString("+0.0;-0.0;0.0"),"Points de condition par jour, en cumul");
            Metric(metrics,"RISQUE DE BLESSURE","x"+Career.WeekInjuryFactor().ToString("0.00"),"Moyenne de la semaine");
            Metric(metrics,"FAMILIARITÉ",Mathf.RoundToInt(Career.TacticalFamiliarity())+" %",Career.tactic.formation);
            var toggle=Button(s,m.scheduleOn?"Désactiver le planning (revenir au thème collectif)":"Activer le planning hebdomadaire",()=>RunDecision(()=>Career.SetTrainingSchedule(!m.scheduleOn)));toggle.name="training-schedule-toggle";
            Text(s,"Chaque séance a un effet sur la condition, le risque de blessure, la progression d’une catégorie d’attributs et la familiarité tactique. Le jour de match, la séance est remplacée par le match. Les coachs spécialisés améliorent la progression de leur catégorie.","muted");
            int today=Core.Career.WeekdayOf(Career.life.day);
            for(int d=0;d<7;d++){
                int day=d;var slot=Career.TrainingSlotOfWeekday(d);var card=Card(s);card.name="training-day-"+d;
                Text(card,WeekdayNames[d]+(d==today?" · aujourd’hui":""),"section-title");
                var row=Row(card);
                var session=new DropdownField("Séance",TrainingSessions.Labels.ToList(),Math.Max(0,Array.IndexOf(TrainingSessions.All,slot.session)));session.style.minHeight=48;session.style.flexGrow=1;row.Add(session);
                var intensity=new DropdownField("Intensité",TrainingSessions.IntensityLabels.ToList(),slot.intensity);intensity.style.minHeight=48;intensity.style.flexGrow=1;row.Add(intensity);
                void Apply()=>RunDecision(()=>Career.SetTrainingSlot(day,TrainingSessions.All[session.index],intensity.index));
                session.RegisterValueChangedCallback(_=>Apply());intensity.RegisterValueChangedCallback(_=>Apply());
                var e=TrainingSessions.Get(slot.session,slot.intensity);
                Text(card,"Condition "+e.fitness.ToString("+0.0;-0.0;0.0")+" · risque x"+e.injury.ToString("0.00")+(string.IsNullOrEmpty(e.category)?"":" · travaille "+CategoryLabel(e.category).ToLowerInvariant()),"footnote");
            }
            Heading(s,"Progression des jeunes");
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
            var metrics=Row(s,"metric-grid");
            Metric(metrics,"HUMEUR MOYENNE",squad.Count==0?"-":Mathf.RoundToInt(squad.Average(x=>Career.Happiness(Database,x.person.id)))+" / 100","Cible vers laquelle le moral dérive");
            Metric(metrics,"MÉCONTENTS",squad.Count(x=>Career.Happiness(Database,x.person.id)<45).ToString(),"Humeur sous 45");
            Metric(metrics,"PROMESSES",Career.OpenPromises().Count().ToString(),"En cours");
            Text(s,"Le moral dérive chaque jour vers l’humeur : temps de jeu par rapport au rôle, contrat, résultats de l’équipe et promesses. La personnalité change le poids de chaque raison.","muted");
            var open=Career.Promises().OrderByDescending(r=>r.made).Take(8).ToList();
            if(open.Count>0){Heading(s,"Registre des promesses");foreach(var r in open){var d=Database.Find(r.player);var card=Card(s);Text(card,(d?.name??r.player)+" · "+PromiseKinds.Label(r.kind),"section-title");Text(card,r.detail+" Échéance : "+Core.Career.Epoch.AddDays(r.due).ToString("dd/MM/yyyy"));Text(card,Career.PromiseProgress(Database,r),r.status=="broken"?"status-warning":r.status=="kept"?"positive":"muted");}}
            Heading(s,"Vestiaire");
            foreach(var x in squad.Take(14)){
                var id=x.person.id;var card=Card(s);card.name="mood-"+id;
                Text(card,x.data.name+" · "+Career.CareerPersonality(id)+" · "+Career.HappinessLabel(Database,id)+" ("+Mathf.RoundToInt(Career.Happiness(Database,id))+")","section-title");
                var reasons=Career.MoodBreakdown(Database,id);Text(card,reasons.Count==0?"Aucune raison marquante.":string.Join(" · ",reasons.Select(r=>r.label+" "+r.value.ToString("+0.0;-0.0"))),"muted");
                Text(card,"Moral "+Mathf.RoundToInt(x.person.morale)+" · confiance "+Mathf.RoundToInt(x.person.trust),"footnote");
                var chats=Row(card);
                foreach(var kind in PrivateChats.All){var k=kind;var b=Button(chats,PrivateChats.Label(kind),()=>RunDecision(()=>{var o=Career.PrivateChat(Database,id,k);Message(x.data.name+" : « "+o.response+" »");}));b.name="chat-"+kind+"-"+id;b.SetEnabled(PlayerManagementAvailable);}
                var promises=Row(card);
                var starts=Button(promises,"Promettre 2 apparitions",()=>Confirm("Promesse",x.data.name+" : 2 apparitions en match officiel sous six semaines. Une promesse rompue coûte plus de confiance qu’une promesse tenue n’en rapporte.",()=>RunDecision(()=>Career.MakePromise(Database,id,PromiseKinds.Starts,2))));starts.SetEnabled(PlayerManagementAvailable);
                var renew=Button(promises,"Promettre un renouvellement",()=>Confirm("Promesse",x.data.name+" : proposer une prolongation avant l’échéance (six semaines).",()=>RunDecision(()=>Career.MakePromise(Database,id,PromiseKinds.Renewal,0))));renew.SetEnabled(PlayerManagementAvailable);
                var signing=Button(promises,"Promettre un renfort",()=>SigningPromiseDialog(id,x.data.name));signing.SetEnabled(PlayerManagementAvailable);
            }
        }
        void SigningPromiseDialog(string id,string name)
        {
            var panel=Modal("Promettre un renfort");Text(panel,name+" attend un joueur à son poste. Sans arrivée conforme d’ici six semaines, la promesse est rompue.","muted");
            var group=new DropdownField("Poste",new List<string>{"GK","DF","MF","FW"},2);group.style.minHeight=48;panel.Add(group);var rating=new IntegerField("Note minimale"){value=70};panel.Add(rating);
            Button(panel,"Promettre",()=>{CloseModal();RunDecision(()=>Career.MakePromise(Database,id,PromiseKinds.Signing,rating.value,group.value));});
        }
        void LockerPress(VisualElement s)
        {
            var metrics=Row(s,"metric-grid");
            Metric(metrics,"CONSEIL",Career.life.boardTrust.ToString("0")+" / 100","Les excuses déplaisent, l’ambition est jugée sur le résultat");
            Metric(metrics,"SUPPORTEURS",Career.world.supporterTrust.ToString("0")+" / 100","Confiance des tribunes");
            Text(s,"Cinq réponses sont possibles à chaque question : mesuré, ambitieux, protecteur, féliciter l’adversaire ou critiquer l’arbitrage. Chaque réponse touche l’équipe, le conseil et les supporteurs différemment ; une conférence compte une fois par rencontre et par phase.","muted");
            Button(s,"Ouvrir la salle de presse",()=>Navigate("Presse")).name="locker-open-press";
            Heading(s,"Dernières conférences");
            foreach(var a in Career.world.press.AsEnumerable().Reverse().Take(6)){var card=Card(s);Text(card,(a.phase=="before"?"Avant-match":"Après-match")+" · "+Core.Career.Epoch.AddDays(a.day).ToString("dd/MM/yyyy"),"section-title");foreach(var r in a.replies??new string[0])Text(card,"« "+r+" »","muted");}
        }
        void LockerContracts(VisualElement s){Text(s,"Bientôt.","muted");}
    }
}
