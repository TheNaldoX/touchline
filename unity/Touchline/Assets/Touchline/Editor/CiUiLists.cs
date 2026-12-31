using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using Touchline.Core;

namespace Touchline.Editor
{
    // film/ui-refonte-listes-N (préfixe ui-refonte : 3 images par étape) : Recrutement > Listes aux formats du Fold (plié, paysage, déplié).
    // Parcours : joueurs à vendre, filtres, fiche d'un dossier, joueurs en prêt, demande de prêt (avec confirmation), mouvements, prêts et listes du club.
    public static partial class CiUiScreens
    {
        static void ListsChecks(string where)
        {
            var screen=Root.worldBound;var problems=new List<string>();
            var modal=Root.Q(className:"modal-panel");var zone=modal??Root.Q("recruit-zone");
            if(zone==null)throw new Exception(where+" : écran Listes non affiché");
            if(modal==null)CheckShell(where);
            int shared=0;
            foreach(var b in zone.Query<Button>().ToList().Where(Visible)){var r=b.worldBound;if(r.height<=0)continue;
                if(modal!=null&&string.IsNullOrEmpty(b.name)&&(b.text=="Fermer"||b.text=="Confirmer")){if(r.height<47.5f)shared++;continue;}
                if(r.height<47.5f||r.width<47.5f)problems.Add("cible "+(string.IsNullOrEmpty(b.name)?b.text:b.name)+" "+r.width.ToString("0")+"x"+r.height.ToString("0"));
                if(r.xMin<screen.xMin-1||r.xMax>screen.xMax+1)problems.Add("bouton coupé "+(string.IsNullOrEmpty(b.name)?b.text:b.name));}
            foreach(var l in zone.Query<Label>().ToList().Where(l=>Visible(l)&&!string.IsNullOrEmpty(l.text))){
                if(l.resolvedStyle.fontSize<11.9f)problems.Add("texte sous 12 : "+Short(l.text));
                if(l.worldBound.width>0&&(l.worldBound.xMin<screen.xMin-1||l.worldBound.xMax>screen.xMax+1))problems.Add("texte coupé : "+Short(l.text));
                if(System.Text.RegularExpressions.Regex.IsMatch(l.text,@"\d{7,}"))problems.Add("montant brut : "+Short(l.text));}
            if(modal!=null&&(modal.worldBound.yMax>screen.yMax+1||modal.worldBound.yMin<screen.yMin-1))problems.Add("fenêtre coupée "+modal.worldBound);
            audit.AppendLine(where+" · "+zone.Query<Button>().ToList().Count(Visible)+" boutons"+(shared>0?" · "+shared+" bouton(s) commun(s) de fenêtre sous 48":"")+(problems.Count==0?"":" · "+string.Join(" ; ",problems.Distinct().Take(8))));
            if(problems.Count>0)throw new Exception(where+" : "+string.Join(" ; ",problems.Distinct().Take(8)));
        }
        static Button ListsFirst(string prefix)=>Root.Query<Button>().ToList().FirstOrDefault(b=>(b.name??"").StartsWith(prefix,StringComparison.Ordinal));
        static List<Action> BuildListsSteps()
        {
            var list=new List<Action>();int offersBefore=0;
            list.Add(()=>{var c=App.Career;c.EnsureWorld(App.Database);
                // Listes de l'ouverture du mercato (les mêmes règles que le jeu, sans attendre cinq jours), un joueur du club listé.
                c.ListingStageForTests(App.Database,c.Date.Year+(c.Date.Month==1?"-J":"-E")+"/open");
                var mine=App.Database.Squad(c.club).OrderBy(p=>p.rating).Skip(4).FirstOrDefault(p=>p.age>=19);
                if(mine!=null)try{c.ListMyPlayer(App.Database,mine.id,false);}catch(InvalidOperationException e){audit.AppendLine("Mise en liste du club : "+e.Message);}
                var counts=c.MarketBoardCounts();audit.AppendLine("Listes : "+counts.sales+" à vendre, "+counts.loans+" en prêt, "+counts.mine+" du club ; mercato "+(c.WindowOpen?"ouvert":"fermé")+".");
                if(counts.sales==0||counts.loans==0)throw new Exception("Listes vides après l'ouverture du mercato");});
            foreach(var f in new[]{("plie",1080,2520,1),("paysage",2520,1080,1),("deplie",2448,1848,0)}){var (tag,width,height,size)=f;bool first=tag=="plie";
                void Shot(string name){list.Add(()=>{});list.Add(()=>{Capture(tag+"-"+name);ListsChecks(tag+" · "+name);});}
                list.Add(()=>{PlayerPrefs.SetInt("interface-size",size);Resize(width,height);SetField("marketListView",MarketBoardFilter.Sales);SetField("recruitmentTab",RecruitmentViews.Lists);Call("Navigate","Recrutement");});list.Add(()=>{});
                Shot("vente");
                list.Add(()=>Click("market-lists-filters"));Shot("filtres");list.Add(()=>Click("market-lists-filter-done"));
                list.Add(()=>{var row=ListsFirst("market-list-row-");if(row==null)throw new Exception("Aucune ligne à vendre");Click(row.name);});Shot("fiche-vente");list.Add(()=>Call("CloseModal"));
                list.Add(()=>Click("market-lists-tab-loans"));Shot("pret");
                list.Add(()=>{var row=ListsFirst("market-list-row-");if(row==null)throw new Exception("Aucune ligne en prêt");Click(row.name);});Shot("fiche-pret");
                if(first){
                    list.Add(()=>{offersBefore=App.Career.world.offers.Count;Click("market-listing-loan");});Shot("pret-confirmation");
                    list.Add(()=>{if(App.Career.world.offers.Count!=offersBefore)throw new Exception("Demande de prêt envoyée sans confirmation");Click("Confirmer");});
                    list.Add(()=>{});
                    list.Add(()=>{bool sent=App.Career.world.offers.Count>offersBefore;audit.AppendLine("Demande de prêt : "+(sent?"envoyée":"refusée par les règles (budget ou masse salariale)")+".");if(Root.Q(className:"modal-panel")!=null){Capture(tag+"-pret-reponse");Call("CloseModal");}});
                }else list.Add(()=>Call("CloseModal"));
                list.Add(()=>Click("market-lists-tab-moves"));Shot("mouvements");
                list.Add(()=>Click("market-lists-tab-mine"));Shot("mes-prets");
                list.Add(()=>ScrollIntoView(Root.Q("market-mine-listed")));Shot("mes-listes");
            }
            return list;
        }
    }
}
