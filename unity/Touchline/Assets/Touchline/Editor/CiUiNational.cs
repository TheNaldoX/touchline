using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using Touchline.Core;

namespace Touchline.Editor
{
    // film/ui-refonte-lotI-* : sélection nationale (plié, déplié normal et petit, paysage).
    // Un nom contenant « avant » ne fait que capturer l'ancien écran, sans les contrôles.
    public static partial class CiUiScreens
    {
        static List<Action> BuildNationalLotSteps()
        {
            var list=new List<Action>();bool check=!Path.GetFileName(Output).Contains("avant");
            var formats=UxFormats.Where(x=>x.tag=="plie"||x.tag=="deplie"||x.tag=="deplie-petite"||x.tag=="paysage").ToArray();
            string[] tabs={"Poste","Liste","Calendrier","Classements","Tournoi","Actualités"};
            void Size((string tag,int width,int height,int size) f){PlayerPrefs.SetInt("interface-size",f.size);ResizeHalf(f.width,f.height);}
            // 47,2 : à demi-résolution, 48 unités s'arrondissent au pixel (47,3).
            // Rien de coupé, cibles de 48, texte entier : contrôles bloquants propres à l'écran.
            void Checks(string where)
            {
                if(!check)return;CheckShell(where);var content=Root.Q(className:"content");var screen=Root.worldBound;
                var buttons=content.Query<Button>().ToList().Where(b=>Visible(b)&&b.worldBound.width>1&&b.GetFirstAncestorOfType<Scroller>()==null).ToList();
                var small=buttons.FirstOrDefault(b=>b.worldBound.width<47.2f||b.worldBound.height<47.2f);
                if(small!=null)throw new Exception(where+" : cible trop petite "+(small.name??small.text)+" "+small.worldBound);
                var outside=buttons.FirstOrDefault(b=>b.worldBound.xMin<screen.xMin-1||b.worldBound.xMax>screen.xMax+1);
                if(outside!=null)throw new Exception(where+" : bouton coupé "+(outside.name??outside.text));
                var bar=content.Q(className:"kit-action-bar");if(bar!=null&&bar.Query<Button>().ToList().Any(b=>b.worldBound.yMax>content.worldBound.yMax+1))throw new Exception(where+" : barre d'actions coupée");
                var cut=content.Query<TextElement>().ToList().FirstOrDefault(l=>Visible(l)&&l.resolvedStyle.whiteSpace==WhiteSpace.NoWrap&&l.contentRect.width>1&&l.MeasureTextSize(l.text,0,VisualElement.MeasureMode.Undefined,0,VisualElement.MeasureMode.Undefined).x>l.contentRect.width+1);
                if(cut!=null)throw new Exception(where+" : texte tronqué « "+cut.text+" »");
            }
            void Open(string tab){SetField("nationalTab",tab);Call("Navigate","Club");Call("Navigate","Sélection");}
            void Shot(string tag,string name){list.Add(()=>{});list.Add(()=>{Capture(tag+"-"+name);Checks(tag+" · "+name);});}

            list.Add(()=>{var c=App.Career;c.EnsureWorld(App.Database);c.NationalDayForTests(App.Database);c.life.reputation=70;});
            foreach(var f in formats){var format=f;
                list.Add(()=>{Size(format);Open("Poste");});Shot(format.tag,"postes");
            }
            list.Add(()=>{var c=App.Career;c.AppointNationalManager(App.Database,"France");var next=c.NextNationalFixture();c.life.day=next.day;c.life.nextFixture=int.MaxValue;c.NationalDayForTests(App.Database);});
            foreach(var f in formats){var format=f;string tag=format.tag;
                list.Add(()=>Size(format));
                foreach(var t in tabs){var tab=t;list.Add(()=>Open(tab));Shot(tag,"selection-"+Array.IndexOf(tabs,tab)+"-"+tab.Replace("é","e"));}
                if(!check)continue;
                float at=0;string removed=null;
                ScrollView Players()=>Root.Q<ListView>("national-squad").Q<ScrollView>();
                List<VisualElement> Rows(){var view=Root.Q<ListView>("national-squad");return view.Query(className:"nat-row").ToList().Where(r=>r.worldBound.yMin>=view.worldBound.yMin-1&&r.worldBound.yMax<=view.worldBound.yMax+1).OrderBy(r=>r.worldBound.yMin).ToList();}
                string Count()=>Root.Q<Label>("national-squad-count").text;
                void Still(string moment){if(Mathf.Abs(Players().scrollOffset.y-at)>ScrollTolerance)throw new Exception(tag+" : liste déplacée "+moment+" "+Players().scrollOffset.y+" / "+at);}
                list.Add(()=>Open("Liste"));list.Add(()=>{});
                list.Add(()=>{var share=Root.Q<ListView>("national-squad").worldBound.height/Root.worldBound.height;audit.AppendLine(tag+" : liste "+(share*100).ToString("0")+" % de la hauteur");
                    if(share<(tag=="paysage"?.35f:.45f))throw new Exception(tag+" : liste trop basse");
                    var s=Players();s.scrollOffset=new Vector2(0,Mathf.Min(300,MaxOffset(s)*.6f));at=s.scrollOffset.y;});
                list.Add(()=>{});
                list.Add(()=>{var row=Rows().First(r=>r.ClassListContains("nat-picked"));removed=row.name.Substring("national-row-".Length);var before=Count();Submit(row.Q<Button>("national-pick-"+removed));
                    if(Count()==before)throw new Exception(tag+" : compteur inchangé");});
                list.Add(()=>{Still("en retirant un joueur");Capture(tag+"-selection-liste-retrait");Submit(Root.Q<Button>("national-pick-"+removed));});
                // Plié et paysage bas : la fiche s'ouvre en fenêtre ; en deux volets elle est à droite.
                list.Add(()=>{Still("en retenant un joueur");var row=Rows()[0];Submit(row.Q<Button>(className:"nat-open"));});
                list.Add(()=>{});
                list.Add(()=>{Capture(tag+"-selection-liste-fiche");var pick=Root.Q<Button>("national-detail-pick");if(pick==null||pick.worldBound.height<47.2f||pick.worldBound.yMax>Root.worldBound.yMax+1)throw new Exception(tag+" : « Retenir » de la fiche absent ou coupé");
                    Submit(pick);Submit(Root.Q<Button>("national-detail-pick"));Call("CloseModal");});
                list.Add(()=>{Still("après la fiche");Submit(Root.Q<Button>("national-squad-save"));});list.Add(()=>{});
                list.Add(()=>{Still("après validation");Click("national-tab-Classements");});list.Add(()=>{});
                list.Add(()=>Click("national-tab-Liste"));list.Add(()=>{});
                // Liste automatique : annulable, dans la même étape car le bandeau ne dure que six secondes.
                list.Add(()=>{Still("en changeant d'onglet");var before=Count();Click("national-squad-auto");Click("kit-undo-action");if(Count()!=before)throw new Exception(tag+" : annulation sans effet");
                    Click("national-group-Gardiens");});
                list.Add(()=>{});
                list.Add(()=>{if(Players().scrollOffset.y>ScrollTolerance)throw new Exception(tag+" : filtre lu au milieu de la liste");Capture(tag+"-selection-liste-gardiens");Click("national-group-Tous");});
                // Onze : deux touches (titulaire puis remplaçant).
                list.Add(()=>Open("Calendrier"));list.Add(()=>{});
                string starter=null,sub=null;
                list.Add(()=>{var c=App.Career;starter=c.NationalLineup(App.Database)[1];sub=c.NationalSquadIds(App.Database).First(id=>!c.NationalLineup(App.Database).Contains(id));Click("national-xi-"+starter);});
                list.Add(()=>{Capture(tag+"-selection-onze-choisi");Click("national-bench-"+sub);if(!App.Career.NationalLineup(App.Database).Contains(sub))throw new Exception(tag+" : remplacement non fait");});
            }
            // Tableau d'un tournoi tiré (CAN 2027).
            list.Add(()=>{var c=App.Career;c.life.nextFixture=int.MaxValue;
                foreach(var day in new[]{new DateTime(2027,5,28),new DateTime(2027,6,20)}){c.life.day=(day-Career.Epoch).Days;c.NationalDayForTests(App.Database);}
                if(check&&!c.NationalStateView.comps.Any(x=>!x.qualifying))throw new Exception("Aucun tableau de tournoi tiré");});
            foreach(var f in formats){var format=f;
                list.Add(()=>{Size(format);Open("Tournoi");});Shot(format.tag,"tournoi-tire");
                list.Add(()=>Open("Classements"));Shot(format.tag,"classements-ete");
            }
            list.Add(()=>audit.AppendLine("Lot I : contrôles terminés."));
            return list;
        }
    }
}
