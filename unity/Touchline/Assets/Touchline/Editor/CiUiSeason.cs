using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using Touchline.Core;

namespace Touchline.Editor
{
    // film/ui-saison-N : Centre des données, section Saison (classement mérité, projections, risque de blessure à venir),
    // plié et paysage (le bandeau de chiffres est masqué par le thème sur les écrans bas), avec dix journées simulées dans tous les championnats (SeedScout).
    public static partial class CiUiScreens
    {
        // Temps de jeu varié sur les matchs joués du club et quelques conditions basses : les trois niveaux de risque ont de quoi s'afficher.
        static void SeedSeason()
        {
            var c=App.Career;var db=App.Database;string league=c.world.divisions.First(d=>d.clubs.Contains(c.club)).id;
            var days=c.world.fixtures.Where(f=>f.played&&f.league!="friendly"&&(f.home==c.club||f.away==c.club)).Select(f=>f.day).Distinct().OrderBy(d=>d).ToList();
            var squad=db.Squad(c.club).OrderByDescending(p=>p.rating).ThenBy(p=>p.id,StringComparer.Ordinal).ToList();
            for(int i=0;i<squad.Count;i++){
                for(int k=0;k<days.Count;k++){
                    int minutes=i<9?90:i<14?(k%2==0?70:0):(k%4==0?20:0);if(minutes==0)continue;
                    c.world.aiDepth.matchNotes.Add(MatchNoteCodec.WriteLog(new MatchNote{id=squad[i].id,season=c.world.year,day=days[k],comp=league,opponent="",minutes=minutes,rating=6.5f}));
                }
                if(i%5==2){float fitness=58+i;squad[i].fitness=fitness;var life=c.life.players.FirstOrDefault(p=>p.id==squad[i].id);if(life!=null)life.fitness=fitness;}
            }
            var t=c.BuildDeservedTable();var own=t.rows.First(r=>r.club==c.club);
            audit.AppendLine("Mérité : "+t.covered+" matchs suivis sur "+t.played+", club "+own.rank+"e réel, "+own.deservedRank+"e mérité, "+own.coveredPoints+" pts contre "+own.xPts.ToString("0.0")+" mérités.");
            var p=c.BuildLeagueProjection(db);var mine=p.rows.First(r=>r.club==c.club);
            audit.AppendLine("Projection : "+p.remaining+" matchs restants, "+p.runs+" simulations, Europe "+p.europePlaces+" places, relégation "+p.relegationPlaces+", montée "+p.promotionPlaces+" ; club : titre "+mine.title.ToString("0.000")+", Europe "+mine.europe.ToString("0.000")+", relégation "+mine.relegation.ToString("0.000")+", "+mine.meanPoints.ToString("0.0")+" pts.");
            audit.AppendLine("Projection : somme des titres "+p.rows.Sum(r=>r.title).ToString("0.000")+".");
            var o=c.BuildInjuryOutlook(db);
            audit.AppendLine("Blessures : "+o.matches+" matchs sur "+o.days+" jours, échantillon "+o.sampleMatches+" matchs, "+o.expectedInjuries.ToString("0.00")+" blessures estimées, risque maximal "+o.rows.Where(r=>!r.injured).Max(r=>r.share>=0?r.usualPct:r.fullPct).ToString("0.0")+" %.");
        }
        static void SeasonChecks(string where,params string[] names)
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
            var small=zone.Query<Label>().ToList().FirstOrDefault(l=>Visible(l)&&!string.IsNullOrEmpty(l.text)&&!l.parent.ClassListContains("tl-stat")&&l.resolvedStyle.fontSize<11.9f);
            if(small!=null)problems.Add("texte sous 12 : "+small.text);
            var tab=Root.Q<Button>("data-section-Saison");if(tab==null)problems.Add("onglet Saison absent");
            var title=Root.Q<Label>("season-title");if(title!=null)audit.AppendLine(where+" · titre : "+title.text);
            audit.AppendLine(where+" · lignes : "+zone.Query<Button>(className:"tl-item").ToList().Count);
            if(problems.Count>0)throw new Exception(where+" : "+string.Join(" ; ",problems.Take(8)));
        }
        static List<Action> BuildSeasonSteps()
        {
            var list=new List<Action>{SeedScout,SeedSeason};
            void ScrollTo(string name){var s=Root.Q<ScrollView>("data-scroll");var e=Root.Q(name);if(s!=null&&e!=null)s.scrollOffset=new Vector2(0,s.scrollOffset.y+e.worldBound.yMin-s.worldBound.yMin);}
            var views=new (string view,string tag,string[] parts,string[] required)[]{
                ("Mérité","merite",new[]{"season-deserved","season-deserved-help"},new[]{"season-title","season-views","season-deserved-stats","season-deserved","season-deserved-source"}),
                ("Projections","projections",new[]{"season-projection","season-projection-help"},new[]{"season-title","season-views","season-projection-stats","season-projection","season-projection-method","season-projection-zones"}),
                ("Blessures","blessures",new[]{"season-injury","season-injury-help"},new[]{"season-title","season-views","season-injury-stats","season-injury","season-injury-method"})};
            foreach(var f in new[]{("plie",1080,2520),("paysage",2520,1080)}){var (tag,width,height)=f;
                foreach(var v in views){var view=v;
                    list.Add(()=>{Resize(width,height);SetField("dataSection","Saison");SetField("seasonView",view.view);Call("Navigate","Club");});
                    list.Add(()=>Call("Navigate","Données"));list.Add(()=>{var s=Root.Q<ScrollView>("data-scroll");if(s!=null)s.scrollOffset=Vector2.zero;});list.Add(()=>{});
                    list.Add(()=>{Capture(tag+"-"+view.tag);SeasonChecks(tag+" · "+view.view,view.required.Where(n=>tag=="plie"||!n.EndsWith("-stats",StringComparison.Ordinal)).ToArray());});
                    foreach(var part in view.parts){var p=part;list.Add(()=>ScrollTo(p));list.Add(()=>{});list.Add(()=>Capture(tag+"-"+view.tag+"-"+p.Substring("season-".Length)));}
                }
            }
            // Parcours : l'onglet Saison s'ouvre depuis une autre section, et une ligne de blessure ouvre la fiche du joueur.
            list.Add(()=>{SetField("dataSection","Équipe");SetField("seasonView","Blessures");Call("Navigate","Club");});
            list.Add(()=>Call("Navigate","Données"));list.Add(()=>Click("data-section-Saison"));list.Add(()=>{});
            list.Add(()=>{if(Root.Q("season-injury")==null)throw new Exception("L'onglet Saison n'ouvre pas la section");Capture("paysage-onglet-saison");});
            return list;
        }
    }
}
