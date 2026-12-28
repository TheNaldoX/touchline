using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using Touchline.Core;

namespace Touchline.Editor
{
    // film/ui-marche-N : Centre des données, section Marché (pépites, affaires, comparateur, besoins, ventes) et joueurs similaires,
    // plié, déplié et paysage, avec dix journées simulées dans tous les championnats (SeedScout).
    public static partial class CiUiScreens
    {
        static void MarketChecks(string where,params string[] names)
        {
            CheckShell(where);var screen=Root.worldBound;var problems=new List<string>();
            foreach(var name in names){
                var e=Root.Q(name);if(e==null){problems.Add("absent : "+name);continue;}
                if(e.worldBound.width<200||e.worldBound.xMax>screen.xMax+1||e.worldBound.xMin<screen.xMin-1)problems.Add(name+" coupé ou trop étroit ("+e.worldBound+")");
            }
            var zone=Root.Q("data-workspace");if(zone==null)throw new Exception(where+" : Centre des données non affiché");
            foreach(var b in zone.Query<Button>().ToList().Where(Visible)){var r=b.worldBound;if(r.height<=0)continue;
                if(r.height<47.5f)problems.Add("cible "+(b.name??b.text)+" "+r.height.ToString("0"));
                if(r.xMin<screen.xMin-1||r.xMax>screen.xMax+1)problems.Add("bouton coupé "+(b.name??b.text));}
            var small=zone.Query<Label>().ToList().FirstOrDefault(l=>Visible(l)&&!string.IsNullOrEmpty(l.text)&&l.resolvedStyle.fontSize<11.9f);
            if(small!=null)problems.Add("texte sous 12 : "+small.text);
            var title=Root.Q<Label>("market-title");if(title!=null)audit.AppendLine(where+" · titre : "+title.text);
            audit.AppendLine(where+" · lignes : "+zone.Query<Button>(className:"tl-item").ToList().Count);
            if(problems.Count>0)throw new Exception(where+" : "+string.Join(" ; ",problems.Take(8)));
        }
        static List<Action> BuildMarketSteps()
        {
            var list=new List<Action>{SeedScout};
            void ScrollTo(string name){var s=Root.Q<ScrollView>("data-scroll");var e=Root.Q(name);if(s!=null&&e!=null)s.scrollOffset=new Vector2(0,s.scrollOffset.y+e.worldBound.yMin-s.worldBound.yMin);}
            list.Add(()=>{
                var c=App.Career;var pool=c.MarketPool(App.Database);
                audit.AppendLine("Marché : "+pool.Count+" joueurs classés, "+RecruitmentDesk.Gems(pool).Count+" pépites, "+RecruitmentDesk.Bargains(pool).Count+" affaires, budget "+c.TransferBudget+", "+c.SaleAdvices(App.Database).Count+" ventes conseillées.");
                var players=c.ScoutPlayers(App.Database,false).Where(p=>p.group=="FW"&&p.Minutes>=ScoutFinder.MinSampleMinutes).OrderByDescending(p=>p.Threat).ThenBy(p=>p.id,StringComparer.Ordinal).Take(3).Select(p=>p.id).ToArray();
                SetField("marketCompare",players);
            });
            var views=new (string view,string tag,string[] parts,string[] required)[]{
                ("Pépites","pepites",new[]{"market-gems-cloud","market-gems"},new[]{"market-title","market-views","market-gems-scatter","market-gems"}),
                ("Affaires","affaires",new[]{"market-bargains"},new[]{"market-title","market-bargain-kinds","market-bargains"}),
                ("Comparer","comparer",new[]{"market-compare-radar","market-compare-table"},new[]{"market-title","market-compare-slots","market-radar","market-compare-table"}),
                ("Besoins","besoins",new[]{"market-need-FW","market-need-MF"},new[]{"market-title","market-need-GK","market-need-DF","market-need-MF","market-need-FW"}),
                ("Vendre","vendre",new[]{"market-sales"},new[]{"market-title","market-sales"})};
            foreach(var f in new[]{("plie",1080,2520),("paysage",2520,1080),("deplie",2184,1968)}){var (tag,width,height)=f;
                foreach(var v in views){var view=v;
                    if(tag=="deplie"&&view.view!="Comparer"&&view.view!="Besoins")continue;
                    list.Add(()=>{Resize(width,height);SetField("dataSection","Marché");SetField("marketView",view.view);Call("Navigate","Club");});
                    list.Add(()=>Call("Navigate","Données"));list.Add(()=>{var s=Root.Q<ScrollView>("data-scroll");if(s!=null)s.scrollOffset=Vector2.zero;});list.Add(()=>{});
                    list.Add(()=>{Capture(tag+"-"+view.tag);MarketChecks(tag+" · "+view.view,view.required);});
                    foreach(var part in view.parts){var p=part;list.Add(()=>ScrollTo(p));list.Add(()=>{});list.Add(()=>Capture(tag+"-"+view.tag+"-"+p.Substring("market-".Length)));}
                }
                // Choix d'un joueur du comparateur, puis joueurs similaires de la section Remplacer.
                list.Add(()=>{SetField("marketView","Comparer");SetField("dataSection","Marché");Call("Navigate","Club");});
                list.Add(()=>Call("Navigate","Données"));list.Add(()=>{});
                list.Add(()=>Click("market-slot-1"));list.Add(()=>{});list.Add(()=>{Capture(tag+"-comparer-choix");Call("CloseModal");});
                list.Add(()=>{SetField("dataSection","Remplacer");Call("Navigate","Club");});
                list.Add(()=>Call("Navigate","Données"));list.Add(()=>{});list.Add(()=>ScrollTo("scout-similar"));list.Add(()=>{});
                list.Add(()=>{Capture(tag+"-similaires");ScoutChecks(tag+" · similaires");if(Root.Q("scout-similar")==null)throw new Exception(tag+" : joueurs similaires absents");});
            }
            // Parcours : des similaires vers le comparateur.
            list.Add(()=>Click("scout-similar-compare"));list.Add(()=>{});
            list.Add(()=>{if(Root.Q("market-radar")==null)throw new Exception("Le bouton des similaires n'ouvre pas le comparateur");Capture("deplie-similaires-vers-comparateur");});
            return list;
        }
    }
}
