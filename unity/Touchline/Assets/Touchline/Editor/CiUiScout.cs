using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using Touchline.Core;

namespace Touchline.Editor
{
    // film/ui-scout-N : recherche de remplaçant (plié, déplié, paysage), avec dix journées simulées dans tous les championnats.
    public static partial class CiUiScreens
    {
        const int ScoutRounds=10;
        // Trois images par étape : à douze, le rendu logiciel dépassait le délai global avant la fin du film.
        static bool FocusedScout=>System.IO.Path.GetFileName(Output).StartsWith("ui-scout",StringComparison.Ordinal)||System.IO.Path.GetFileName(Output).StartsWith("ui-marche",StringComparison.Ordinal)||System.IO.Path.GetFileName(Output).StartsWith("ui-datamatch",StringComparison.Ordinal)||System.IO.Path.GetFileName(Output).StartsWith("ui-saison",StringComparison.Ordinal);
        static void SeedScout()
        {
            var c=App.Career;c.EnsureWorld(App.Database);c.PrepareLineup(App.Database);var played=new Dictionary<string,int>();
            foreach(var f in c.world.fixtures.Where(f=>!f.played&&!f.knockout&&f.league!="friendly").OrderBy(f=>f.day).ToList()){
                played.TryGetValue(f.home,out int h);played.TryGetValue(f.away,out int a);if(h>=ScoutRounds||a>=ScoutRounds)continue;
                played[f.home]=h+1;played[f.away]=a+1;c.SimulateFixture(App.Database,f);
            }
            audit.AppendLine("Joueurs suivis : "+c.ScoutLines(false).Count);
        }
        static void ScoutChecks(string where)
        {
            CheckShell(where);var screen=Root.worldBound;var problems=new List<string>();
            foreach(var name in new[]{"scout-title","scout-scatter","scout-table","scout-radars"}){
                var e=Root.Q(name);if(e==null){problems.Add("absent : "+name);continue;}
                if(e.worldBound.width<200||e.worldBound.xMax>screen.xMax+1||e.worldBound.xMin<screen.xMin-1)problems.Add(name+" coupé ou trop étroit ("+e.worldBound+")");
            }
            var zone=Root.Q("data-workspace");if(zone==null)throw new Exception(where+" : Centre des données non affiché");
            foreach(var b in zone.Query<Button>().ToList().Where(Visible))if(b.worldBound.height>0&&b.worldBound.height<47.5f)problems.Add("cible "+(b.name??b.text)+" "+b.worldBound.height.ToString("0"));
            if(problems.Count>0)throw new Exception(where+" : "+string.Join(" ; ",problems.Take(8)));
        }
        static List<Action> BuildScoutSteps()
        {
            var list=new List<Action>{SeedScout};
            void ScrollTo(string name){var s=Root.Q<ScrollView>("data-scroll");var e=Root.Q(name);if(s!=null&&e!=null)s.scrollOffset=new Vector2(0,s.scrollOffset.y+e.worldBound.yMin-s.worldBound.yMin);}
            // Depuis la fiche joueur, en premier : le rendu logiciel peut dépasser le délai global sur les dernières étapes.
            list.Add(()=>{Resize(1080,2520);Call("Navigate","Club");});
            list.Add(()=>App.PlayerProfile(App.Database.Squad(App.Career.club).OrderByDescending(p=>p.rating).First().id));
            list.Add(()=>{});list.Add(()=>{Capture("plie-fiche");Click("profile-replace");});list.Add(()=>{});
            list.Add(()=>{if(Root.Q("scout-title")==null)throw new Exception("La fiche n'ouvre pas la recherche de remplaçant");Capture("plie-depuis-fiche");});
            foreach(var f in new[]{("plie",1080,2520),("deplie",2184,1968),("paysage",2520,1080)}){var (tag,width,height)=f;
                list.Add(()=>{Resize(width,height);SetField("dataSection","Remplacer");Call("Navigate","Club");});
                list.Add(()=>Call("Navigate","Données"));list.Add(()=>{var s=Root.Q<ScrollView>("data-scroll");if(s!=null)s.scrollOffset=Vector2.zero;});list.Add(()=>{});
                list.Add(()=>{foreach(var n in new[]{"scout-age","scout-value","scout-minutes"}){var e=Root.Q(n);audit.AppendLine(tag+" · "+n+" : "+(e==null?"absent":e.worldBound+" visible="+Visible(e)+" opacité="+e.resolvedStyle.opacity));}});
                list.Add(()=>{Capture(tag+"-titre");ScoutChecks(tag);});
                foreach(var part in new[]{"scout-filters","scout-cloud","scout-table","scout-radars"}){var p=part;list.Add(()=>ScrollTo(p));list.Add(()=>{});list.Add(()=>Capture(tag+"-"+p.Substring("scout-".Length)));}
            }
            return list;
        }
    }
}
