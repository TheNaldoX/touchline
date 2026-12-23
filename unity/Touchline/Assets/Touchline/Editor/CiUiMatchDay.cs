using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using Touchline.Core;

namespace Touchline.Editor
{
    // film/ui-journee-N : calendrier, avant-match, direct, feuilles Consignes et Banc, résumé (plié, déplié « petite » et
    // normal, paysage). Un nom contenant « avant » ne fait que capturer l'ancien écran, sans les contrôles.
    public static partial class CiUiScreens
    {
        static List<Action> BuildMatchDaySteps()
        {
            var list=new List<Action>();bool check=!Path.GetFileName(Output).Contains("avant");int waited=0;string today=null;
            var formats=UxFormats.Where(x=>x.tag=="deplie-petite"||x.tag=="plie"||!Path.GetFileName(Output).Contains("court")&&(x.tag=="deplie"||x.tag=="paysage")).ToArray();
            void OnScreen(string where,VisualElement e){if(e==null)throw new Exception(where+" : élément absent");var r=e.worldBound;var s=Root.worldBound;
                if(!Visible(e)||r.width<1||r.height<44||r.xMin<-1||r.yMin<-1||r.xMax>s.xMax+1||r.yMax>s.yMax+1)throw new Exception(where+" : hors écran "+r);}
            void Size((string tag,int width,int height,int size) f){PlayerPrefs.SetInt("interface-size",f.size);ResizeHalf(f.width,f.height);}
            // Aucun mot d'un libellé plus large que sa place (sinon il est coupé au milieu).
            void Whole(string where,TextElement t){if(t==null)throw new Exception(where+" : texte absent");var room=t.contentRect.width;
                var word=t.text.Split(' ','\n').Max(w=>t.MeasureTextSize(w,0,VisualElement.MeasureMode.Undefined,0,VisualElement.MeasureMode.Undefined).x);
                if(word>room+1)throw new Exception(where+" : coupé « "+t.text+" » "+word.ToString("0")+" > "+room.ToString("0"));}
            void WholeToday(string where){var today=Root.Q<Button>("calendar-today");if(today.worldBound.xMax>Root.Q(className:"calendar-month").worldBound.xMax+1)throw new Exception(where+" : « Aujourd’hui » dépasse du mois");Whole(where,today);}
            void WaitArena(){if(!(bool)Call("FilmMatchReady")&&++waited<400)stage--;}
            list.Add(()=>{var c=App.Career;c.EnsureWorld(App.Database);c.PrepareLineup(App.Database);
                var own=c.world.fixtures.Where(f=>f.home==c.club||f.away==c.club).OrderBy(f=>f.day).ToList();
                for(int i=0;i<3;i++){own[i].played=true;own[i].hg=2-i;own[i].ag=1;}
                c.life.day=own[3].day;c.life.nextFixture=own[3].day;today=own[3].id;});
            foreach(var f in formats){var format=f;
                list.Add(()=>{Size(format);Call("Navigate","Club");});list.Add(()=>{});
                list.Add(()=>{SetField("calendarTab","Calendrier");Call("Navigate","Calendrier");});list.Add(()=>{});
                list.Add(()=>{Capture(format.tag+"-calendrier");if(!check)return;
                    var rows=Root.Q<ListView>("calendar-upcoming");var share=rows.worldBound.height/Root.worldBound.height;
                    audit.AppendLine(format.tag+" : liste des rencontres "+(share*100).ToString("0")+" % de la hauteur");
                    if(share<.55f)throw new Exception(format.tag+" : liste trop basse "+share);
                    var row=rows.Q<Button>("calendar-next-"+today);if(row==null||row.worldBound.yMax>rows.worldBound.yMax+1||row.worldBound.yMin<rows.worldBound.yMin-1)throw new Exception(format.tag+" : match du jour non visible à l'ouverture");
                    OnScreen(format.tag+" · amical",Root.Q("calendar-friendly"));
                    var chips=Root.Q("calendar-own-form").Query<Label>(className:"tl-form-chip").ToList();if(chips.Count>1&&chips.Max(c=>c.worldBound.yMin)-chips.Min(c=>c.worldBound.yMin)>2)throw new Exception(format.tag+" : pastilles de forme empilées");
                    var status=Root.Q<DropdownField>("calendar-status").Q<TextElement>(className:"unity-base-popup-field__text");Whole(format.tag+" · filtre",status);
                    if(format.tag!="plie")WholeToday(format.tag);ReportCut(format.tag+" · Calendrier",Root.Q(className:"content"));});
                if(check&&format.tag=="plie"){list.Add(()=>Click("calendar-tab-grid"));list.Add(()=>{Capture(format.tag+"-calendrier-mois");OnScreen(format.tag+" · mois",Root.Q("calendar-next"));WholeToday(format.tag);});}
                list.Add(()=>{SetField("calendarTab","Préparation");Call("Navigate","Calendrier");});
                list.Add(()=>Capture(format.tag+"-preparation"));
                list.Add(()=>{SetField("calendarTab","Calendrier");Call("Navigate","Match");});list.Add(()=>{});
                list.Add(()=>{Capture(format.tag+"-avant-match");if(!check)return;
                    OnScreen(format.tag+" · coup d'envoi",Root.Q("match-kickoff"));OnScreen(format.tag+" · match rapide",Root.Q("match-quick"));ReportCut(format.tag+" · avant-match",Root.Q(className:"content"));});
            }
            // En plié, les titres longs de l'en-tête restent entiers.
            foreach(var longPage in new[]{"Finances","Infrastructures"}){var id=longPage;
                list.Add(()=>{Size(formats.First(x=>x.tag=="plie"));Call("Navigate",id);});list.Add(()=>{});
                list.Add(()=>{Capture("plie-titre-"+id);if(!check)return;var title=Root.Q<Label>("page-title");var room=title.contentRect;
                    var longest=title.text.Split(' ').Max(word=>title.MeasureTextSize(word,0,VisualElement.MeasureMode.Undefined,0,VisualElement.MeasureMode.Undefined).x);
                    if(longest>room.width+1||title.worldBound.yMax>Root.Q(className:"kit-header").worldBound.yMax+1)throw new Exception("Titre coupé : "+title.text);});
            }
            // Match du jour en deux touches depuis l'accueil : « Au match » puis « Coup d'envoi ».
            list.Add(()=>{Size(formats[0]);Call("Navigate","Club");});list.Add(()=>{});
            list.Add(()=>Click("manager-continue"));list.Add(()=>{});
            if(check){
                list.Add(()=>{Click("lobby-talk-calm");Click("match-kickoff");});
                list.Add(WaitArena);list.Add(()=>{});
                list.Add(()=>{if(Arena==null||Arena.Paused||Root.Q("prematch-presentation")!=null)throw new Exception("Le coup d'envoi en deux touches ne lance pas le match");
                    if(!App.Career.match.mindset[0].talks.Any())throw new Exception("Causerie d'avant-match non appliquée");Arena.Paused=true;});
            }else{
                list.Add(()=>{SetField("tvIntroManual",true);Click("Entrer sur le terrain");});
                list.Add(WaitArena);list.Add(()=>{Call("FinishTvIntro",false);Call("CloseScene",false);Call("Navigate","Match");});list.Add(()=>{});
                list.Add(()=>{if(Root.Q<Button>("prematch-kickoff")!=null)Click("prematch-kickoff");});list.Add(()=>{Arena.Paused=true;});
            }
            list.Add(()=>{Arena.Simulation.Advance(20*App.Career.match.SecondsPerMinute);Arena.Paused=true;});
            foreach(var f in formats){var format=f;bool folded=format.tag=="plie";
                list.Add(()=>{Size(format);Call("Navigate","Match");Arena.Paused=true;});list.Add(()=>{});list.Add(()=>{});
                list.Add(()=>{Capture(format.tag+"-direct");if(!check)return;
                    foreach(var b in Root.Q(className:"match-controls").Query<Button>().ToList()){OnScreen(format.tag+" · "+b.name+b.text,b);Whole(format.tag+" · direct",b);}
                    var buttons=Root.Q(className:"match-controls").Query<Button>().ToList();if(buttons.Max(b=>b.worldBound.yMin)-buttons.Min(b=>b.worldBound.yMin)>4)throw new Exception(format.tag+" : commandes sur plusieurs lignes");
                    ReportCut(format.tag+" · direct",Root.Q("match-viewport").parent);});
                list.Add(()=>Call("MatchInstructionPanel"));list.Add(()=>{});
                list.Add(()=>{Capture(format.tag+"-consignes");if(check){var p=Root.Q("match-instructions").worldBound;var s=Root.worldBound;
                    if(folded?p.yMin<s.height*.25f:p.xMin<s.width*.45f)throw new Exception(format.tag+" : la feuille Consignes cache le terrain "+p);}Call("CloseModal");});
                list.Add(()=>Call("MatchBench"));list.Add(()=>{});
                list.Add(()=>{Capture(format.tag+"-banc");if(check){var chips=Root.Query<Button>().ToList().Where(b=>b.name!=null&&b.name.StartsWith("bench-out-")).ToList();
                    if(chips.Count<10)throw new Exception(format.tag+" : joueurs à sortir absents");foreach(var chip in chips)OnScreen(format.tag+" · "+chip.name,chip);ReportCut(format.tag+" · banc",Root.Q("match-bench"));}Call("CloseModal");});
            }
            if(check){
                // Remplacement en trois touches : Banc, joueur qui sort, « Faire entrer ».
                list.Add(()=>{Size(formats[0]);Call("Navigate","Match");Arena.Paused=true;});list.Add(()=>{});
                list.Add(()=>Click("match-bench-open"));list.Add(()=>{});
                list.Add(()=>Click(Root.Query<Button>().ToList().Last(b=>b.name!=null&&b.name.StartsWith("bench-out-")).name));list.Add(()=>{});
                list.Add(()=>{var enter=Root.Query<Button>().ToList().First(b=>b.name!=null&&b.name.StartsWith("bench-enter-")&&b.enabledSelf);OnScreen("faire entrer",enter);Click(enter.name);});
                list.Add(()=>{if(App.Career.match.pendingSubstitutions.Count(p=>p.side==0)!=1)throw new Exception("Remplacement non préparé en trois touches");Capture("banc-prevu");Call("CloseModal");});
            }
            list.Add(()=>{Arena.Simulation.PlayToEnd();});list.Add(()=>{});
            foreach(var f in formats){var format=f;
                list.Add(()=>{Call("CloseModal");Size(format);Call("Navigate","Match");});list.Add(()=>{});
                list.Add(()=>{SetField("matchAnalysisTab","Résumé");Call("MatchAnalysis");});list.Add(()=>{});
                list.Add(()=>{Capture(format.tag+"-resume");if(!check)return;if(Root.Q("match-recap-result")==null||Root.Q("match-motm")==null)throw new Exception(format.tag+" : résumé incomplet");
                    OnScreen(format.tag+" · continuer",Root.Q("match-continue"));ReportCut(format.tag+" · résumé",Root.Q("match-analysis"));});
            }
            if(check){list.Add(()=>Click("match-continue"));list.Add(()=>{if(Root.Q<Label>("page-title")?.text=="Match")throw new Exception("Continuer ne quitte pas le match");});}
            return list;
        }
    }
}
