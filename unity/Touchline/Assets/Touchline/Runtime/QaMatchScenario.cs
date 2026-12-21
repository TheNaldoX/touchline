using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Touchline.Core;

namespace Touchline
{
    // Parcours QA « match complet » (-qa-scenario=match, branche qa/matchcomplet-N@pack) : accueil, bureau, avant-match,
    // generique, vestiaire, coup d'envoi, deux mi-temps jouees en direct avec une capture toutes les -qa-interval secondes
    // de jeu (defaut 10) et a chaque evenement (but, faute, carton, hors-jeu, blessure, remplacement, corner, penalty,
    // coup franc, replay), mi-temps (causerie, banc, consignes), pause et reprise, fin de match, analyse, retour menu.
    // Les ecrans sont appeles directement, comme QaAutoplay ; les captures sont nommees par minute de match.
    public sealed partial class TouchlineApp
    {
        int qaShotTotal,qaEventShots;float qaLastShotReal=-10;
        static readonly HashSet<string> QaEventKinds=new HashSet<string>{"goal","foul","yellow","red","offside","injury","substitution","woodwork","save","shout","order"};
        static readonly HashSet<string> QaPhaseKinds=new HashSet<string>{"corner","penalty","free-kick","throw-in","goal-kick"};
        string QaStamp(MatchState m)=>(m.period==2?"2":"1")+"-"+Mathf.FloorToInt(m.clock/m.SecondsPerMinute).ToString("00")+"-"+Mathf.FloorToInt(m.clock%m.SecondsPerMinute).ToString("0");
        void QaMatchShot(string label,MatchState m)
        {
            if(qaShotTotal>=450)return;qaShotTotal++;qaLastShotReal=Time.realtimeSinceStartup;QaShot(label+"-"+(m!=null?QaStamp(m):"x")+"-n"+qaShotTotal.ToString("000"));
        }
        // Remplacement prepare comme depuis le banc : le joueur le plus fatigue (hors gardien) laisse sa place au meilleur remplacant disponible.
        void QaPrepareSubstitution(MatchState m)
        {
            try{
                var outgoing=m.actors.Where(a=>a.side==0&&!a.sentOff&&a.slot>0).OrderBy(a=>a.fitness).FirstOrDefault();if(outgoing==null)return;
                var pool=(m.homeSquad.Count>0?m.homeSquad.Select(Database.Find).Where(p=>p!=null):Database.Squad(Career.club)).Where(p=>!p.Goalkeeper&&!m.actors.Any(a=>a.side==0&&a.id==p.id)&&!m.used.Contains(p.id));
                foreach(var p in pool.OrderByDescending(p=>p.rating)){
                    if(Career.LineupRestriction(Database,outgoing.slot,p.id)!=null)continue;
                    Career.AssignTacticalPlayer(Database,outgoing.slot,p.id);QaProbe.Mark("MATCH","substitution prepared out="+outgoing.id+" in="+p.id+" at "+QaStamp(m));return;
                }
                QaProbe.Mark("MATCH","no substitute available");
            }catch(Exception e){QaProbe.Mark("ERROR","substitution : "+e.Message);}
        }
        IEnumerator QaMatchHalfTime(string pass)
        {
            var m=Career.match;QaProbe.Context="halftime";QaProbe.Mark("MATCH","half-time at "+QaStamp(m)+" score="+m.score[0]+"-"+m.score[1]);
            yield return QaSettleShot("mt-arret");
            float wait=Time.realtimeSinceStartup;while(tvScene==null&&Time.realtimeSinceStartup-wait<12)yield return null; // causerie de mi-temps : se lance seule (MaybeHalftimeLocker)
            if(tvScene!=null){
                QaProbe.Mark("MATCH","half-time locker room shown");
                yield return QaSettleShot("mt-vestiaire");yield return QaSettleShot("mt-vestiaire-2");
                FilmAnswer(1);yield return QaSettleShot("mt-vestiaire-reponse");
                if(tvScene!=null){FilmAnswer(0);yield return QaSettleShot("mt-vestiaire-reaction");}
                if(tvScene!=null)CloseScene(true);yield return new WaitForSecondsRealtime(1);
            }else QaProbe.Mark("MATCH","half-time locker room NOT shown");
            QaProbe.Context="halftime-bench";MatchBench();yield return QaSettleShot("mt-banc");CloseModal();
            QaPrepareSubstitution(m);MatchBench();yield return QaSettleShot("mt-banc-apres");CloseModal();
            QaProbe.Context="halftime-orders";MatchInstructionPanel();yield return QaSettleShot("mt-consignes");
            MatchInstructionShortcuts.Apply(Career,MatchInstruction.Line,2);CloseModal();
            MatchAnalysis();yield return QaSettleShot("mt-analyse");CloseModal();
            arena.Simulation.ResumeHalf();arena.Paused=false;QaProbe.Mark("MATCH","second half resumed; substitutions="+m.substitutions[0]+" pending="+m.pendingSubstitutions.Count);
        }
        IEnumerator QaMatchRoutine(QaMetrics metrics,string pass)
        {
            var started=Time.realtimeSinceStartup;int budget=QaProbe.IntValue("-qa-match-seconds",1500);bool compact=budget<300;
            int interval=QaProbe.IntValue("-qa-interval",compact?30:10);int speed=QaProbe.IntValue("-qa-speed",compact?5:3);
            float limit=compact?420:1700;string failure=null;
            foreach(var screen in new[]{"Effectif","Tactique","Calendrier"}){var target=screen;yield return QaScreen(target,()=>Navigate(target));}
            if(Career.life.nextFixture!=int.MaxValue)Career.life.day=Math.Max(Career.life.day,Career.life.nextFixture);
            yield return QaScreen("lobby",()=>Navigate("Match"));
            tvIntroManual=true;
            QaProbe.Context="match-start";using(QaProbe.Stage("match.all")){RunDecision(()=>StartCareerMatch(false));float loadStart=Time.realtimeSinceStartup;while((matchLoading||arena==null)&&Time.realtimeSinceStartup-loadStart<180)yield return null;}yield return new WaitForSecondsRealtime(QaSettle);for(int i=0;i<4;i++)yield return null;
            if(arena==null||Career.match==null){QaProbe.Mark("ERROR","match not started");QaProbe.Mark("DONE","failed");yield break;}
            QaShot("prematch");yield return new WaitForSecondsRealtime(3);
            if(presentationPending)yield return QaTvPresentation();
            if(presentationPending)yield return QaImmersion();
            var m=Career.match;
            arena.SetNameDisplay(MatchNameDisplay.All);arena.SetLiveSpeed(speed);
            if(presentationPending){CancelPresentation();StartPresentedMatch();}else{CloseModal();arena.Paused=false;}
            QaProbe.Mark("MATCH","kickoff home="+m.home+" away="+m.away+" speed="+speed+" interval="+interval+" compact="+compact);
            QaProbe.Dynamic=()=>{var mm=Career.match;if(arena==null||mm==null)return "match";return (arena.GoalReplayActive?"match-replay":arena.Paused?"match-paused":"match")+":min"+(Mathf.FloorToInt(mm.clock/mm.SecondsPerMinute)/10*10).ToString("00");};
            float nextShot=0;int seen=m.events.Count;string lastPhase=m.phase;int replayShots=0,replayCount=0;float replayNext=0;bool wasReplay=false;bool didOrders=false,didPause=false,didOrder=false,didShout=false,didSub=false,didOptions=false,didHalf=false;
            var phaseShots=new Dictionary<string,int>();
            while(!m.finished&&Career.match==m){
                float real=Time.realtimeSinceStartup-started;float minute=m.clock/m.SecondsPerMinute;
                if(real>limit){QaProbe.Mark("MATCH","time budget exhausted at "+QaStamp(m)+", remaining played without display");break;}
                // Mi-temps
                if(m.halfTime&&!didHalf){didHalf=true;yield return QaMatchHalfTime(pass);nextShot=m.clock;seen=m.events.Count;continue;}
                if(m.halfTime){arena.Simulation.ResumeHalf();arena.Paused=false;}
                // Replay de but : une image toutes les 2 s reelles, 4 au plus
                if(arena.GoalReplayActive){
                    if(!wasReplay){wasReplay=true;replayCount++;replayShots=0;replayNext=Time.realtimeSinceStartup+.3f;QaProbe.Mark("MATCH","goal replay #"+replayCount+" at "+QaStamp(m));}
                    if(replayShots<4&&Time.realtimeSinceStartup>=replayNext){replayShots++;replayNext=Time.realtimeSinceStartup+2f;QaMatchShot("replay"+replayCount,m);}
                }else wasReplay=false;
                // Evenements
                for(;seen<m.events.Count;seen++){
                    var e=m.events[seen];if(!QaEventKinds.Contains(e.kind)||qaEventShots>=140)continue;
                    if(Time.realtimeSinceStartup-qaLastShotReal<.8f&&e.kind!="goal"&&e.kind!="red")continue;
                    qaEventShots++;QaProbe.Mark("EVENT",e.kind+" side="+e.side+" at "+QaStamp(m)+" : "+e.text);QaMatchShot("ev-"+e.kind,m);
                }
                if(m.phase!=lastPhase){
                    lastPhase=m.phase;
                    if(QaPhaseKinds.Contains(m.phase)){phaseShots.TryGetValue(m.phase,out var n);if(n<8){phaseShots[m.phase]=n+1;yield return new WaitForSecondsRealtime(.6f);QaMatchShot("ph-"+m.phase,m);}}
                }
                // Cadence reguliere par temps de jeu
                if(m.clock>=nextShot&&!arena.Paused){nextShot=m.clock+interval;QaMatchShot("t",m);}
                // Interventions scriptees (pause et reprise, consignes, remplacement, ordre, cri, options)
                if(!didPause&&minute>=8&&!arena.GoalReplayActive){didPause=true;QaProbe.Context="pause";arena.Paused=true;yield return QaSettleShot("pause");arena.Paused=false;yield return new WaitForSecondsRealtime(1);QaMatchShot("reprise",m);}
                if(!didOrders&&minute>=14&&!arena.GoalReplayActive){didOrders=true;QaProbe.Context="orders";arena.Paused=true;MatchInstructionPanel();yield return QaSettleShot("consignes");MatchInstructionShortcuts.Apply(Career,MatchInstruction.Pressing,2);CloseModal();arena.Paused=false;QaProbe.Mark("MATCH","pressing intense at "+QaStamp(m));}
                if(!didOrder&&minute>=22&&!arena.GoalReplayActive){didOrder=true;try{if(arena.Simulation.CanOrder()){arena.Simulation.Order("keepBall");QaProbe.Mark("MATCH","order keepBall at "+QaStamp(m));}else QaProbe.Mark("MATCH","order refused");}catch(Exception ex){QaProbe.Mark("ERROR","ordre : "+ex.Message);}}
                if(!didShout&&minute>=30&&!arena.GoalReplayActive){didShout=true;try{if(arena.Simulation.CanShout()){arena.Simulation.Shout("focus");QaProbe.Mark("MATCH","shout focus at "+QaStamp(m));}else QaProbe.Mark("MATCH","shout refused");}catch(Exception ex){QaProbe.Mark("ERROR","cri : "+ex.Message);}}
                if(!didOptions&&minute>=36&&!arena.GoalReplayActive){didOptions=true;QaProbe.Context="match-options";arena.Paused=true;MatchOptions();yield return QaSettleShot("options");CloseModal();arena.Paused=false;}
                if(!didSub&&didHalf&&minute>=65&&!arena.GoalReplayActive){didSub=true;QaProbe.Context="substitution";arena.Paused=true;MatchBench();yield return QaSettleShot("banc-65");CloseModal();QaPrepareSubstitution(m);MatchBench();yield return QaSettleShot("banc-65-apres");CloseModal();arena.Paused=false;}
                // Reprise automatique si le jeu reste a l'arret sans raison (menus fermes)
                if(arena.Paused&&!arena.GoalReplayActive&&!m.halfTime&&!m.finished&&tvScene==null&&modal==null){arena.Paused=false;}
                yield return null;
            }
            QaProbe.Dynamic=null;
            if(Career.match==m&&!m.finished){QaProbe.Context="fast-forward";arena.Paused=true;int guard=0;while(!m.finished&&guard++<400){if(m.halfTime)arena.Simulation.ResumeHalf();arena.Simulation.Advance(30);if(guard%5==0)yield return null;}}
            QaProbe.Mark("MATCH","full-time "+m.home+" "+m.score[0]+"-"+m.score[1]+" "+m.away+" shots_taken="+qaShotTotal+" events="+m.events.Count);
            QaProbe.Context="fulltime";arena.Paused=true;
            yield return QaSettleShot("ft-1");yield return QaSettleShot("ft-2");
            yield return QaScreen("ft-analyse",()=>MatchAnalysis());CloseModal();
            QaProbe.Context="after";using(QaProbe.Stage("match.leave"))LeaveFinishedMatch();
            yield return new WaitForSecondsRealtime(6);yield return QaSettleShot("apres-match");
            yield return QaScreen("apres-bureau",()=>Navigate("Bureau"));
            yield return QaScreen("apres-calendrier",()=>Navigate("Calendrier"));
            QaProbe.Context="menu-return";ReturnToLaunchMenu();yield return QaSettleShot("retour-menu");
            metrics.Report(pass);
            QaProbe.Mark("DONE",failure==null?"ok":"failed");
        }
    }
}
