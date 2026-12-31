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
        string socialFilter="tous";
        // Couleur du liseré vue du club dirigé : la joie de la tribune adverse est une mauvaise nouvelle.
        static string SocialTone(SocialPost p)=>p.kind==SocialReactions.Rival?(p.tone=="joie"?ToneRed:p.tone=="deception"?ToneLime:ToneNeutral):p.tone=="joie"||p.tone=="triomphe"||p.tone=="exploit"?ToneLime:p.tone=="colere"?ToneRed:p.tone=="deception"?ToneOrange:ToneNeutral;
        static string SocialKindTone(string kind)=>kind==SocialReactions.Rival?ToneRed:kind=="journalist"?ToneBlue:kind=="pundit"?ToneViolet:kind=="club"?ToneLime:ToneNeutral;
        // Une publication : qui parle (nom, rôle), de quoi (sujet), le texte. Les noms de joueurs et de clubs du texte ouvrent leur fiche (NameLinks).
        static VisualElement SocialPostCard(VisualElement parent,SocialPost p,bool compact)
        {
            var card=Card(parent,"social-post");card.name="social-post-"+p.id;card.AddToClassList("social-post-"+SocialTone(p));var head=Row(card,"social-post-head");
            Text(head,p.name,"social-post-name");Badge(head,SocialFeed.KindLabel(p.kind),SocialKindTone(p.kind));if(!compact)Badge(head,SocialReactions.TopicLabel(p.topic),ToneNeutral);
            if(!compact)Text(card,p.handle+" · "+Core.Career.Epoch.AddDays(p.day).ToString("dd MMM",French),"muted");
            Text(card,p.text,"social-post-text");if(!compact)Text(card,"♥ "+p.likes+"   ↻ "+p.shares,"footnote");
            return card;
        }
        void SocialPage()
        {
            var s=Scroll(content);s.name="social-workspace";s.AddToClassList("cr-page");var hero=Card(s,"academy-hero");
            float mood=Career.TribuneMood;Text(hero,SocialFeed.MoodLabel(mood)+" · humeur "+mood.ToString("0")+" / 100","section-title").name="social-mood";
            var bar=new ProgressBar{value=mood,lowValue=0,highValue=100,name="social-mood-bar"};hero.Add(bar);
            Text(hero,"Supporters, journalistes, consultants et tribune adverse réagissent à vos résultats et à vos choix : composition, mentalité, départs, prolongations, déclarations. Comptes entièrement fictifs.","muted");
            var all=Career.SocialFeedPosts(60);VisualElement strip=null;var list=new VisualElement{name="social-posts"};
            void Show(string filter)
            {
                socialFilter=filter;foreach(var f in SocialReactions.Filters)strip.Q<Button>("social-filter-"+f.key)?.EnableInClassList("active",f.key==filter);
                list.Clear();var posts=all.Where(p=>SocialReactions.Matches(p,filter)).ToList();
                if(posts.Count==0)Text(list,all.Count==0?"Aucune publication pour l’instant. Le fil s’anime après vos matchs, vos signatures et vos conférences de presse.":"Aucune publication de ce type pour l’instant.","empty-state");
                foreach(var p in posts)SocialPostCard(list,p,false);
            }
            // Nouveau filtre : le fil se lit depuis le début (aucune reconstruction de l’écran).
            strip=TabStrip(s,SocialReactions.Filters.Select(f=>(f.key,f.label,"social-filter-"+f.key)).ToArray(),socialFilter,f=>{Show(f);CancelScrollRestore();s.scrollOffset=Vector2.zero;});
            strip.name="social-filters";s.Add(list);Show(socialFilter);
        }
        // Accueil : les trois dernières publications, une touche ouvre le fil.
        void HomeNewsFeed(VisualElement grid)
        {
            if(Career.world==null)return;var posts=Career.SocialFeedPosts(HomeNewsRows);if(posts.Count==0)return;
            var card=SectionCard(grid,"Fil d’actualité","Tout voir",()=>Navigate("Réseaux"),"manager-news");
            foreach(var p in posts)SocialPostCard(card,p,true);
        }
        const int HomeNewsRows=3;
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
