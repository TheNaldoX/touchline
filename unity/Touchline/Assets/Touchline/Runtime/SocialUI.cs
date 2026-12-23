using System;
using System.Linq;
using Touchline.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Touchline
{
    // Pages « Réseaux » (fil fictif + humeur des tribunes), « Succès » et résumé des jours simulés. Charte InterfaceKit : cartes, pastilles, texte.
    public sealed partial class TouchlineApp
    {
        void SocialPage()
        {
            var s=Scroll(content);s.name="social-workspace";s.AddToClassList("cr-page");var hero=Card(s,"academy-hero");Heading(hero,"Réseaux");
            float mood=Career.TribuneMood;Text(hero,SocialFeed.MoodLabel(mood)+" · humeur "+mood.ToString("0")+" / 100","section-title").name="social-mood";
            var bar=new ProgressBar{value=mood,lowValue=0,highValue=100,name="social-mood-bar"};hero.Add(bar);
            Text(hero,"Comptes et personnes entièrement fictifs : supporters, journalistes et consultants réagissent aux matchs, transferts et conférences de presse.","muted");
            var posts=Career.SocialFeedPosts(40);
            if(posts.Count==0)Text(s,"Aucune publication pour l’instant. Le fil s’anime après vos matchs, vos signatures et vos conférences de presse.","empty-state");
            foreach(var p in posts){
                var card=Card(s,"social-post");card.name="social-post-"+p.id;var head=Row(card,"academy-player-heading");
                Text(head,p.name,"section-title");Text(head,SocialFeed.KindLabel(p.kind),"pill");
                Text(card,p.handle+" · "+Core.Career.Epoch.AddDays(p.day).ToString("dd MMM",French),"muted");
                Text(card,p.text,"body-text");Text(card,"♥ "+p.likes+"   ↻ "+p.shares,"footnote");
            }
        }
        void AchievementsPage()
        {
            var s=Scroll(content);s.name="achievements-workspace";s.AddToClassList("cr-page");var hero=Card(s,"academy-hero");Heading(hero,"Succès");
            Text(hero,Career.AchievementsUnlocked+" / "+Achievements.All.Length+" débloqués","section-title").name="achievements-count";
            Text(hero,"Les succès se débloquent en jouant ; une notification arrive dans la boîte de réception.","muted");
            var grid=Row(s,"cr-grid");grid.EnableInClassList("cr-grid-two",shellPlan.twoPane);
            foreach(var def in Achievements.All.OrderByDescending(d=>Career.AchievementOf(d.id).Unlocked).ThenBy(d=>Array.IndexOf(Achievements.All,d))){
                var item=Career.AchievementOf(def.id);var card=Card(grid,"academy-player");card.name="achievement-"+def.id;var head=Row(card,"academy-player-heading");
                Text(head,def.name,"section-title");Text(head,item.Unlocked?"Débloqué":item.value+" / "+def.target,"pill");
                Text(card,def.description,"muted");
                if(!item.Unlocked&&def.target>1){var bar=new ProgressBar{value=item.value,lowValue=0,highValue=def.target};card.Add(bar);}
            }
        }
        void SimulationSummaryModal(SimulationSummary summary)
        {
            var panel=Modal("Jours simulés");panel.name="simulation-summary";var body=Scroll(panel);
            foreach(var line in summary.Lines(Database))Text(body,line,line.StartsWith("•")?"muted":"body-text");
            if(Career.life.day>=Career.life.nextFixture)Button(panel,"Préparer le match",()=>{CloseModal();Navigate("Match");}).AddToClassList("primary");
            else if(summary.stoppedOnDecision)Button(panel,"Ouvrir la boîte de réception",()=>{CloseModal();Navigate("Messages");}).AddToClassList("primary");
            Button(panel,"Fermer",CloseModal).name="simulation-summary-close";
        }
    }
}
