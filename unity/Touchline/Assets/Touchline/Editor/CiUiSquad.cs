using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Touchline.Editor
{
    // film/ui-refonte-effectif-N : Effectif, fiche joueur et fins de contrat (plié, déplié « petite », paysage).
    // Un nom contenant « avant » ne fait que capturer (comparaison avec l'ancien écran, sans les contrôles).
    public static partial class CiUiScreens
    {
        static List<Action> BuildEffectifSteps()
        {
            var list=new List<Action>();bool check=!Path.GetFileName(Output).Contains("avant");
            list.Add(()=>{var c=App.Career;c.EnsureWorld(App.Database);
                foreach(var p in App.Database.Squad(c.club).Take(5)){var contract=c.Contract(App.Database,p.id);if(contract!=null)contract.until=c.life.day+40+p.number;}});
            foreach(var f in UxFormats.Where(x=>x.tag=="plie"||x.tag=="deplie-petite"||x.tag=="paysage")){var format=f;float at=0;
                list.Add(()=>{PlayerPrefs.SetInt("interface-size",format.size);ResizeHalf(format.width,format.height);Call("Navigate","Club");});list.Add(()=>{});
                list.Add(()=>Call("Navigate","Effectif"));
                list.Add(()=>{Capture(format.tag+"-effectif");if(!check)return;
                    Inside(format.tag+" · Effectif",Root.Q(className:"content"));
                    var share=Root.Q("squad-list").worldBound.height/Root.worldBound.height;audit.AppendLine(format.tag+" : liste "+(share*100).ToString("0")+" % de la hauteur");
                    if(share<(format.tag=="paysage"?.4f:.55f))throw new Exception(format.tag+" : liste de l'effectif trop basse");
                    if(Root.Q("squad-detail")!=null)Inside(format.tag+" · volet détail",Root.Q("squad-detail-screen-actions"));
                    ReportCut(format.tag+" · Effectif",Root.Q(className:"content"));FiltersReadable(format.tag);});
                list.Add(()=>{Root.Q<DropdownField>("squad-group").value="Indisponibles";});
                list.Add(()=>{Capture(format.tag+"-effectif-filtre");if(check)Inside(format.tag+" · Effectif filtré",Root.Q(className:"content"));Root.Q<DropdownField>("squad-group").value="Tous";});
                list.Add(()=>{var s=MainScroll();s.scrollOffset=new Vector2(0,Mathf.Min(300,MaxOffset(s)));at=s.scrollOffset.y;});
                list.Add(()=>{var view=MainScroll().contentViewport.worldBound;var open=Root.Q<ListView>("squad-list").Query<Button>(className:"squad-open").ToList()
                    .First(b=>b.parent.worldBound.yMin>=view.yMin-1&&b.parent.worldBound.yMax<=view.yMax+1);Submit(open);});
                list.Add(()=>{Capture(format.tag+"-fiche-apercu");if(!check)return;CheckFiche(format.tag+" · Aperçu");});
                if(check){
                    foreach(var tab in new[]{"attributes","season","career","contract"}){var t=tab;
                        list.Add(()=>Click("profile-tab-"+t));list.Add(()=>{Capture(format.tag+"-fiche-"+t);CheckFiche(format.tag+" · "+t);TablesReadable(format.tag+" · "+t);});}
                    string before=null;
                    list.Add(()=>{before=Root.Q("player-profile").Q<Label>(className:"heading").text;var next=Root.Q<Button>("profile-next");if(!next.enabledSelf)next=Root.Q<Button>("profile-previous");Submit(next);});
                    list.Add(()=>{Capture(format.tag+"-fiche-suivant");if(Root.Q("player-profile").Q<Label>(className:"heading").text==before)throw new Exception("Précédent / Suivant ne change pas de joueur");
                        if(!Root.Q<Button>("profile-tab-contract").ClassListContains("active"))throw new Exception("Onglet perdu en passant au joueur suivant");});
                }
                list.Add(()=>Call("CloseModal"));
                list.Add(()=>{if(check&&Mathf.Abs(MainScroll().scrollOffset.y-at)>ScrollTolerance)throw new Exception(format.tag+" : effectif déplacé après la fiche");});
                list.Add(()=>Call("Navigate","Fins de contrat"));
                list.Add(()=>{Capture(format.tag+"-contrats");if(!check)return;Inside(format.tag+" · Fins de contrat",Root.Q(className:"content"));
                    if(Root.Query<Button>().ToList().All(b=>b.name==null||!b.name.StartsWith("contracts-renew-")))throw new Exception("Aucun bouton Prolonger");});
                if(check){list.Add(()=>Click("contracts-tab-Libres"));list.Add(()=>{Capture(format.tag+"-contrats-libres");Inside(format.tag+" · Joueurs libres",Root.Q(className:"content"));});
                    list.Add(()=>Click("contracts-tab-Mes joueurs"));}
            }
            return list;
        }
        // Le libellé choisi de chaque filtre tient dans son bouton.
        static void FiltersReadable(string where)
        {
            foreach(var field in Root.Q(className:"sq-filters").Query<DropdownField>().ToList()){var text=field.Q<TextElement>(className:"unity-base-popup-field__text");
                var needed=text.MeasureTextSize(text.text,0,VisualElement.MeasureMode.Undefined,0,VisualElement.MeasureMode.Undefined).x;
                if(needed>text.contentRect.width+1)throw new Exception(where+" : filtre coupé « "+text.text+" » "+needed.ToString("0")+" > "+text.contentRect.width.ToString("0"));}
        }
        // Une colonne de libellé écrasée écrit le texte à la verticale.
        static void TablesReadable(string where)
        {
            var thin=Root.Q("player-profile").Query<Label>(className:"stat-name").ToList().Where(l=>Visible(l)&&l.worldBound.height>0&&l.worldBound.width<60).Select(l=>l.text).ToList();
            if(thin.Count>0)throw new Exception(where+" : colonne écrasée "+string.Join(" | ",thin.Take(4)));
            // En-têtes et chiffres tiennent sur une ligne.
            var cut=Root.Q("player-profile").Query<Label>(className:"stat-cell").ToList().Where(l=>Visible(l)&&l.contentRect.width>1&&l.MeasureTextSize(l.text,0,VisualElement.MeasureMode.Undefined,0,VisualElement.MeasureMode.Undefined).x>l.contentRect.width+1).Select(l=>l.text).Distinct().ToList();
            if(cut.Count>0)throw new Exception(where+" : cellule trop étroite "+string.Join(" | ",cut.Take(6)));
        }
        static void CheckFiche(string where)
        {
            var panel=Root.Q("player-profile");Inside(where,panel);
            var share=Root.Q("profile-body")??Root.Q("profile-provenance");var part=share.worldBound.height/Root.worldBound.height;audit.AppendLine(where+" : contenu de la fiche "+(part*100).ToString("0")+" %");
            if(part<(where.StartsWith("paysage")?.35f:.45f))throw new Exception(where+" : contenu de la fiche trop bas");
            ReportCut(where,panel);
        }
        // Aucun bouton visible ne dépasse de l'écran à gauche ou à droite, ni des barres fixes en bas.
        static void Inside(string where,VisualElement zone)
        {
            var screen=Root.worldBound;
            var bad=zone.Query<Button>().ToList().Where(b=>Visible(b)&&b.worldBound.width>0&&(b.worldBound.xMin<screen.xMin-1||b.worldBound.xMax>screen.xMax+1)).Select(b=>b.name??b.text).ToList();
            bad.AddRange(zone.Query<DropdownField>().ToList().Where(d=>Visible(d)&&(d.worldBound.xMin<screen.xMin-1||d.worldBound.xMax>screen.xMax+1)).Select(d=>d.name));
            foreach(var bar in new[]{"sq-actions","sq-detail-actions","sq-tabs","sq-filters","sq-tools"})foreach(var row in zone.Query<VisualElement>(className:bar).ToList().Concat(zone.ClassListContains(bar)?new[]{zone}:new VisualElement[0]).Where(Visible))
                bad.AddRange(row.Children().Where(c=>Visible(c)&&(c.worldBound.xMax>row.worldBound.xMax+2||c.worldBound.yMax>screen.yMax+1||c.worldBound.height<40)).Select(c=>bar+" "+(c.name??(c as Button)?.text)));
            if(bad.Count>0)throw new Exception(where+" : coupé "+string.Join(", ",bad.Take(8)));
        }
        // Textes d'une seule ligne plus larges que leur place (signalés, pas bloquants).
        static void ReportCut(string where,VisualElement zone)
        {
            var cut=zone.Query<Label>().ToList().Where(l=>Visible(l)&&l.resolvedStyle.whiteSpace==WhiteSpace.NoWrap&&l.contentRect.width>1&&l.MeasureTextSize(l.text,0,VisualElement.MeasureMode.Undefined,0,VisualElement.MeasureMode.Undefined).x>l.contentRect.width+1).Select(l=>l.text).Distinct().ToList();
            audit.AppendLine(where+" : textes tronqués "+cut.Count+(cut.Count>0?" ("+string.Join(" | ",cut.Take(6))+")":""));
        }
    }
}
