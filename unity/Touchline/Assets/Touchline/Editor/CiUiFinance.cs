using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using Touchline.Core;

namespace Touchline.Editor
{
    // film/ui-lotE-* : Finances, partenaires, direction et infrastructures aux formats du Fold. Ne s'appuie que sur des noms
    // d'éléments : la même suite tourne sur l'écran d'avant (captures seules) et sur celui d'après (captures et contrôles).
    public static partial class CiUiScreens
    {
        static bool NewFinance=>Root.Q("sponsor-workspace")!=null;
        static List<Button> OfferRows()=>Root.Query<Button>(className:"sp-offer-row").ToList();
        static void InsideScreen(string where,VisualElement e)
        {
            if(e==null)throw new Exception(where+" : élément absent");var r=e.worldBound;var s=Root.worldBound;
            if(r.height<44||r.xMin<s.xMin-1||r.yMin<s.yMin-1||r.xMax>s.xMax+1||r.yMax>s.yMax+1)throw new Exception(where+" : "+e.name+" coupé "+r);
        }
        static void NoAddress(string where)
        {
            var bad=Root.Query<Label>().ToList().FirstOrDefault(l=>l.text!=null&&(l.text.Contains("http")||l.text.Contains("wikipedia")));
            if(bad!=null)throw new Exception(where+" : adresse affichée « "+bad.text+" »");
        }
        static List<Action> BuildFinanceDirectionSteps()
        {
            var list=new List<Action>();
            list.Add(()=>{var c=App.Career;c.EnsureWorld(App.Database);c.world.debt=2500000;
                foreach(var (back,amount,label) in new[]{(2,1450000L,"Billetterie • championnat"),(5,-3200000L,"Salaires de l’effectif"),(9,820000L,"Recettes hebdomadaires estimées"),(12,-410000L,"Exploitation et infrastructures"),(16,250000L,"Prime de titre • coupe"),(20,-90000L,"Contrat staff • préparateur"),(24,-60000L,"Stage de préparation • local")})
                    c.life.ledger.Add(new AccountEntry{day=c.life.day-back,amount=amount,label=label});});
            foreach(var f in new[]{("deplie",2448,1848,0),("plie",1080,2520,1),("paysage",2520,1080,1)}){var (tag,width,height,size)=f;
                void Shot(string name){list.Add(()=>{Capture(tag+"-"+name);if(Root.Q(className:"modal-backdrop")==null&&Root.Q("sponsor-workspace")!=null)CheckShell(tag+" · "+name);NoAddressIfNew(tag+" · "+name);});}
                list.Add(()=>{PlayerPrefs.SetInt("interface-size",size);Resize(width,height);SetField("financeTab","Budget");Call("Navigate","Finances");});list.Add(()=>{});
                Shot("budget");
                list.Add(()=>Click("finance-tab-Billetterie"));Shot("billetterie");
                list.Add(()=>Click("finance-tab-Comptabilité"));Shot("comptabilite");
                list.Add(()=>Click("finance-tab-Partenaires"));list.Add(()=>{});Shot("partenaires");
                // Ancien écran : faire défiler jusqu'à la première offre pour montrer la saisie.
                list.Add(()=>{if(!NewFinance)ScrollIntoView(Root.Query<NumberField>().ToList().FirstOrDefault(x=>(x.name??"").StartsWith("sponsor-bonus-europe-",StringComparison.Ordinal)));});
                list.Add(()=>{if(!NewFinance)Capture(tag+"-partenaires-offre");});
                // Nouvel écran : proposition visible, saisie conservée d'une offre à l'autre, barre d'actions entière, signature.
                string first=null;long typed=0;
                list.Add(()=>{if(!NewFinance)return;var rows=OfferRows();if(rows.Count==0)throw new Exception(tag+" : aucune offre de partenariat");first=rows[0].name;if(tag=="plie")Click(first);});
                list.Add(()=>{});
                list.Add(()=>{if(!NewFinance)return;Capture(tag+"-partenaires-proposition");string index=first.Substring("sponsor-offer-row-".Length);
                    foreach(var name in new[]{"sponsor-sign-","sponsor-negotiate-","sponsor-decline-"})InsideScreen(tag,Root.Q<Button>(name+index));
                    var amount=Root.Q<NumberField>("sponsor-amount-"+index);var body=amount.GetFirstAncestorOfType<ScrollView>().contentViewport.worldBound;
                    if(amount.worldBound.yMin>body.yMax-48)throw new Exception(tag+" : montant hors de la zone visible à l'ouverture");
                    CheckNumberEntry(amount);typed=amount.value+1000;amount.value=typed;
                    if(tag=="plie")Call("CloseModal");});
                list.Add(()=>{if(!NewFinance)return;var other=OfferRows().FirstOrDefault(r=>r.name!=first);if(other!=null)Click(other.name);});
                list.Add(()=>{if(!NewFinance)return;Call("CloseModal");Click(first);});
                list.Add(()=>{if(!NewFinance)return;var amount=Root.Q<NumberField>("sponsor-amount-"+first.Substring("sponsor-offer-row-".Length));
                    if(amount.value!=typed)throw new Exception(tag+" : saisie perdue en changeant d'offre ("+amount.value+" au lieu de "+typed+")");
                    Root.Q<Foldout>("sponsor-clauses").value=true;});
                list.Add(()=>{if(NewFinance)ScrollIntoView(Root.Query<NumberField>().ToList().FirstOrDefault(x=>(x.name??"").StartsWith("sponsor-bonus-title-",StringComparison.Ordinal)));});
                list.Add(()=>{if(!NewFinance)return;Capture(tag+"-partenaires-primes");Call("CloseModal");});
                Shot("comptabilite-retour");
                list.Add(()=>Call("Navigate","Direction"));list.Add(()=>TryClick("direction-tab-Conseil"));Shot("direction-conseil");
                list.Add(()=>TryClick("direction-tab-Stade"));Shot("direction-stade");
                list.Add(()=>TryClick("direction-tab-Revenus"));
                list.Add(()=>TryClick("direction-tab-Supporteurs"));Shot("direction-supporteurs");
                list.Add(()=>TryClick(Root.Q("direction-tab-Club")!=null?"direction-tab-Club":"direction-tab-Vie du club"));Shot("direction-club");
                list.Add(()=>{var fold=Root.Q<Foldout>("direction-fold-network");if(fold!=null)fold.value=true;else TryClick("direction-tab-Réseau");});Shot("direction-reseau");
                list.Add(()=>Call("Navigate","Infrastructures"));list.Add(()=>{});Shot("infrastructures");
            }
            // Une offre signée en une touche depuis l'onglet, sans que la liste des emplacements bouge.
            float at=0;string signed=null;
            list.Add(()=>{PlayerPrefs.SetInt("interface-size",0);Resize(2448,1848);SetField("financeTab","Partenaires");Call("Navigate","Finances");});list.Add(()=>{});
            list.Add(()=>{if(!NewFinance)return;var s=Root.Q<ScrollView>("sponsor-list");s.scrollOffset=new Vector2(0,Mathf.Min(120,MaxOffset(s)));at=s.scrollOffset.y;var rows=OfferRows();signed=rows[rows.Count-1].name;Click(signed);});
            list.Add(()=>{if(!NewFinance)return;int index=int.Parse(signed.Substring("sponsor-offer-row-".Length));Click("sponsor-sign-"+index);
                if(App.Career.world.sponsors[index].status!="signed")throw new Exception("Accepter ne signe pas l'offre");});
            list.Add(()=>{});
            list.Add(()=>{if(!NewFinance)return;var s=Root.Q<ScrollView>("sponsor-list");if(Mathf.Abs(s.scrollOffset.y-Mathf.Min(at,MaxOffset(s)))>ScrollTolerance)throw new Exception("Liste des partenaires déplacée après signature : "+s.scrollOffset.y+" au lieu de "+at);
                Capture("deplie-partenaires-signe");audit.AppendLine("Partenaires : proposition signée en une touche, saisie conservée, liste immobile.");});
            return list;
        }
        static void NoAddressIfNew(string where){if(Root.Q("finance-month")!=null||Root.Q("sponsor-workspace")!=null||Root.Q("direction-tabs")!=null)NoAddress(where);}
    }
}
