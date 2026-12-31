using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.UIElements;
using Touchline.Core;

namespace Touchline.Editor
{
    // film/ui-refonte-menus-N : menus, gestes et positions de liste (plié et déplié « petite » ; menu aussi en paysage).
    // 1. Menu complet : aucune page de la barre de navigation n'y est répétée ; la recherche les trouve toujours.
    // 2. Histoire du club : quatre onglets.
    // 3. Noms : dans une ligne sans action (derniers résultats de l'accueil), toucher un nom ouvre sa fiche ou le choix des fiches.
    //    Relevé par page des noms affichés : touchables, ou portés par une ligne qui a sa propre action.
    // 4. Positions : sur chaque page du menu, la liste principale garde sa place après deux reconstructions (ce que fait toute action).
    // 5. Fenêtres : une fenêtre reconstruite sous le même titre garde la position de sa liste ; un autre titre repart du début.
    public static partial class CiUiScreens
    {
        static object AppField(string field)=>typeof(TouchlineApp).GetField(field,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(App);
        static void TapLabel(Label label)
        {
            SetField("serialAtClick",AppField("navigationSerial"));   // même état qu'après l'appui du doigt
            using(var e=ClickEvent.GetPooled()){e.target=label;label.SendEvent(e);}
        }
        static VisualElement TrialModal(string title,int rows)
        {
            var panel=(VisualElement)Call("Modal",title);var list=new ScrollView(ScrollViewMode.Vertical){name="essai-liste"};list.style.height=240;panel.Add(list);
            for(int i=0;i<rows;i++){var l=new Label("Ligne "+(i+1));l.style.height=40;list.Add(l);}
            return panel;
        }
        static List<Action> BuildMenusSteps()
        {
            var list=new List<Action>();var failures=new List<string>();int checks=0;
            list.Add(()=>{var c=App.Career;var db=App.Database;c.EnsureWorld(db);c.EnsureLife(db);
                // Trois rencontres du club ramenées aux jours passés puis simulées : l'accueil n'affiche que les résultats déjà joués.
                int back=0;foreach(var f in c.world.fixtures.Where(f=>!f.played&&f.league!="friendly"&&(f.home==c.club||f.away==c.club)).OrderBy(f=>f.day).Take(3).ToList()){f.day=c.life.day-3+back++;c.SimulateFixture(db,f);}
                audit.AppendLine("Préparation : "+c.world.fixtures.Count(f=>f.played&&(f.home==c.club||f.away==c.club))+" rencontre(s) jouée(s) par le club.");});
            foreach(var f in new[]{("plie",1080,2520,1),("deplie",2448,1848,0),("paysage",2520,1080,1)}){var (tag,width,height,size)=f;
                list.Add(()=>{PlayerPrefs.SetInt("interface-size",size);Resize(width,height);Call("Navigate","Finances");});list.Add(()=>{});
                // 1. Menu complet
                list.Add(()=>Call("MoreMenu"));list.Add(()=>{});
                list.Add(()=>{Capture(tag+"-menu");var tabs=((LayoutPlan)AppField("shellPlan")).rail?MenuCatalog.RailTabs:MenuCatalog.BottomTabs;
                    var entries=Root.Q<ScrollView>("directory-results").Query<Button>(className:"directory-entry").ToList().Select(b=>b.text).ToList();
                    int pages=MenuCatalog.AllPages.Count();var recent=((IEnumerable<string>)AppField("recentPages")).Select(MenuCatalog.Label).ToList();
                    var grouped=entries.Skip(recent.Count).ToList();
                    var repeated=tabs.Where(t=>t!=MenuCatalog.More&&grouped.Contains(MenuCatalog.Label(t))).ToList();
                    if(repeated.Count>0)throw new Exception(tag+" : page(s) de la barre répétée(s) dans le menu : "+string.Join(", ",repeated));
                    if(grouped.Count!=pages-(tabs.Length-1))throw new Exception(tag+" : "+grouped.Count+" entrée(s) au lieu de "+(pages-(tabs.Length-1)));
                    if(grouped.Distinct().Count()!=grouped.Count)throw new Exception(tag+" : entrée en double dans le menu");
                    audit.AppendLine(tag+" · menu : "+grouped.Count+" entrée(s) pour "+pages+" pages, "+recent.Count+" accès récent(s).");
                    Root.Q<TextField>("directory-search").value="effec";});
                list.Add(()=>{});
                list.Add(()=>{Capture(tag+"-menu-recherche");if(!Root.Q<ScrollView>("directory-results").Query<Button>(className:"directory-entry").ToList().Any(b=>b.text=="Effectif"))throw new Exception(tag+" : la recherche ne trouve plus Effectif");Call("CloseModal");});
                if(tag=="paysage")continue;
                // 2. Histoire du club
                list.Add(()=>{SetField("storyTab","trophees");Call("Navigate","Histoire du club");});list.Add(()=>{});
                list.Add(()=>{int tabs=Root.Query<Button>().ToList().Count(b=>(b.name??"").StartsWith("story-tab-",StringComparison.Ordinal));if(tabs!=4)throw new Exception(tag+" : "+tabs+" onglets dans Histoire du club");Click("story-tab-records");});
                list.Add(()=>{});
                list.Add(()=>{Capture(tag+"-histoire-records");CheckShell(tag+" · Histoire, records et légendes");if(Root.Q("story-records")==null||Root.Q("story-legends")==null)throw new Exception(tag+" : records ou légendes absents de l'onglet");Click("story-tab-saisons");});
                list.Add(()=>{});
                list.Add(()=>{Capture(tag+"-histoire-saisons");if(Root.Q("story-seasons")==null||Root.Q("story-ceremonies")==null)throw new Exception(tag+" : saisons ou cérémonies absentes de l'onglet");});
                // 3. Noms touchables
                list.Add(()=>Call("Navigate","Club"));list.Add(()=>{});
                list.Add(()=>{var card=Root.Q("manager-recent-results");if(card==null)throw new Exception(tag+" : carte des derniers résultats absente");ScrollIntoView(card);});list.Add(()=>{});
                list.Add(()=>{var row=Root.Q("manager-recent-results").Q<Label>(className:"tl-row-title");if(row==null)throw new Exception(tag+" : aucun résultat affiché");Capture(tag+"-resultats");TapLabel(row);});
                list.Add(()=>{});
                list.Add(()=>{var modal=Root.Q(className:"modal-panel");if(modal==null)throw new Exception(tag+" : toucher un résultat n'ouvre aucune fiche");
                    Capture(tag+"-resultat-touche");audit.AppendLine(tag+" · résultat touché : « "+modal.Q<Label>(className:"heading")?.text+" », "+modal.Query<Button>("name-choice").ToList().Count+" fiche(s) proposée(s).");Call("CloseModal");});
                // Relevé des noms, page par page, puis 4. positions des listes
                foreach(var page in MenuCatalog.AllPages.Where(p=>p!="Match"&&p!="Changer de club")){var id=page;float wanted=0;bool scrollable=false;string where=tag+" · "+MenuCatalog.Label(id);
                    list.Add(()=>{if(tag=="deplie")ResizeHalf(width,height);Call("Navigate",id);});
                    list.Add(()=>{var content=Root.Q(className:"content");int links=0,inRows=0;
                        foreach(var l in content.Query<Label>().ToList().Where(l=>Visible(l)&&!string.IsNullOrEmpty(l.text)&&l.text.Length<=60&&Call("ResolveName",l.text)!=null)){
                            bool action=false;for(VisualElement v=l;v!=null&&v!=content;v=v.parent)if(v is Button&&!v.ClassListContains("tl-item-static")){action=true;break;}
                            if(action)inRows++;else links++;}
                        var s=MainScroll();scrollable=s!=null&&MaxOffset(s)>60;
                        audit.AppendLine(where+" : "+links+" nom(s) touchable(s), "+inRows+" dans une ligne à action"+(scrollable?"":" ; tient sans défiler"));
                        if(scrollable){s.scrollOffset=new Vector2(0,Mathf.Round(Mathf.Min(ScrollWanted,MaxOffset(s)*.6f)));wanted=s.scrollOffset.y;}});
                    list.Add(()=>{if(scrollable){Call("Build");Call("Build");}});
                    list.Add(()=>{if(!scrollable)return;var s=MainScroll();checks++;
                        if(s==null)failures.Add(where+" : liste absente après reconstruction");
                        else if(Mathf.Abs(s.scrollOffset.y-wanted)>ScrollTolerance)failures.Add(where+" : "+wanted.ToString("0")+" -> "+s.scrollOffset.y.ToString("0"));});
                }
                // 5. Fenêtres
                list.Add(()=>{Resize(width,height);Call("Navigate","Club");});
                list.Add(()=>TrialModal("Liste d’essai",40));list.Add(()=>{});
                list.Add(()=>Root.Q<ScrollView>("essai-liste").scrollOffset=new Vector2(0,400));list.Add(()=>{});
                list.Add(()=>TrialModal("Liste d’essai",40));list.Add(()=>{});
                list.Add(()=>{float y=Root.Q<ScrollView>("essai-liste").scrollOffset.y;checks++;if(Mathf.Abs(y-400)>ScrollTolerance)failures.Add(tag+" · fenêtre reconstruite : 400 -> "+y.ToString("0"));Capture(tag+"-fenetre-reconstruite");TrialModal("Autre liste",40);});
                list.Add(()=>{});
                list.Add(()=>{float y=Root.Q<ScrollView>("essai-liste").scrollOffset.y;checks++;if(y>ScrollTolerance)failures.Add(tag+" · autre fenêtre : lue à "+y.ToString("0")+" au lieu du début");Call("CloseModal");});
            }
            list.Add(()=>{audit.AppendLine(checks+" contrôle(s) de position, "+failures.Count+" échec(s)."+(failures.Count>0?"\n"+string.Join("\n",failures):""));
                if(failures.Count>0)throw new Exception(failures.Count+" liste(s) déplacée(s) : "+string.Join(" ; ",failures.Take(6)));});
            return list;
        }
    }
}
