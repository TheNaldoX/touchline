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
        // Onglets complétés par les commits suivants.
        void LockerMood(VisualElement s){Text(s,"Bientôt.","muted");}
        void LockerPress(VisualElement s){Text(s,"Bientôt.","muted");}
        void LockerContracts(VisualElement s){Text(s,"Bientôt.","muted");}
    }
}
