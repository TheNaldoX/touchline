using System;
using System.Collections.Generic;
using System.IO;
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
        // Fold déplié : les deux tailles de capture reçues (2448×1848 et 2212×1670), en interface normale et petite.
        static readonly (string tag,int width,int height,int size)[] UxFormats={("deplie",2448,1848,1),("deplie-petite",2448,1848,0),("deplie-2212",2212,1670,1),("deplie-2212-petite",2212,1670,0),("plie",1080,2520,1),("paysage",2520,1080,1)};
        // Rendu logiciel lent (~6 s par image à 2448×1848) : 3 images suffisent à la mise en page, StepSeconds laisse le temps au replacement des listes.
        const int RefonteStepFrames=3;const float RefonteTimeoutSeconds=6600;static bool RefonteFilm=>Path.GetFileName(Output).StartsWith("ui-refonte",StringComparison.Ordinal)||Path.GetFileName(Output).StartsWith("ui-scroll-refonte",StringComparison.Ordinal)||Path.GetFileName(Output).StartsWith("ui-mercato",StringComparison.Ordinal)||Path.GetFileName(Output).StartsWith("ui-messages",StringComparison.Ordinal)||Path.GetFileName(Output).StartsWith("ui-journee",StringComparison.Ordinal)||Path.GetFileName(Output).StartsWith("ui-lotE",StringComparison.Ordinal);
        const float ScrollTolerance=2f,ScrollWanted=360f;
        static ScrollView MainScroll()=>Root.Q(className:"content").Query<ScrollView>().ToList()
            .Where(s=>s.mode!=ScrollViewMode.Horizontal&&s.contentViewport.layout.height>40).OrderByDescending(s=>s.contentViewport.layout.height*s.contentViewport.layout.width).FirstOrDefault();
        // Moitié des pixels en largeur et hauteur : même proportion, donc mêmes unités d’interface, quatre fois moins de rendu.
        static void ResizeHalf(int width,int height)=>Resize(width/2,height/2);
        static float MaxOffset(ScrollView s)=>Mathf.Max(0,s.contentContainer.layout.height-s.contentViewport.layout.height);

        static List<Action> BuildScrollKeeperSteps()
        {
            var list=new List<Action>();int checks=0;
            var pages=new (string label,string page,string field,object tab)[]{("Marché","Recrutement","recruitmentTab","Marché"),("Synthèse du recrutement","Recrutement","recruitmentTab","Synthèse"),("Effectif","Effectif",null,null),("Boîte de réception","Messages",null,null),
                ("Calendrier","Calendrier","calendarTab","Calendrier"),("Finances","Finances","financeTab","Budget"),("Partenaires","Finances","financeTab","Partenaires"),("Centre des données","Données",null,null),("Entraînement","Vestiaire","lockerTab","Entraînement"),("Humeur","Vestiaire","lockerTab","Humeur"),("Santé","Santé",null,null),("Staff","Staff et délégation","staffTab","Postes")};
            list.Add(()=>{var c=App.Career;c.EnsureWorld(App.Database);var squad=App.Database.Squad(c.club);for(int i=0;i<30;i++)c.Mail("Contact "+i,"Sujet "+i,"Message de contrôle du défilement.",squad[i%squad.Count].id,"info");});
            bool views=Path.GetFileName(Output).Contains("-vues"); // film/ui-refonte-vues-N : captures et contrôles communs seulement, deux fois plus court
            foreach(var f in UxFormats.Where(x=>!x.tag.StartsWith("deplie-2212")&&(!views||x.tag=="deplie-petite"||x.tag=="plie"))){var format=f;
                list.Add(()=>{PlayerPrefs.SetInt("interface-size",format.size);ResizeHalf(format.width,format.height);Call("Navigate","Club");});list.Add(()=>{});
                // Écrans un par un : le format du propriétaire et le plié ; les autres formats passent les contrôles communs plus bas.
                foreach(var p in !views&&(format.tag=="deplie-petite"||format.tag=="plie")?pages:pages.Take(0)){var target=p;float wanted=0;bool scrollable=false;string where=format.tag+" · "+target.label;
                    void Check(string moment){if(!scrollable)return;var s=MainScroll();if(s==null)throw new Exception(where+" : liste absente "+moment);checks++;
                        if(Mathf.Abs(s.scrollOffset.y-wanted)>ScrollTolerance)throw new Exception(where+" : position "+s.scrollOffset.y+" au lieu de "+wanted+" "+moment);}
                    list.Add(()=>{if(target.field!=null)SetField(target.field,target.tab);Call("Navigate",target.page);});
                    list.Add(()=>{var s=MainScroll();scrollable=s!=null&&MaxOffset(s)>60;if(!scrollable){audit.AppendLine(where+" : tient sans défiler.");return;}s.scrollOffset=new Vector2(0,Mathf.Round(Mathf.Min(ScrollWanted,MaxOffset(s)*.6f)));wanted=s.scrollOffset.y;});
                    list.Add(()=>{Call("Build");Call("Build");});           // deux rafraîchissements avant toute mise en page
                    list.Add(()=>{Check("après deux reconstructions");Call("Navigate","Club");});
                    list.Add(()=>Call("ContinueDay"));                      // un jour passe, de nouveaux messages arrivent
                    list.Add(()=>{Call("CloseModal");if(target.page=="Messages")wanted=-1;Call("HistoryStep",false);});
                    list.Add(()=>{if(wanted>=0)Check("au retour après un jour");else if(scrollable&&MainScroll().scrollOffset.y<ScrollTolerance)throw new Exception(where+" : remontée en haut au retour");});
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
                // Menu complet : rouvert là où il a été laissé.
                float menuAt=0;
                list.Add(()=>Call("MoreMenu"));
                list.Add(()=>{var menu=Root.Q<ScrollView>("directory-results");menu.scrollOffset=new Vector2(0,MaxOffset(menu)*.7f);menuAt=menu.scrollOffset.y;Call("Navigate","Finances");});
                list.Add(()=>Call("MoreMenu"));
                list.Add(()=>{var menu=Root.Q<ScrollView>("directory-results");Capture(format.tag+"-menu");var active=menu.Q(className:"active");var view=menu.contentViewport.worldBound;if(menuAt>60&&menu.scrollOffset.y<ScrollTolerance)throw new Exception(format.tag+" : menu remonté en haut");if(active==null||active.worldBound.yMin<view.yMin-2||active.worldBound.yMax>view.yMax+2)throw new Exception(format.tag+" : page ouverte hors du menu visible");checks++;Call("CloseModal");});
            }
            // Pli puis dépli : la proportion parcourue est gardée.
            list.Add(()=>{PlayerPrefs.SetInt("interface-size",1);ResizeHalf(UxFormats[0].width,UxFormats[0].height);SetField("recruitmentTab","Marché");Call("Navigate","Recrutement");});
            list.Add(()=>MainScroll().scrollOffset=new Vector2(0,5000));
            list.Add(()=>ResizeHalf(1080,2520));list.Add(()=>{});
            list.Add(()=>{if(MainScroll().scrollOffset.y<1000)throw new Exception("Marché remonté au pli : "+MainScroll().scrollOffset.y);checks++;audit.AppendLine(checks+" contrôles de position effectués.");});
            return list;
        }

        // film/ui-refonte-N (ou ui-refonte-vues-N) : coquille, accueil et écrans existants dans la coquille, aux quatre formats réels.
        const float MinContentShare=.70f;
        static List<Action> BuildRefonteSteps()
        {
            var list=new List<Action>();
            list.Add(()=>{var c=App.Career;c.EnsureWorld(App.Database);var squad=App.Database.Squad(c.club);c.Mail("Agent","Offre de transfert","Un club propose un échange.",squad[2].id,"transfer");
                c.life.medical.Add(new MedicalCase{id=c.life.serial+1,player=squad[1].id,diagnosis="Gêne à la cuisse",remaining=9,opened=c.life.day,closed=-1,treatment="pending"});});
            foreach(var f in UxFormats){var format=f;
                list.Add(()=>{PlayerPrefs.SetInt("interface-size",format.size);Resize(format.width,format.height);Call("Navigate","Club");});list.Add(()=>{});
                bool second=format.tag.StartsWith("deplie-2212"); // mêmes unités que 2448×1848 : deux écrans suffisent
                foreach(var page in second?new[]{"Club","Recrutement"}:new[]{"Club","Recrutement","Effectif","Messages","Finances","Calendrier","Tactique","Données","Direction","Infrastructures","Vestiaire","Santé","Staff et délégation","Carrière","Réglages"}){var id=page;
                    list.Add(()=>{if(id=="Recrutement")SetField("recruitmentTab","Marché");Call("Navigate",id);});
                    list.Add(()=>{Capture(format.tag+"-"+Array.IndexOf(MenuCatalog.AllPages.ToArray(),id).ToString("00")+"-"+id.Replace("é","e"));CheckShell(format.tag+" · "+id);});}
                if(second)continue;
                list.Add(()=>Call("GlobalSearch"));list.Add(()=>{Root.Q<TextField>("directory-search").value="ber";});
                list.Add(()=>{Capture(format.tag+"-recherche");if(Root.Query(className:"search-result").ToList().Count==0)throw new Exception("Recherche globale sans résultat");Call("CloseModal");Call("KitGallery");});
                list.Add(()=>{Capture(format.tag+"-composants");var bar=Root.Q("kit-gallery-actions");if(bar==null||bar.worldBound.yMax>Root.worldBound.yMax+1)throw new Exception(format.tag+" : barre d'actions coupée");Call("Navigate","Club");});
            }
            list.AddRange(BuildScrollKeeperSteps());
            // Jour de match : l'action principale mène au match au lieu de refuser d'avancer.
            list.Add(()=>{var c=App.Career;c.life.day=c.life.nextFixture;Call("Navigate","Club");});
            list.Add(()=>{Capture("jour-de-match");Click("manager-continue");});
            list.Add(()=>{if(Root.Q<Label>("page-title")?.text!="Match")throw new Exception("L'action du jour de match n'ouvre pas le match");});
            return list;
        }
        static void CheckShell(string where)
        {
            var screen=Root.worldBound;var content=Root.Q(className:"content");float share=content.worldBound.height/screen.height;var problems=new List<string>();
            if(share<MinContentShare)problems.Add("contenu "+(share*100).ToString("0")+" % de la hauteur");
            foreach(var b in Root.Q(className:"kit-nav").Query<Button>().ToList().Concat(Root.Q(className:"kit-header").Query<Button>().ToList())){var r=b.worldBound;if(r.width<44||r.height<44||r.xMin<-1||r.yMin<-1||r.xMax>screen.xMax+1||r.yMax>screen.yMax+1)problems.Add("bouton "+b.name+" "+r);}
            string title=Root.Q<Label>("page-title").text;if(content.Query<Label>(className:"heading").ToList().Any(h=>Visible(h)&&PageTitles.Repeats(title,h.text)))problems.Add("titre en double");
            // Une carte écrasée superpose ses lignes : chaque tâche et chaque ligne doit tenir dans sa carte.
            if(content.Q(className:"kit-home-top")!=null)foreach(var card in content.Query<VisualElement>(className:"tl-card").ToList().Where(Visible))foreach(var child in card.Children().Where(Visible))if(child.worldBound.yMax>card.worldBound.yMax+2||child.worldBound.height<8){problems.Add("carte écrasée "+card.name);break;}
            if(content.Q(className:"kit-home-top")!=null){var task=content.Query(className:"kit-task").ToList().FirstOrDefault();if(task!=null&&(task.worldBound.height<44||task.worldBound.yMax>content.worldBound.yMax+1))problems.Add("première tâche non visible");}
            var offer=content.Q("recruit-detail-offer");if(offer!=null){var card=content.Q("recruit-detail");var top=card.Q(className:"tl-section-head").worldBound;var who=card.Q(className:"tl-detail-head").worldBound;
                if(offer.worldBound.yMax>content.worldBound.yMax+1)problems.Add("offre coupée en bas de la fiche du marché");if(who.yMin<top.yMax-1)problems.Add("nom et identité superposés dans la fiche du marché");}
            audit.AppendLine(where+" : contenu "+(share*100).ToString("0")+" %"+(problems.Count==0?"":" · "+string.Join(" ; ",problems)));
            if(problems.Count>0)throw new Exception(where+" : "+string.Join(" ; ",problems));
        }
    }
}
