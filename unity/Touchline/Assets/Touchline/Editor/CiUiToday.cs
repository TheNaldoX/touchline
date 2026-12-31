using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using Touchline.Core;

namespace Touchline.Editor
{
    // film/ui-refonte-aujourdhui-N : « À faire aujourd'hui » de l'accueil aux formats du Fold (plié, paysage, déplié).
    // Décisions préparées : deux avis médicaux, un dossier de vestiaire, des messages non lus, un chantier financé.
    // Contrôles : gestes rapides de 48 unités au moins, dans l'écran ; une touche règle la décision sans changer d'écran
    // ni faire remonter la liste ; l'argent passe par une confirmation ; « Annuler » rend les messages non lus.
    public static partial class CiUiScreens
    {
        static void TodayChecks(string where,bool expectQuicks=true)
        {
            var screen=Root.worldBound;var problems=new List<string>();var card=Root.Q("manager-decisions");
            if(card==null)throw new Exception(where+" : carte des décisions absente");
            if(Root.Q(className:"modal-panel")==null)CheckShell(where);
            var quicks=card.Query<Button>(className:"kit-task-quick").ToList().Where(Visible).ToList();
            if(expectQuicks&&quicks.Count==0)problems.Add("aucun geste rapide");
            foreach(var b in quicks){var r=b.worldBound;
                if(r.height<47.5f||r.width<47.5f)problems.Add("cible "+b.name+" "+r.width.ToString("0")+"x"+r.height.ToString("0"));
                if(r.xMin<screen.xMin-1||r.xMax>screen.xMax+1)problems.Add("coupé "+b.name);}
            foreach(var l in card.Query<Label>().ToList().Where(l=>Visible(l)&&!string.IsNullOrEmpty(l.text)))if(l.resolvedStyle.fontSize<11.9f)problems.Add("texte sous 12 : "+Short(l.text));
            audit.AppendLine(where+" · "+quicks.Count+" geste(s) rapide(s) : "+string.Join(", ",quicks.Select(b=>b.text))+(problems.Count==0?"":" · "+string.Join(" ; ",problems.Distinct().Take(8))));
            if(problems.Count>0)throw new Exception(where+" : "+string.Join(" ; ",problems.Distinct().Take(8)));
        }
        static List<Action> BuildTodaySteps()
        {
            var list=new List<Action>();float kept=0;
            list.Add(()=>{var c=App.Career;var db=App.Database;c.EnsureWorld(db);c.EnsureLife(db);c.life.managerBanUntil=-1;c.life.cash=Math.Max(c.life.cash,5000000);
                var squad=db.Squad(c.club);c.OpenInjury(db,squad[3].id,"muscle");c.OpenInjury(db,squad[7].id,"bruise");
                var s=c.EnsureStories();s.events.Add(new StoryEvent{id=++s.serial,day=c.life.day,due=c.life.day+2,kind=StoryRules.Echo,title="Vos propos reviennent",text="Une phrase de conférence de presse circule dans le vestiaire.",options=StoryRules.Options(StoryRules.Echo).Select(o=>o.key).ToArray()});
                c.life.projects.Add(new FacilityProject{kind="medical",status="approved",funding="board",level=c.Level("medical")+1,cost=400000,contribution=150000,requested=c.life.day,due=c.life.day+3});
                for(int i=0;i<4;i++)c.Mail("Adjoint","Point du jour "+(i+1),"Message de contrôle.",null,"info");
                // Registre des promesses et marché : une promesse ouverte, un transfert du jour entre deux clubs du championnat.
                c.Promises().Add(new PromiseRecord{id=9001,player=squad[5].id,kind=PromiseKinds.Role,made=c.life.day,due=c.life.day+30});
                var league=db.clubs.First(x=>x.id==c.club).league;var others=db.clubs.Where(x=>x.league==league&&x.id!=c.club).Take(2).ToList();
                c.world.aiTransfers.Add(new AiTransferRecord{player=db.Squad(others[0].id)[0].id,seller=others[0].id,buyer=others[1].id,year=c.world.year,day=c.life.day,fee=3000000});
                SetField("homeAllTasks",true);
                // Rendu logiciel : une image dure plusieurs secondes, le bandeau « Annuler » (6 s) disparaîtrait avant la capture.
                typeof(TouchlineApp).GetField("UndoDurationMs",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic).SetValue(null,600000L);});
            foreach(var f in new[]{("plie",1080,2520,1),("paysage",2520,1080,1),("deplie",2448,1848,0)}){var (tag,width,height,size)=f;
                void Shot(string name,bool quicks=true){list.Add(()=>{});list.Add(()=>{Capture(tag+"-"+name);TodayChecks(tag+" · "+name,quicks);});}
                list.Add(()=>{PlayerPrefs.SetInt("interface-size",size);Resize(width,height);Call("Navigate","Club");});Shot("decisions");
                if(tag=="plie"){
                    // Liste descendue : le geste ne doit pas la faire remonter.
                    list.Add(()=>{var s=Root.Q<ScrollView>("manager-dashboard");var row=Root.Q("manager-quick-story");if(s==null||row==null)throw new Exception("Dossier de vestiaire absent de l'accueil");float max=Mathf.Max(0,s.contentContainer.layout.height-s.contentViewport.layout.height);s.scrollOffset=new Vector2(0,Mathf.Min(260,max));});   // liste descendue pour de bon : le geste se trouve encore dans la partie affichée
                    list.Add(()=>{kept=Root.Q<ScrollView>("manager-dashboard").scrollOffset.y;Capture(tag+"-avant-geste");Click("manager-quick-story-soften");});
                    list.Add(()=>{});
                    list.Add(()=>{var c=App.Career;if(c.OpenStories().Any())throw new Exception("Le dossier de vestiaire est resté ouvert après le geste rapide");
                        float now=Root.Q<ScrollView>("manager-dashboard").scrollOffset.y;float max=Mathf.Max(0,Root.Q<ScrollView>("manager-dashboard").contentContainer.layout.height-Root.Q<ScrollView>("manager-dashboard").contentViewport.layout.height);
                        audit.AppendLine(tag+" · dossier réglé en une touche ; défilement "+kept.ToString("0")+" -> "+now.ToString("0")+" (maximum "+max.ToString("0")+").");
                        if(Mathf.Abs(now-Mathf.Min(kept,max))>2f)throw new Exception("La liste a bougé après le geste : "+kept+" -> "+now);
                        Capture(tag+"-apres-geste");});
                    list.Add(()=>{var s=Root.Q<ScrollView>("manager-dashboard");if(s!=null)s.scrollOffset=Vector2.zero;});
                }
                if(tag=="paysage"){
                    list.Add(()=>Click("manager-quick-medical-conservative"));list.Add(()=>{});
                    list.Add(()=>{var c=App.Career;if(c.TodayPendingMedical(App.Database).Count>0)throw new Exception("Avis médical toujours en attente");if(Root.Q("manager-decision-medical")!=null)throw new Exception("La tâche médicale est restée affichée");
                        audit.AppendLine(tag+" · avis médicaux réglés en une touche.");Capture(tag+"-apres-medical");});
                }
                if(tag=="deplie"){
                    long cash=0;
                    list.Add(()=>{cash=App.Career.life.cash;Click("manager-quick-facilities-start");});list.Add(()=>{});
                    list.Add(()=>{if(Root.Q(className:"modal-panel")==null||App.Career.life.cash!=cash)throw new Exception("Chantier lancé sans confirmation");Capture(tag+"-confirmation");Click("Confirmer");});
                    list.Add(()=>{});
                    list.Add(()=>{if(App.Career.life.cash!=cash-250000)throw new Exception("Part du club non débitée : "+(cash-App.Career.life.cash));audit.AppendLine(tag+" · chantier lancé après confirmation, 250 000 € débités.");Capture(tag+"-apres-chantier");});
                    int unread=0;
                    list.Add(()=>{unread=App.Career.life.messages.Count(m=>!m.read);Click("manager-quick-inbox-read");});list.Add(()=>{});
                    list.Add(()=>{if(App.Career.life.messages.Any(m=>!m.read))throw new Exception("Messages encore non lus");if(Root.Q("kit-undo")==null)throw new Exception("Bandeau Annuler absent");Capture(tag+"-apres-lu");Click("kit-undo-action");});
                    list.Add(()=>{});
                    list.Add(()=>{if(Root.Q("manager-decision-word")==null)throw new Exception("Promesse à tenir absente de l'accueil");if(Root.Q("manager-decision-market")==null)throw new Exception("Mouvement du marché absent de l'accueil");});
                    list.Add(()=>{int now=App.Career.life.messages.Count(m=>!m.read);if(now!=unread)throw new Exception("Annuler n'a pas rendu les messages non lus : "+now+" au lieu de "+unread);audit.AppendLine(tag+" · "+unread+" message(s) marqués lus puis rendus par Annuler.");Capture(tag+"-apres-annuler");Click("manager-decision-market");});
                    list.Add(()=>{});
                    list.Add(()=>{if(Root.Q<Button>("market-lists-tab-moves")==null)throw new Exception("Le mouvement du marché n'ouvre pas la liste des mouvements");audit.AppendLine(tag+" · mouvement du marché : ouvre Recrutement > Listes > Mouvements.");Capture(tag+"-marche");});
                }
            }
            return list;
        }
    }
}
