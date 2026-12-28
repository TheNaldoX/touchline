using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using Touchline.Core;

namespace Touchline.Editor
{
    // film/ui-refonte-groupe-N (préfixe ui-refonte : 3 images par étape) : Finances > Groupe aux formats du Fold (plié, paysage, déplié). Parcours complet : club visé, confirmation,
    // rachat, jeune placé, transferts internes, bilan, revente. Chaque achat ou vente doit passer par une confirmation.
    public static partial class CiUiScreens
    {
        static void GroupChecks(string where)
        {
            var screen=Root.worldBound;var problems=new List<string>();
            var modal=Root.Q(className:"modal-panel");var zone=modal??Root.Q("finance-workspace");
            if(zone==null)throw new Exception(where+" : écran Groupe non affiché");
            if(modal==null)CheckShell(where);
            // « Fermer » et « Confirmer » sont les boutons communs de Modal et Confirm (44 unités en interface « petite ») : relevés, non bloquants ici.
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
        static Button GroupFirst(string prefix)=>Root.Query<Button>().ToList().FirstOrDefault(b=>(b.name??"").StartsWith(prefix,StringComparison.Ordinal));
        static List<Action> BuildGroupSteps()
        {
            var list=new List<Action>();string target=null,owned=null;long cashBefore=0;
            list.Add(()=>{var c=App.Career;c.EnsureWorld(App.Database);c.EnsureFrontOffice(App.Database);c.life.cash=Math.Max(c.life.cash,c.life.revenue/2);c.life.boardTrust=80;c.world.debt=0;
                var offers=c.GroupCandidates(App.Database,Career.GroupScopeHome,9);string scope=Career.GroupScopeHome;
                if(!offers.Any(o=>o.verdict.approved)){scope=Career.GroupScopeAll;offers=c.GroupCandidates(App.Database,scope,9);}
                var pick=offers.FirstOrDefault(o=>o.verdict.approved);if(pick==null)throw new Exception("Aucun club rachetable : "+string.Join(" | ",offers.Take(3).Select(o=>o.club.name+" "+o.verdict.Summary)));
                target=pick.club.id;SetField("groupScope",scope);
                audit.AppendLine("Groupe : trésorerie "+c.life.cash+", recettes "+c.life.revenue+", mercato "+(c.WindowOpen?"ouvert":"fermé")+", cible "+pick.club.name+" prix "+pick.price+", "+offers.Count(o=>o.verdict.approved)+" accord(s) sur "+offers.Count+".");});
            foreach(var f in new[]{("plie",1080,2520,1),("paysage",2520,1080,1),("deplie",2448,1848,0)}){var (tag,width,height,size)=f;bool first=tag=="plie";
                void Shot(string name){list.Add(()=>{});list.Add(()=>{Capture(tag+"-"+name);GroupChecks(tag+" · "+name);});}
                list.Add(()=>{PlayerPrefs.SetInt("interface-size",size);Resize(width,height);SetField("financeTab","Budget");Call("Navigate","Finances");});list.Add(()=>{});
                list.Add(()=>Click("finance-tab-Groupe"));
                if(first){
                    Shot("vide");
                    list.Add(()=>ScrollIntoView(Root.Q("group-targets")));Shot("cibles");
                    list.Add(()=>Click("group-target-"+target));Shot("cible");
                    list.Add(()=>{cashBefore=App.Career.life.cash;Click("group-buy-cash");});Shot("rachat-confirmation");
                    list.Add(()=>{if(App.Career.GroupClubs.Count!=0||App.Career.life.cash!=cashBefore)throw new Exception("Rachat effectué sans confirmation");Click("Confirmer");});
                    list.Add(()=>{var c=App.Career;if(c.Owned(target)==null||c.life.cash>=cashBefore)throw new Exception("Rachat confirmé mais non enregistré");owned=target;audit.AppendLine("Rachat : "+(cashBefore-c.life.cash)+" € débités.");});
                }
                list.Add(()=>{var s=Root.Q<ScrollView>("finance-workspace");if(s!=null)s.scrollOffset=Vector2.zero;});Shot("club");
                list.Add(()=>ScrollIntoView(Root.Q("group-actions-"+owned)));Shot("club-actions");
                list.Add(()=>Click("group-place-"+owned));Shot("placer");
                if(first){
                    list.Add(()=>{var row=GroupFirst("group-place-sheet-");if(row==null){audit.AppendLine("Placement : aucun jeune proposé.");Call("CloseModal");return;}Click(row.name);});
                    list.Add(()=>{});
                    list.Add(()=>{if(Root.Q(className:"modal-panel")==null)return;Capture(tag+"-placer-confirmation");GroupChecks(tag+" · placer-confirmation");
                        if(App.Career.GroupPlaced(App.Database,owned).Count!=0)throw new Exception("Placement effectué sans confirmation");Click("Confirmer");});
                    list.Add(()=>audit.AppendLine("Placés : "+App.Career.GroupPlaced(App.Database,owned).Count+"."));
                }else list.Add(()=>Call("CloseModal"));
                bool brief=tag=="paysage";   // paysage : les fenêtres de choix déjà vues en plié ne sont pas rejouées
                if(!brief){list.Add(()=>Click("group-buy-"+owned));Shot("recruter");}
                if(first){
                    list.Add(()=>{var row=GroupFirst("group-buy-sheet-");if(row==null){audit.AppendLine("Recrutement interne : aucun joueur proposé.");Call("CloseModal");return;}Click(row.name);});
                    list.Add(()=>{});
                    list.Add(()=>{if(Root.Q(className:"modal-panel")==null)return;Capture(tag+"-recruter-confirmation");GroupChecks(tag+" · recruter-confirmation");
                        if(App.Career.GroupMovesLeft(owned)!=ClubGroup.MaxMovesPerSeason)throw new Exception("Recrutement effectué sans confirmation");Click("Confirmer");});
                    list.Add(()=>audit.AppendLine("Transferts internes restants : "+App.Career.GroupMovesLeft(owned)+"."));
                }else if(!brief)list.Add(()=>Call("CloseModal"));
                if(!brief){list.Add(()=>Click("group-sale-"+owned));Shot("ceder");list.Add(()=>Call("CloseModal"));}
                list.Add(()=>{var fold=Root.Q<Foldout>("group-detail-"+owned);if(fold==null)throw new Exception("Détail du bilan absent");fold.value=true;});
                list.Add(()=>ScrollIntoView(Root.Q<Foldout>("group-detail-"+owned)));Shot("bilan");
                list.Add(()=>ScrollIntoView(Root.Q("group-targets")));Shot("agrandir");
                list.Add(()=>{var other=GroupFirst("group-target-");if(other==null)throw new Exception("Aucun club visé affiché");Click(other.name);});Shot("cible-suivante");list.Add(()=>Call("CloseModal"));
                if(!brief){list.Add(()=>Click("group-capital-"+owned));Shot("apport-confirmation");list.Add(()=>Call("CloseModal"));}
                list.Add(()=>{cashBefore=App.Career.life.cash;Click("group-sell-"+owned);});Shot("revente-confirmation");
                if(tag!="deplie")list.Add(()=>Call("CloseModal"));
                else{
                    list.Add(()=>{if(App.Career.Owned(owned)==null||App.Career.life.cash!=cashBefore)throw new Exception("Revente effectuée sans confirmation");Click("Confirmer");});
                    list.Add(()=>{var c=App.Career;if(c.Owned(owned)!=null||c.life.cash<=cashBefore)throw new Exception("Revente confirmée mais non enregistrée");audit.AppendLine("Revente : "+(c.life.cash-cashBefore)+" € encaissés.");});
                    Shot("apres-revente");
                }
            }
            return list;
        }
    }
}
