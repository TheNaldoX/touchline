using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.UIElements;
using Touchline.Core;

namespace Touchline.Editor
{
    // film/ui-refonte-lotG-N : Formation (quatre onglets), Équipes et banc en match (plié, déplié « petite », paysage).
    // Un nom contenant « avant » ne fait que capturer l'ancien écran, sans les contrôles.
    public static partial class CiUiScreens
    {
        static List<Action> BuildFormationSteps()
        {
            var list=new List<Action>();bool check=!Path.GetFileName(Output).Contains("avant");int waited=0;
            bool only=Path.GetFileName(Output).Contains("paysage");
            var formats=UxFormats.Where(x=>only?x.tag=="paysage":x.tag=="plie"||x.tag=="deplie-petite"||x.tag=="paysage").ToArray();
            var young=new List<string>();string loaned=null;
            list.Add(()=>{var c=App.Career;c.EnsureWorld(App.Database);c.PrepareLineup(App.Database);c.life.revenue*=4;
                young.AddRange(c.AcademyPaths(App.Database).Where(y=>y.group=="academy").Select(y=>y.player));
                if(young.Count<formats.Length+2)throw new Exception("Pas assez de jeunes : "+young.Count);
                // Un jeune prêté, pour l'onglet Prêts.
                loaned=young[young.Count-1];var p=App.Database.Find(loaned);var host=App.Database.clubs.First(x=>x.playable&&x.id!=c.club);
                var contract=c.Contract(App.Database,loaned);contract.parent=c.club;contract.club=host.id;contract.loanUntil=c.life.day+200;p.team=host.id;
                c.world.youth.First(y=>y.player==loaned).group="loan";});
            void Size((string tag,int width,int height,int size) f){PlayerPrefs.SetInt("interface-size",f.size);ResizeHalf(f.width,f.height);}
            void Tap(VisualElement row)
            {
                if(row==null)throw new Exception("Ligne absente");var at=row.worldBound.center;
                using(var e=PointerDownEvent.GetPooled(new Event{type=EventType.MouseDown,mousePosition=at,button=0})){e.target=row;row.SendEvent(e);}
                using(var e=PointerUpEvent.GetPooled(new Event{type=EventType.MouseUp,mousePosition=at,button=0})){e.target=row;row.SendEvent(e);}
            }
            // Plié et paysage bas : pas de volet à côté de la liste, il s'ouvre en fenêtre.
            bool Sheet(string roster)=>Root.Q(roster+"-detail")==null;
            void Select(string roster,string id)=>((Dictionary<string,string>)typeof(TouchlineApp).GetField("rosterSelected",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(App))[roster]=id;
            void Whole(string where,VisualElement e)
            {
                if(e==null)throw new Exception(where+" : élément absent");var r=e.worldBound;var s=Root.worldBound;
                if(!Visible(e)||r.width<47.5f||r.height<47.5f||r.xMin<-1||r.yMin<-1||r.xMax>s.xMax+1||r.yMax>s.yMax+1)throw new Exception(where+" : coupé ou trop petit "+r);
            }
            void ListHeight(string where,string name,string tag)
            {
                var share=Root.Q<ListView>(name).worldBound.height/Root.worldBound.height;audit.AppendLine(where+" : liste "+(share*100).ToString("0")+" % de la hauteur");
                if(share<(tag=="paysage"?.35f:.5f))throw new Exception(where+" : liste trop basse");
            }
            foreach(var f in formats){var format=f;string tag=format.tag;
                list.Add(()=>{Size(format);Call("Navigate","Club");});list.Add(()=>{});
                list.Add(()=>{SetField("academyTab","Aperçu");Call("Navigate","Formation");});
                list.Add(()=>{Capture(tag+"-formation-apercu");if(check){Inside(tag+" · Aperçu",Root.Q(className:"content"));ReportCut(tag+" · Aperçu",Root.Q(className:"content"));}
                    Click("academy-tab-"+(check?"Joueurs":"Parcours"));});
                list.Add(()=>Capture(tag+"-formation-joueurs"));
                if(!check){
                    list.Add(()=>{SetField("depthTab",DepthTeams.U19);Call("Navigate","Équipes");});
                    list.Add(()=>Capture(tag+"-equipes"));continue;
                }
                float at=0;string youth=null;
                list.Add(()=>{Inside(tag+" · Joueurs",Root.Q(className:"content"));FiltersReadable(tag);ReportCut(tag+" · Joueurs",Root.Q(className:"content"));ListHeight(tag+" · Joueurs","academy-players",tag);
                    var s=Root.Q<ListView>("academy-players").Q<ScrollView>();s.scrollOffset=new Vector2(0,Mathf.Min(150,MaxOffset(s)));at=s.scrollOffset.y;});
                list.Add(()=>{Call("Build");});list.Add(()=>{});
                list.Add(()=>{var s=Root.Q<ListView>("academy-players").Q<ScrollView>();if(Mathf.Abs(s.scrollOffset.y-at)>ScrollTolerance)throw new Exception(tag+" : liste déplacée par une reconstruction "+s.scrollOffset.y+" / "+at);Click("academy-tab-Prêts");});
                list.Add(()=>{Capture(tag+"-formation-prets");Inside(tag+" · Prêts",Root.Q(className:"content"));ReportCut(tag+" · Prêts",Root.Q(className:"content"));
                    if(Root.Q("academy-loan-row-"+loaned)==null)throw new Exception(tag+" : prêt absent");if(Sheet("academy-loans"))Tap(Root.Q("academy-loan-row-"+loaned));});
                list.Add(()=>{if(Root.Q("academy-loans-sheet")==null)return;Capture(tag+"-formation-pret-fiche");Whole(tag+" · Fiche du prêt",Root.Q("academy-detail-profile"));Call("CloseModal");});
                list.Add(()=>Click("academy-tab-Joueurs"));list.Add(()=>{});
                list.Add(()=>{var s=Root.Q<ListView>("academy-players").Q<ScrollView>();if(Mathf.Abs(s.scrollOffset.y-at)>ScrollTolerance)throw new Exception(tag+" : liste déplacée en changeant d'onglet "+s.scrollOffset.y+" / "+at);Click("academy-tab-Encadrement");});
                list.Add(()=>{Capture(tag+"-formation-encadrement");Inside(tag+" · Encadrement",Root.Q(className:"content"));ReportCut(tag+" · Encadrement",Root.Q(className:"content"));Click("academy-tab-Joueurs");});
                // Promotion : onglet Joueurs, « Promouvoir », « Confirmer » (trois touches).
                list.Add(()=>{youth=young.First(id=>App.Database.Find(id).team.StartsWith("academy-"));Select("academy-players",youth);Call("Build");});
                list.Add(()=>{if(Sheet("academy-players")){var view=Root.Q<ListView>("academy-players");var row=view.Query(className:"squad-player-row").ToList().First(r=>r.worldBound.yMin>=view.worldBound.yMin-1&&r.worldBound.yMax<=view.worldBound.yMax+1&&young.Contains(r.name.Substring("academy-row-".Length))&&App.Database.Find(r.name.Substring("academy-row-".Length)).team.StartsWith("academy-"));
                        youth=row.name.Substring("academy-row-".Length);Tap(row);}});
                list.Add(()=>{Capture(tag+"-formation-volet");Whole(tag+" · Promouvoir",Root.Q("academy-detail-promote"));Whole(tag+" · Fiche",Root.Q("academy-detail-profile"));Call("AcademyPlayerPlan",youth);});
                list.Add(()=>{Capture(tag+"-formation-plan");Whole(tag+" · Enregistrer",Root.Q("academy-save-plan"));Whole(tag+" · Intégrer",Root.Q("academy-promote"));Call("CloseModal");});
                list.Add(()=>{if(Sheet("academy-players"))Tap(Root.Q("academy-row-"+youth));});
                list.Add(()=>{var s=Root.Q<ListView>("academy-players").Q<ScrollView>();at=s.scrollOffset.y;Submit(Root.Q<Button>("academy-detail-promote"));});
                list.Add(()=>Click("Confirmer"));list.Add(()=>{});
                list.Add(()=>{Capture(tag+"-formation-promu");if(App.Database.Find(youth).team!=App.Career.club)throw new Exception(tag+" : jeune non intégré");
                    var s=Root.Q<ListView>("academy-players").Q<ScrollView>();if(Mathf.Abs(s.scrollOffset.y-at)>ScrollTolerance)throw new Exception(tag+" : liste déplacée par la promotion");});
                // Équipes : mêmes lignes, déplacement annulable, championnat en fenêtre.
                string moved=null,team=null;
                list.Add(()=>{SetField("depthTab",DepthTeams.First);Call("Navigate","Équipes");});
                list.Add(()=>{Capture(tag+"-equipes-premiere");Inside(tag+" · Équipes",Root.Q(className:"content"));ListHeight(tag+" · Équipes","teams-players",tag);ReportCut(tag+" · Équipes",Root.Q(className:"content"));Click("teams-tab-"+DepthTeams.U19);});
                list.Add(()=>{var row=Root.Q<ListView>("teams-players").Query(className:"squad-player-row").ToList().First();moved=row.name.Substring("teams-player-".Length);team=App.Career.DepthTeamOf(App.Database,moved);Select("teams-players",moved);if(Sheet("teams-players"))Tap(row);else Click("teams-tab-"+DepthTeams.U19);});
                // Le bandeau « Annuler » ne dure que six secondes : déplacement et annulation dans la même étape.
                list.Add(()=>{Capture(tag+"-equipes-u19");var move=Root.Q<Button>("teams-move-"+DepthTeams.Reserve+"-"+moved);Whole(tag+" · Déplacer",move);Submit(move);
                    if(App.Career.DepthTeamOf(App.Database,moved)!=DepthTeams.Reserve)throw new Exception(tag+" : joueur non déplacé");
                    Click("kit-undo-action");if(App.Career.DepthTeamOf(App.Database,moved)!=team)throw new Exception(tag+" : annulation sans effet");});
                list.Add(()=>Click("teams-league-open"));
                list.Add(()=>{Capture(tag+"-equipes-championnat");Call("CloseModal");});
            }
            // Banc en match : « Banc » et « Fermer » d'au moins 48 unités en plié.
            var plie=UxFormats.First(x=>x.tag=="plie");
            list.Add(()=>{Size(plie);var c=App.Career;c.PrepareLineup(App.Database);var next=c.world.fixtures.Where(x=>!x.played&&(x.home==c.club||x.away==c.club)).OrderBy(x=>x.day).First();c.life.day=next.day;c.life.nextFixture=next.day;Call("Navigate","Match");});
            list.Add(()=>{});
            list.Add(()=>Click("match-kickoff"));
            list.Add(()=>{if(!(bool)Call("FilmMatchReady")&&++waited<400)stage--;});
            list.Add(()=>{});
            list.Add(()=>{Arena.Paused=true;Call("Navigate","Match");Arena.Paused=true;});list.Add(()=>{});
            list.Add(()=>{Capture("plie-direct");if(check)Whole("Banc",Root.Q("match-bench-open"));Click("match-bench-open");});
            list.Add(()=>{});
            list.Add(()=>{Capture("plie-banc");if(check)Whole("Fermer",Root.Q("match-bench").Query<Button>().ToList().First(b=>b.text=="Fermer"));Call("CloseModal");audit.AppendLine("Lot G : contrôles terminés.");});
            return list;
        }
    }
}
