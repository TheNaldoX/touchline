using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using Touchline.Core;

namespace Touchline.Editor
{
    // film/ui-scroll-refonte-N : une liste défilée ne remonte jamais seule. Pour chaque écran de liste et chaque format :
    // défiler, reconstruire deux fois de suite, faire passer un jour, changer de page et revenir, puis comparer la position.
    public static partial class CiUiScreens
    {
        // Fold déplié : taille des captures d'origine du téléphone (2448×1848), aux deux tailles d'interface utiles.
        static readonly (string tag,int width,int height,int size)[] UxFormats={("deplie",2448,1848,1),("deplie-petite",2448,1848,0),("plie",1080,2520,1),("paysage",2520,1080,1)};
        const float ScrollTolerance=2f,ScrollWanted=360f;
        static ScrollView MainScroll()=>Root.Q(className:"content").Query<ScrollView>().ToList()
            .Where(s=>s.mode!=ScrollViewMode.Horizontal&&s.contentViewport.layout.height>40).OrderByDescending(s=>s.contentViewport.layout.height*s.contentViewport.layout.width).FirstOrDefault();
        static float MaxOffset(ScrollView s)=>Mathf.Max(0,s.contentContainer.layout.height-s.contentViewport.layout.height);

        static List<Action> BuildScrollKeeperSteps()
        {
            var list=new List<Action>();int checks=0;
            var pages=new (string label,string page,string field,object tab)[]{("Marché","Recrutement","recruitmentTab","Marché"),("Synthèse du recrutement","Recrutement","recruitmentTab","Synthèse"),("Effectif","Effectif",null,null),("Boîte de réception","Messages",null,null),
                ("Calendrier","Calendrier","calendarTab","Calendrier"),("Finances","Finances","financeTab","Budget"),("Partenaires","Finances","financeTab","Partenaires"),("Centre des données","Données",null,null)};
            list.Add(()=>{var c=App.Career;c.EnsureWorld(App.Database);var squad=App.Database.Squad(c.club);for(int i=0;i<30;i++)c.Mail("Contact "+i,"Sujet "+i,"Message de contrôle du défilement.",squad[i%squad.Count].id,"info");});
            foreach(var f in UxFormats){var format=f;
                list.Add(()=>{PlayerPrefs.SetInt("interface-size",format.size);Resize(format.width,format.height);Call("Navigate","Club");});list.Add(()=>{});
                foreach(var p in pages){var target=p;float wanted=0;bool scrollable=false;string where=format.tag+" · "+target.label;
                    void Check(string moment){if(!scrollable)return;var s=MainScroll();if(s==null)throw new Exception(where+" : liste absente "+moment);checks++;
                        if(Mathf.Abs(s.scrollOffset.y-wanted)>ScrollTolerance)throw new Exception(where+" : position "+s.scrollOffset.y+" au lieu de "+wanted+" "+moment);}
                    list.Add(()=>{if(target.field!=null)SetField(target.field,target.tab);Call("Navigate",target.page);});
                    list.Add(()=>{var s=MainScroll();scrollable=s!=null&&MaxOffset(s)>60;if(!scrollable){audit.AppendLine(where+" : tient sans défiler.");return;}s.scrollOffset=new Vector2(0,Mathf.Round(Mathf.Min(ScrollWanted,MaxOffset(s)*.6f)));wanted=s.scrollOffset.y;});
                    list.Add(()=>{Call("Build");Call("Build");});           // deux rafraîchissements avant toute mise en page
                    list.Add(()=>{Check("après deux reconstructions");Call("Navigate","Club");});
                    list.Add(()=>Call("ContinueDay"));                      // un jour passe, de nouveaux messages arrivent
                    list.Add(()=>{Call("CloseModal");if(target.page=="Messages")wanted=-1;Call("HistoryStep",false);});
                    list.Add(()=>{if(wanted>=0)Check("au retour après un jour");else if(scrollable&&MainScroll().scrollOffset.y<ScrollTolerance)throw new Exception(where+" : remontée en haut au retour");Capture(format.tag+"-"+Array.IndexOf(pages,target)+"-retour");});
                }
                // Continuer depuis une liste, puis Retour : même écran, même position.
                float squadAt=0;bool squadScrolls=false;
                list.Add(()=>Call("Navigate","Effectif"));
                list.Add(()=>{var s=MainScroll();squadScrolls=MaxOffset(s)>60;s.scrollOffset=new Vector2(0,Mathf.Min(300,MaxOffset(s)));squadAt=s.scrollOffset.y;});
                list.Add(()=>Call("ContinueDay"));
                list.Add(()=>{Call("CloseModal");Call("HistoryStep",false);});
                list.Add(()=>{if(Root.Q("squad-list")==null)throw new Exception(format.tag+" : Retour après Continuer ne ramène pas à l'effectif");if(squadScrolls&&Mathf.Abs(MainScroll().scrollOffset.y-squadAt)>ScrollTolerance)throw new Exception(format.tag+" : effectif remonté après Continuer");checks++;
                    // Épingler un joueur ne bouge pas la liste ; changer de filtre repart du début des résultats.
                    var row=Root.Q<ListView>("squad-list").Query<Button>(className:"squad-fav").ToList().First();using(var e=NavigationSubmitEvent.GetPooled()){e.target=row;row.SendEvent(e);}});
                list.Add(()=>{if(squadScrolls&&Mathf.Abs(MainScroll().scrollOffset.y-squadAt)>ScrollTolerance)throw new Exception(format.tag+" : effectif déplacé par un favori");checks++;Root.Q<DropdownField>("squad-sort").value="Nom";});
                list.Add(()=>{if(MainScroll().scrollOffset.y>ScrollTolerance)throw new Exception(format.tag+" : nouvel ordre lu au milieu de la liste");Root.Q<DropdownField>("squad-sort").value="Sélection";checks++;});
                // Menu latéral : ouvrir une page ne fait pas remonter le menu, et la page ouverte y reste visible.
                float menuAt=0;
                list.Add(()=>{var menu=Root.Q<ScrollView>("nav-list");if(menu==null){audit.AppendLine(format.tag+" : pas de menu latéral dans ce format.");return;}menu.ScrollTo(Root.Q("manager-nav-Finances"));});
                list.Add(()=>{var menu=Root.Q<ScrollView>("nav-list");if(menu==null)return;menuAt=menu.scrollOffset.y;if(menuAt<60)throw new Exception(format.tag+" : le menu devrait défiler");Click("manager-nav-Finances");});
                list.Add(()=>{var menu=Root.Q<ScrollView>("nav-list");if(menu==null)return;Capture(format.tag+"-menu");if(Mathf.Abs(menu.scrollOffset.y-menuAt)>ScrollTolerance)throw new Exception(format.tag+" : menu remonté de "+menuAt+" à "+menu.scrollOffset.y);checks++;});
            }
            // Pli puis dépli : la proportion parcourue est gardée.
            list.Add(()=>{PlayerPrefs.SetInt("interface-size",1);Resize(UxFormats[0].width,UxFormats[0].height);SetField("recruitmentTab","Marché");Call("Navigate","Recrutement");});
            list.Add(()=>MainScroll().scrollOffset=new Vector2(0,5000));
            list.Add(()=>Resize(UxFormats[2].width,UxFormats[2].height));list.Add(()=>{});
            list.Add(()=>{if(MainScroll().scrollOffset.y<1000)throw new Exception("Marché remonté au pli : "+MainScroll().scrollOffset.y);checks++;audit.AppendLine(checks+" contrôles de position effectués.");});
            return list;
        }
    }
}
