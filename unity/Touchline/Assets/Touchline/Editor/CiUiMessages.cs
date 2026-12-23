using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Touchline.Editor
{
    // film/ui-messages-N : boîte de réception et conversations (plié, déplié « petite » et normal, paysage).
    // Un nom contenant « avant » ne fait que capturer (comparaison avec l'ancien écran, sans les contrôles).
    public static partial class CiUiScreens
    {
        const int MinVisibleThreads=5;
        static List<Action> BuildMessagesSteps()
        {
            var list=new List<Action>();bool check=!Path.GetFileName(Output).Contains("avant");int round=0;
            int Pending()=>App.Career.life.messages.Count(App.Career.MessageNeedsDecision);
            ScrollView Threads()=>Root.Q("inbox-thread-list").Q<ScrollView>();
            void OnScreen(string where,VisualElement e){if(e==null)throw new Exception(where+" : élément absent");var r=e.worldBound;var s=Root.worldBound;
                if(r.width<1||r.height<44||r.xMin<-1||r.yMin<-1||r.xMax>s.xMax+1||r.yMax>s.yMax+1)throw new Exception(where+" : hors écran "+r);}
            list.Add(()=>App.Career.EnsureWorld(App.Database));
            foreach(var f in UxFormats.Where(x=>x.tag=="plie"||x.tag=="deplie-petite"||x.tag=="deplie"||x.tag=="paysage")){var format=f;bool folded=format.tag=="plie";float at=0;int medical=0;
                list.Add(()=>{
                    var c=App.Career;var squad=App.Database.Squad(c.club);c.life.messages.Clear();c.life.medical.Clear();
                    for(int i=0;i<24;i++)c.Mail(i%3==0?"Recrutement":"Adjoint",i%3==0?"Rapport de supervision "+i:"Point sur la semaine "+i,"Le compte rendu de la séance est disponible. Aucune décision n’est attendue de votre part.",i%4==0?null:squad[6+i%12].id,i%3==0?"scout":"talk");
                    c.Mail("Presse locale","Rumeur autour du vestiaire","Un journal évoque des tensions.",null,"press");
                    foreach(var p in squad.Skip(round*3).Take(3)){c.OpenInjury(App.Database,p.id,"bruise");medical=c.life.messages.Last(m=>m.player==p.id&&m.action=="medical").id;}
                    round++;PlayerPrefs.SetInt("interface-size",format.size);ResizeHalf(format.width,format.height);Call("Navigate","Club");});
                list.Add(()=>{});
                list.Add(()=>Call("Navigate","Messages"));list.Add(()=>{});
                list.Add(()=>{Capture(format.tag+"-messages");if(!check)return;
                    var view=Threads().contentViewport.worldBound;int visible=Root.Query<VisualElement>(className:"msg-row").ToList().Count(r=>Visible(r)&&r.worldBound.yMin>=view.yMin-1&&r.worldBound.yMax<=view.yMax+1);
                    audit.AppendLine(format.tag+" : "+visible+" fils entièrement visibles");if(visible<MinVisibleThreads)throw new Exception(format.tag+" : "+visible+" fils visibles");
                    Inside(format.tag+" · Messages",Root.Q(className:"content"));ReportCut(format.tag+" · Messages",Root.Q(className:"content"));
                    foreach(var chip in Root.Q("inbox-primary-filters").Query<Button>().ToList())OnScreen(format.tag+" · puce "+chip.name,chip);});
                if(!check){
                    list.Add(()=>Call("OpenMessage",medical));list.Add(()=>{});
                    list.Add(()=>{Capture(format.tag+"-conversation");Call("CloseModal");});
                    list.Add(()=>{PlayerPrefs.SetInt("interface-size",format.size);Call("ContactPicker");});
                    list.Add(()=>{Capture(format.tag+"-contacts");Call("CloseModal");Call("Conversation",App.Career.lineup[9]);});
                    list.Add(()=>{Capture(format.tag+"-discussion");Call("CloseModal");Call("Navigate","Presse");});
                    list.Add(()=>Capture(format.tag+"-presse"));
                    continue;
                }
                // Trois décisions traitées à la suite sans revenir à la liste.
                if(folded){list.Add(()=>{var first=Root.Query<Button>().ToList().First(b=>b.name!=null&&b.name.StartsWith("inbox-open-"));Submit(first);});list.Add(()=>{});}
                for(int i=0;i<3;i++){int done=i;
                    list.Add(()=>{Capture(format.tag+"-decision-"+(done+1));
                        if(Pending()!=3-done)throw new Exception(format.tag+" : "+Pending()+" décision(s) au lieu de "+(3-done));
                        var button=Root.Q<Button>("inbox-medical-conservative");OnScreen(format.tag+" · décision "+(done+1),button);
                        ReportCut(format.tag+" · conversation",Root.Q("inbox-conversation"));Click("inbox-medical-conservative");});
                    list.Add(()=>{});
                }
                list.Add(()=>{Capture(format.tag+"-apres-decisions");if(Pending()!=0)throw new Exception(format.tag+" : décisions restantes "+Pending());Call("CloseModal");});
                // La liste garde sa position quand on ouvre une conversation.
                list.Add(()=>{var s=Threads();s.scrollOffset=new Vector2(0,Mathf.Min(300,MaxOffset(s)));at=s.scrollOffset.y;});
                list.Add(()=>{var view=Threads().contentViewport.worldBound;var row=Root.Query<VisualElement>(className:"msg-row").ToList().First(r=>Visible(r)&&r.worldBound.yMin>=view.yMin&&r.worldBound.yMax<=view.yMax);Submit(row.Q<Button>(className:"msg-open"));});
                list.Add(()=>{});
                list.Add(()=>{Capture(format.tag+"-conversation");if(Root.Q("inbox-conversation")==null)throw new Exception(format.tag+" : conversation absente");Call("CloseModal");});
                list.Add(()=>{if(Mathf.Abs(Threads().scrollOffset.y-at)>ScrollTolerance)throw new Exception(format.tag+" : liste déplacée "+at+" -> "+Threads().scrollOffset.y);Click("inbox-chip-Transferts");});
                list.Add(()=>{Capture(format.tag+"-filtre-transferts");Click("inbox-chip-À traiter");});
                list.Add(()=>{Capture(format.tag+"-rien-a-traiter");Click("inbox-chip-Tous");Click("inbox-mark-all-read");});
                list.Add(()=>{if(App.Career.life.messages.Any(m=>!m.read))throw new Exception(format.tag+" : messages non lus restants");Call("ContactPicker");});
                list.Add(()=>{Capture(format.tag+"-contacts");Call("CloseModal");Call("Conversation",App.Career.lineup[9]);});
                list.Add(()=>{Capture(format.tag+"-discussion");OnScreen(format.tag+" · envoi",Root.Q("conversation-send"));Call("CloseModal");Call("Navigate","Presse");});
                list.Add(()=>Capture(format.tag+"-presse"));
            }
            return list;
        }
    }
}
