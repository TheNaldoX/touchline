using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Touchline.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Touchline
{
    // Notifications locales (Réglages) et mode match rapide (temps forts, avec « Passer »).
    public sealed partial class TouchlineApp
    {
        int lastBackgroundNotifiedMessage=-1,notifiedMatchDay=-1;
        // Au passage en arriere-plan : rappel de ce qui attend le manager (match du jour, offres, blessures, contrats non lus).
        void NotifyOnBackground()
        {
            if(launchMenuVisible||!careerSelected||Career?.life==null||Career.world==null)return;
            var requests=MobileNotifications.FromMessages(Career.life.messages,lastBackgroundNotifiedMessage,MobileNotifier.Enabled);
            if(Career.life.messages.Count>0)lastBackgroundNotifiedMessage=Career.life.messages.Max(m=>m.id);
            var ready=Career.MatchReadyNotification(Database);if(ready!=null&&notifiedMatchDay!=Career.life.day){requests.Insert(0,ready);notifiedMatchDay=Career.life.day;}
            foreach(var request in requests)MobileNotifier.Post(request);
        }
        // Apres un jour avance a l'ecran : uniquement si l'utilisateur a demandé les notifications meme application ouverte.
        void NotifyInForeground(int sinceMessage)
        {
            if(!MobileNotifier.ForegroundToo)return;
            foreach(var request in MobileNotifications.FromMessages(Career.life.messages,sinceMessage,MobileNotifier.Enabled))MobileNotifier.Post(request);
            var ready=Career.MatchReadyNotification(Database);if(ready!=null&&notifiedMatchDay!=Career.life.day){notifiedMatchDay=Career.life.day;MobileNotifier.Post(ready);}
        }
        void NotificationSettings(VisualElement s)
        {
            Heading(s,"Notifications");
            Text(s,"Notifications locales Android, sans connexion. Elles rappellent ce qui vous attend quand vous quittez l’application.","muted");
            foreach(var kind in MobileNotifications.All){var k=kind;var toggle=new Toggle(MobileNotifications.Label(k)){value=MobileNotifier.Enabled(k),name="notify-"+k};s.Add(toggle);toggle.RegisterValueChangedCallback(e=>{MobileNotifier.SetEnabled(k,e.newValue);if(e.newValue)MobileNotifier.RequestPermission();});}
            var foreground=new Toggle("Aussi quand l’application est ouverte"){value=MobileNotifier.ForegroundToo,name="notify-foreground"};s.Add(foreground);foreground.RegisterValueChangedCallback(e=>MobileNotifier.ForegroundToo=e.newValue);
            Button(s,"Tester une notification",()=>{MobileNotifier.RequestPermission();MobileNotifier.Post(new NotificationRequest{kind=NotificationKind.MatchReady,title="Touchline",body="Test : les notifications fonctionnent."});}).name="notify-test";
        }

        // ---- match rapide ----
        const float QuickMinutesPerSecond=10f;   // vitesse de lecture des temps forts (minutes de match par seconde réelle)
        void QuickMatchRun(MatchSimulation simulation)
        {
            if(delegatingMatch)return;if(arena!=null)arena.Paused=true;
            var panel=Modal("Match rapide");panel.name="quick-match";foreach(var button in panel.Query<Button>().ToList())button.style.display=DisplayStyle.None;
            var score=Text(panel,"0 – 0","analysis-score");score.name="quick-match-score";var progress=new ProgressBar{title="Coup d’envoi",lowValue=0,highValue=90};panel.Add(progress);
            Text(panel,"Seuls les buts et les grosses occasions sont affichés. La rencontre est intégralement simulée.","muted");
            var feed=Scroll(panel);feed.name="quick-match-feed";feed.style.maxHeight=Length.Percent(60);
            bool cancel=false,skip=false;var row=Row(panel,"match-controls");Button(row,"Passer",()=>skip=true).name="quick-match-skip";Button(row,"Revenir au match",()=>cancel=true).name="quick-match-cancel";
            delegatingMatch=true;StartCoroutine(QuickMatchFrames(simulation,score,progress,feed,()=>skip,()=>cancel));
        }
        IEnumerator QuickMatchFrames(MatchSimulation simulation,Label score,ProgressBar progress,ScrollView feed,Func<bool> skipped,Func<bool> cancelled)
        {
            Exception failure=null;var budget=new System.Diagnostics.Stopwatch();int next=0;float target=0;
            var order=FixtureDisplayOrder(simulation.State);
            while(!simulation.State.finished&&!cancelled()){
                if(applicationSuspended){yield return null;continue;}
                bool fast=skipped();if(!fast)target+=Time.unscaledDeltaTime*QuickMinutesPerSecond;
                budget.Restart();
                try{
                    do{simulation.AdvanceDelegatedStep();}
                    while(!simulation.State.finished&&budget.Elapsed.TotalMilliseconds<(fast?14:5)&&(fast||simulation.State.clock/simulation.State.SecondsPerMinute<target));
                    foreach(var h in QuickMatch.Extract(simulation.State,next,out next))AddQuickHighlight(feed,h);
                    progress.value=simulation.State.Minute;progress.title=simulation.State.Minute+"′";score.text=ClubName(order.HomeClub)+"  "+order.Score(simulation.State)+"  "+ClubName(order.AwayClub);
                }catch(Exception e){failure=e;}
                if(failure!=null)break;
                yield return null;
            }
            delegatingMatch=false;CloseModal();SaveSoon();
            if(failure!=null){Debug.LogException(failure);Message("La simulation a été interrompue : "+failure.Message);yield break;}
            if(simulation.State.finished){Career.ProcessMedicalEvents(Database);Career.RecordMatch(Database);Navigate("Club");DelegatedMatchRecap(simulation.State);}
            else{page="Match";Build();if(arena!=null)arena.Paused=true;}
        }
        void AddQuickHighlight(ScrollView feed,MatchHighlight h)
        {
            var card=Card(feed,"match-moment");card.name="quick-highlight-"+h.kind;
            string who=Database.Find(h.player)?.name;Text(card,h.minute+"′ · "+QuickMatch.KindLabel(h.kind)+(who!=null?" · "+who:"")+(h.kind=="goal"?"  ("+h.homeScore+"–"+h.awayScore+")":""),"section-title");
            if(!string.IsNullOrEmpty(h.text))Text(card,h.text,"muted");feed.scrollOffset=new Vector2(0,100000);
        }
    }
}
