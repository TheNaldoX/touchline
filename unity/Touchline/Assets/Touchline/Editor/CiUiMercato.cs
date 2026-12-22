using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.UIElements;
using Touchline.Core;

namespace Touchline.Editor
{
    // film/ui-mercato-N : parcours du lot A (marché, filtres, fiche, négociation, suivis, observation, dossiers, vente)
    // aux formats du Fold. Contrôles : lignes visibles, liste >= 55 %, actions dans l'écran, brouillon repris.
    public static partial class CiUiScreens
    {
        const float MinMarketListShare=.55f;const int MinMarketRows=5;
        static object Field(string name)=>typeof(TouchlineApp).GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(App);
        static List<Action> BuildMercatoSteps()
        {
            var list=new List<Action>();string target=null,club=null;TransferOffer sale=null;
            list.Add(()=>{var c=App.Career;c.EnsureWorld(App.Database);club=c.club;
                if(c.shortlist.Count==0)c.ToggleShortlist(App.Database.players.Where(p=>p.team!=club&&p.team!="free"&&p.team!="retired").OrderByDescending(p=>p.value).Skip(3).First().id);
                foreach(var candidate in App.Database.Squad(club).OrderBy(p=>p.value)){try{c.ListForSale(App.Database,candidate.id);sale=c.world.offers.Last();break;}catch(InvalidOperationException){}}});
            void Inside(string name,string where){var e=Root.Q(name);var screen=Root.worldBound;if(e==null)throw new Exception(where+" : "+name+" absent");var r=e.worldBound;
                if(r.width<44||r.height<44||r.xMin<screen.xMin-1||r.xMax>screen.xMax+1||r.yMin<screen.yMin-1||r.yMax>screen.yMax+1)throw new Exception(where+" : "+name+" hors écran ou trop petit "+r);}
            void OrderReadable(string tag){var text=Root.Q("recruit-order").Q<TextElement>(className:"unity-base-popup-field__text");
                var needed=text.MeasureTextSize(text.text,0,VisualElement.MeasureMode.Undefined,0,VisualElement.MeasureMode.Undefined).x;
                if(needed>text.contentRect.width+1)throw new Exception(tag+" : ordre « "+text.text+" » coupé ("+needed+" > "+text.contentRect.width+")");}
            void CheckMarket(string tag){
                var view=Root.Q<ListView>("recruit-list");var port=view.Q<ScrollView>().contentViewport.worldBound;var screen=Root.worldBound;
                var rows=view.Query<VisualElement>(className:"mk-row").ToList().Where(Visible).ToList();
                int full=rows.Count(r=>r.worldBound.yMin>=port.yMin-1&&r.worldBound.yMax<=port.yMax+1);float share=port.height/screen.height;
                audit.AppendLine(tag+" · marché : liste "+(share*100).ToString("0")+" %, "+full+" lignes entières");
                foreach(var row in rows){var copy=row.Q(className:"mk-copy");if(copy.worldBound.yMin<row.worldBound.yMin-1||copy.worldBound.yMax>row.worldBound.yMax+1)throw new Exception(tag+" : texte hors de sa ligne "+row.name+" "+copy.worldBound+" / "+row.worldBound);
                    foreach(var b in row.Query<Button>().ToList())if(b.worldBound.height<44||b.worldBound.width<44||b.worldBound.xMax>port.xMax+1)throw new Exception(tag+" : bouton de ligne "+b.name+" "+b.worldBound);}
                if(!tag.StartsWith("paysage")&&share<MinMarketListShare)throw new Exception(tag+" : liste du marché à "+(share*100).ToString("0")+" %");
                if(tag.StartsWith("deplie")&&full<MinMarketRows)throw new Exception(tag+" : "+full+" lignes visibles au lieu de "+MinMarketRows);
                Inside("recruit-advanced-button",tag);Inside("recruit-order",tag);OrderReadable(tag);
                if(Root.Q("recruit-detail-offer")!=null){Inside("recruit-detail-offer",tag);Inside("recruit-detail-observe",tag);Inside("recruit-detail-shortlist",tag);Inside("recruit-detail-open",tag);}
            }
            foreach(var f in UxFormats.Where(x=>!x.tag.StartsWith("deplie-2212"))){var format=f;string tag=format.tag;
                list.Add(()=>{PlayerPrefs.SetInt("interface-size",format.size);Resize(format.width,format.height);Call("ClearTransferDrafts");SetField("recruitmentTab","Marché");Call("Navigate","Recrutement");});
                list.Add(()=>{});
                list.Add(()=>{Capture(tag+"-marche");CheckMarket(tag);Call("RecruitmentFilterSheet");});
                list.Add(()=>{Capture(tag+"-filtres");foreach(var menu in Root.Q("recruit-filter-sheet").Query<DropdownField>().ToList()){var input=menu.Q(className:"unity-base-field__input");var value=menu.Q<TextElement>(className:"unity-base-popup-field__text");
                    if(input.worldBound.height<39||input.worldBound.yMax>menu.worldBound.yMax+1||value.worldBound.height<10||value.worldBound.yMax>input.worldBound.yMax+1)throw new Exception(tag+" : menu "+menu.name+" rogné, champ "+menu.worldBound+" saisie "+input.worldBound+" texte "+value.worldBound);}Inside("recruit-filters-apply",tag);Inside("recruit-reset",tag);Root.Q<DropdownField>("recruit-market").value="Liste des transferts";Root.Q<DropdownField>("recruit-order").value="Potentiel";});
                list.Add(()=>{var apply=Root.Q<Button>("recruit-filters-apply");int count=Root.Q<ListView>("recruit-list").itemsSource.Count;if(!apply.text.Contains(count.ToString()))throw new Exception(tag+" : le bouton annonce « "+apply.text+" » pour "+count);Click("recruit-filters-apply");});
                list.Add(()=>{Capture(tag+"-marche-filtre");OrderReadable(tag);if(Root.Q<Button>("recruit-advanced-button").text!="Filtres (1)")throw new Exception(tag+" : compte de filtres absent");Call("RecruitmentFilterSheet");});
                list.Add(()=>Click("recruit-reset"));
                list.Add(()=>{Call("CloseModal");var rows=Root.Q<ListView>("recruit-list").Query<VisualElement>(className:"mk-row").ToList().Where(Visible).ToList();target=rows[1].name.Substring("recruit-row-".Length);Click("recruit-open-"+target);});
                list.Add(()=>{Capture(tag+"-joueur");Inside("recruit-detail-offer",tag);Inside("recruit-detail-open",tag);Call("CloseModal");Call("TransferDialog",target);});
                list.Add(()=>{Capture(tag+"-offre-club");Inside("negotiation-send",tag);Inside("negotiation-step-recap",tag);Click("negotiation-step-joueur");});
                list.Add(()=>{Capture(tag+"-offre-joueur");Root.Q<NumberField>("negotiation-monthly-wage").value=12000;Click("negotiation-step-recap");});
                list.Add(()=>{Capture(tag+"-offre-recap");Inside("negotiation-send",tag);Call("CloseModal");Call("TransferDialog",target);});
                list.Add(()=>{if(Root.Q<NumberField>("negotiation-monthly-wage").value!=12000)throw new Exception(tag+" : brouillon de négociation perdu");Capture(tag+"-offre-brouillon");Click("negotiation-draft-reset");});
                list.Add(()=>{if(Root.Q<NumberField>("negotiation-monthly-wage").value==12000)throw new Exception(tag+" : le brouillon n'est pas effacé");Call("CloseModal");Click("recruit-tab-Suivis");});
                list.Add(()=>{Capture(tag+"-suivis");Click("recruit-tab-Observation");});
                list.Add(()=>{Capture(tag+"-observation");Click("recruit-tab-Rapports");});
                list.Add(()=>{Capture(tag+"-rapports");Root.Q<Foldout>("recruit-fold-synthese").value=true;});
                list.Add(()=>{Capture(tag+"-synthese");Root.Q<Foldout>("recruit-fold-synthese").value=false;Root.Q<Foldout>("recruit-fold-analyse").value=true;});
                list.Add(()=>{Capture(tag+"-analyse");Root.Q<Foldout>("recruit-fold-analyse").value=false;Click("recruit-tab-Négociations et prêts");});
                list.Add(()=>{Capture(tag+"-dossiers");if(sale!=null&&sale.status=="sale")Call("SaleNegotiationDialog",sale);});
                list.Add(()=>{if(Root.Q("sale-negotiation")!=null){Capture(tag+"-vente");foreach(var b in Root.Q("sale-form-actions").Query<Button>().ToList())if(b.MeasureTextSize(b.text,0,VisualElement.MeasureMode.Undefined,0,VisualElement.MeasureMode.Undefined).x>b.contentRect.width+1&&b.resolvedStyle.whiteSpace!=WhiteSpace.Normal)throw new Exception(tag+" : bouton coupé "+b.text);Inside("sale-counter",tag);Inside("sale-accept",tag);Inside("sale-reject",tag);Call("CloseModal");}});
            }
            return list;
        }
    }
}
