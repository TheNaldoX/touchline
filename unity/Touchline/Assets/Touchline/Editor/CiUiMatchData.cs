using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using Touchline.Core;

namespace Touchline.Editor
{
    // film/ui-datamatch-N : Centre des données, lot « match » : vues d'un match (tirs, passes, chaleur, momentum), réseau de la saison (Équipe)
    // et rapport chiffré (Adversaire), plié et paysage. Matchs joués par le moteur, dont deux contre le prochain adversaire.
    public static partial class CiUiScreens
    {
        const float MaxPitchShare=.62f;   // un terrain ne doit pas dépasser 62 % de la hauteur de l'écran
        static void SeedMatchData()
        {
            var c=App.Career;var state=c.DataState();var next=c.NextFixture();
            if(next==null){audit.AppendLine("Aucun prochain match : pas de confrontation semée.");return;}
            string opponent=next.home==c.club?next.away:next.home;
            for(int i=0;i<2;i++){
                var sim=MatchSimulation.Create(App.Database,c,opponent,(uint)(911+i),360);sim.PlayToEnd();
                state.matches.Add(DataCenter.Build(sim.State,c.world.year,c.life.day+10+i,c.world.divisions.First(d=>d.clubs.Contains(c.club)).id,opponent,i==0));DataCenter.AddPlayers(state,sim.State.data,c.world.year);
            }
            DataCenter.Prune(state,c.world.year);
            var last=state.matches[state.matches.Count-1];var o=c.BuildOpponentInsights(App.Database);
            audit.AppendLine("Dernier match : "+DataCenter.ParseShots(last.shots).Count+" tirs, "+MatchInsights.ParseSpots(last.spots).Count+" positions, "+MatchInsights.ParseHeat(last.heat).Count+" chaleurs, momentum "+last.momentum.Length+" caractères ; ajout par match "+(last.spots.Length+last.momentum.Length+last.heat.Length)+" caractères.");
            audit.AppendLine("Rapport chiffré : "+o.played+" matchs de championnat, "+o.meetings+" confrontations, "+o.strengths.Count+" forces, "+o.weaknesses.Count+" failles, "+o.plan.Count+" conseils.");
            foreach(var l in o.strengths.Concat(o.weaknesses).Concat(o.plan))audit.AppendLine("  "+l.text+" | "+l.basis);
        }
        static void MatchDataChecks(string where,params string[] names)
        {
            CheckShell(where);var screen=Root.worldBound;var problems=new List<string>();
            foreach(var name in names){
                var e=Root.Q(name);if(e==null){problems.Add("absent : "+name);continue;}
                if(e.worldBound.width<200||e.worldBound.xMax>screen.xMax+1||e.worldBound.xMin<screen.xMin-1)problems.Add(name+" coupé ou trop étroit ("+e.worldBound+")");
            }
            var zone=Root.Q("data-workspace");if(zone==null)throw new Exception(where+" : Centre des données non affiché");
            foreach(var pitch in zone.Query<VisualElement>(className:"dc-pitch").ToList()){
                var r=pitch.worldBound;audit.AppendLine(where+" · terrain "+pitch.name+" "+r.width.ToString("0")+"x"+r.height.ToString("0")+", "+pitch.Query<VisualElement>(className:"dc-node").ToList().Count+" joueurs, "+pitch.Query<VisualElement>(className:"map-shot").ToList().Count+" tirs, "+pitch.Query<VisualElement>(className:"map-heat").ToList().Count+" cases");
                if(r.height>screen.height*MaxPitchShare+2)problems.Add("terrain "+pitch.name+" trop haut ("+r.height.ToString("0")+")");
                if(r.height<120)problems.Add("terrain "+pitch.name+" trop petit ("+r.height.ToString("0")+")");
                if(Mathf.Abs(r.width/Mathf.Max(1,r.height)-105f/68f)>.08f)problems.Add("terrain "+pitch.name+" déformé ("+r.width.ToString("0")+"x"+r.height.ToString("0")+")");
            }
            foreach(var b in zone.Query<Button>().ToList().Where(Visible)){var r=b.worldBound;if(r.height<=0)continue;
                if(r.height<47.5f||r.width<47.5f)problems.Add("cible "+(b.name??b.text)+" "+r.width.ToString("0")+"x"+r.height.ToString("0"));
                if(r.xMin<screen.xMin-1||r.xMax>screen.xMax+1)problems.Add("bouton coupé "+(b.name??b.text));}
            var small=zone.Query<Label>().ToList().FirstOrDefault(l=>Visible(l)&&!string.IsNullOrEmpty(l.text)&&!l.parent.ClassListContains("tl-stat")&&l.resolvedStyle.fontSize<11.9f);
            if(small!=null)problems.Add("texte sous 12 : "+small.text);
            foreach(var reading in zone.Query<Label>(className:"dc-reading").ToList())audit.AppendLine(where+" · lecture : "+reading.text);
            if(problems.Count>0)throw new Exception(where+" : "+string.Join(" ; ",problems.Take(8)));
        }
        static List<Action> BuildMatchDataSteps()
        {
            var list=new List<Action>{SeedScout,SeedDataCenter,SeedMatchData};
            void ScrollTo(string name){var s=Root.Q<ScrollView>("data-scroll");var e=Root.Q(name);if(s!=null&&e!=null)s.scrollOffset=new Vector2(0,s.scrollOffset.y+e.worldBound.yMin-s.worldBound.yMin);}
            void Open(string section,string view){
                list.Add(()=>{SetField("dataSection",section);SetField("postView",view);SetField("postNetTheirs",false);Call("Navigate","Club");});
                list.Add(()=>Call("Navigate","Données"));list.Add(()=>{var s=Root.Q<ScrollView>("data-scroll");if(s!=null)s.scrollOffset=Vector2.zero;});list.Add(()=>{});
            }
            var views=new (string view,string tag,string[] required,string[] parts,string click)[]{
                ("Tirs","tirs",new[]{"post-views","post-shot-map","post-shots-0","post-shots-1"},new[]{"post-shots-0"},null),
                ("Passes","passes",new[]{"post-views","post-network-map","post-network-list"},new[]{"post-network-list"},"post-net-theirs"),
                ("Chaleur","chaleur",new[]{"post-views","post-heat-nav","post-heat-map"},new string[0],"post-heat-next"),
                ("Momentum","momentum",new[]{"post-views","post-momentum-chart","post-momentum-quarters"},new[]{"post-momentum-quarters"},null)};
            // Plié et paysage : avec le déplié en plus, le rendu logiciel dépassait le délai global (ui-datamatch-1, étape 169).
            foreach(var f in new[]{("plie",1080,2520),("paysage",2520,1080)}){var (tag,width,height)=f;
                list.Add(()=>Resize(width,height));
                foreach(var v in views){var view=v;
                    Open("Après-match",view.view);
                    list.Add(()=>{Capture(tag+"-"+view.tag);MatchDataChecks(tag+" · "+view.view,view.required);});
                    foreach(var part in view.parts){var p=part;list.Add(()=>ScrollTo(p));list.Add(()=>{});list.Add(()=>Capture(tag+"-"+view.tag+"-"+p.Substring("post-".Length)));}
                    if(view.click!=null){var name=view.click;
                        list.Add(()=>{var s=Root.Q<ScrollView>("data-scroll");if(s!=null)s.scrollOffset=Vector2.zero;});list.Add(()=>Click(name));list.Add(()=>{});
                        list.Add(()=>{Capture(tag+"-"+view.tag+"-suite");MatchDataChecks(tag+" · "+view.view+" · "+name);});
                    }
                }
                Open("Après-match","Rapport");
                list.Add(()=>{Capture(tag+"-rapport");MatchDataChecks(tag+" · Rapport","post-views","data-post-curve");});
                Open("Adversaire","Rapport");list.Add(()=>ScrollTo("data-opp-numbers"));list.Add(()=>{});
                list.Add(()=>{Capture(tag+"-adversaire-chiffres");MatchDataChecks(tag+" · Adversaire","data-opp-numbers");});
                Open("Équipe","Rapport");list.Add(()=>ScrollTo("data-network"));list.Add(()=>{});
                list.Add(()=>{Capture(tag+"-equipe-reseau");MatchDataChecks(tag+" · Équipe","data-network-map");});
            }
            return list;
        }
    }
}
