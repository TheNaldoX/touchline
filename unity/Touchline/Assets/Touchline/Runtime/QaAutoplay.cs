using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Profiling;
using Touchline.Core;

namespace Touchline
{
    // Parcours automatique pour l'émulateur (lancé avec -qa-autoplay) : crée une carrière, visite les écrans
    // principaux, joue un match avec les noms affichés, puis écrit le résumé de performance dans le journal.
    // Aucun toucher simulé : les écrans sont appelés directement. Le script adb lit les lignes TL_QA_*.
    public sealed partial class TouchlineApp
    {
        const float QaSettle=2.5f; // secondes d'attente avant chaque capture (mise en page, animations d'entrée)
        void QaShot(string name)=>QaProbe.Mark("SHOT",QaProbe.TextValue("-qa-pass","qa")+"-"+name);
        IEnumerator QaScreen(string label,Action open)
        {
            QaProbe.Context="screen:"+label;using(QaProbe.Stage("screen."+label))open();yield return new WaitForSecondsRealtime(QaSettle);for(int i=0;i<4;i++)yield return null;QaShot(label); // 4 images au moins : le rendu logiciel de l'émulateur peut descendre sous 1 image/s
        }
        // Animations : le match est avancé (sans affichage, par tranches de 30 s de jeu) jusqu'à quelques secondes avant le premier
        // but d'une copie de l'état (même graine donc même issue), pour que le temps réel limité de l'émulateur montre le but,
        // les célébrations, l'abattement et les virages. -qa-goal=0 désactive, -qa-lead=N règle l'avance en secondes de jeu.
        IEnumerator QaSeekGoal()
        {
            var live=arena.Simulation;var state=Career.match;float lead=QaProbe.IntValue("-qa-lead",10);QaProbe.Context="seek-goal";
            var probe=new MatchSimulation(Database,JsonUtility.FromJson<MatchState>(JsonUtility.ToJson(state)));
            float goalTime=-1;int guard=0;
            while(goalTime<0&&!probe.State.finished&&guard++<400){
                if(probe.State.halfTime)probe.ResumeHalf();
                probe.Advance(30);var goal=probe.State.events.Find(e=>e.kind=="goal");if(goal!=null)goalTime=goal.time;
                if(guard%5==0)yield return null;
            }
            if(goalTime<0){QaProbe.Mark("GOAL","none found");yield break;}
            float target=Mathf.Max(0,goalTime-lead);int steps=0;
            while(live.State.clock<target&&!live.State.finished&&steps++<400){
                if(live.State.halfTime)live.ResumeHalf();
                live.Advance(Mathf.Min(30,target-live.State.clock));if(steps%5==0)yield return null;
            }
            QaProbe.Mark("GOAL","goal at clock="+goalTime.ToString("0")+"s, jumped to clock="+live.State.clock.ToString("0")+"s");
            qaGoalScore=live.State.score[0]+live.State.score[1];qaGoalArmed=true;
        }
        bool qaGoalArmed;int qaGoalScore,qaGoalShots;float qaGoalAt=-1,qaNextShot;
        // Captures chaque 2 s (temps réel) pendant 24 s à partir du but : célébration, replay, abattement, retour au jeu.
        void QaGoalShots(float started)
        {
            if(!qaGoalArmed||Career.match==null)return;
            int score=Career.match.score[0]+Career.match.score[1];float now=Time.realtimeSinceStartup;
            if(qaGoalAt<0&&score>qaGoalScore){qaGoalAt=now;qaNextShot=now+.5f;QaProbe.Mark("GOAL","scored at clock="+Career.match.clock.ToString("0")+"s");}
            if(qaGoalAt>=0&&qaGoalShots<12&&now>=qaNextShot){qaGoalShots++;qaNextShot=now+2f;QaProbe.Context="goal+"+Mathf.RoundToInt(now-qaGoalAt)+"s";QaShot("goal-"+qaGoalShots.ToString("00"));}
        }
        // Stades : même arène reconstruite avec la capacité et les recettes d'un club de palier 3 puis de palier 1 (valeurs rétablies ensuite).
        IEnumerator QaStadiumTour()
        {
            var sim=arena.Simulation;var club=Array.Find(Database.clubs,c=>c.id==Career.match.home);if(club==null)yield break;
            int capacity=club.stadiumCapacity;long revenue=club.annualRevenue;bool paused=arena.Paused;
            foreach(var (label,cap,rev) in new[]{("tier3",80000,250000000L),("tier1",20000,10000000L)}){
                club.stadiumCapacity=cap;club.annualRevenue=rev;QaProbe.Context="stadium-"+label;
                CreateArena(sim);arena.Paused=true;page="Match";Build();if(presentationPending){CancelPresentation();CloseModal();}arena.SetNameDisplay(MatchNameDisplay.Off);
                QaProbe.Mark("STADIUM",label+" tier="+StadiumModules.TierOf(club));
                yield return new WaitForSecondsRealtime(QaSettle);for(int i=0;i<4;i++)yield return null;QaShot("stadium-"+label+"-tv");
                arena.Zoom(.6f);arena.ReframeCamera();yield return new WaitForSecondsRealtime(QaSettle);for(int i=0;i<4;i++)yield return null;QaShot("stadium-"+label+"-wide");arena.Zoom(-.6f);
                arena.CameraMode();yield return new WaitForSecondsRealtime(QaSettle);for(int i=0;i<4;i++)yield return null;QaShot("stadium-"+label+"-tactical");arena.CameraMode();
            }
            club.stadiumCapacity=capacity;club.annualRevenue=revenue;CreateArena(sim);arena.Paused=paused;page="Match";Build();
        }
        // Générique TV : figé (horloge manuelle) puis positionné aux instants clés pour les captures. Match réel de la
        // carrière, puis une vraie rencontre de Premier League du calendrier (deux clubs anglais) ; aucune identité imposée.
        static readonly (string name,float time)[] QaTvMoments={("generique",1.1f),("affiche",3.7f),("compo",6.1f),("chiffres",10.4f)};
        IEnumerator QaTvPresentation()
        {
            QaProbe.Context="tv";tvIntroManual=true;
            if(tvIntro==null)StartTvIntroForMatch();
            string matchKey=tvIntroData?.key;
            foreach(var (label,time) in QaTvMoments){var t=time;yield return QaScreen("tv-"+label,()=>TvIntroSeek(t));}
            FinishTvIntro(false);
            var pl=Career.world?.fixtures.Find(x=>x.league=="eng.1"&&!x.played);
            if(pl!=null){PlayTvIntro(TvIntroFor(pl,null),null);foreach(var (label,time) in QaTvMoments){var t=time;yield return QaScreen("tv-pl-"+label,()=>TvIntroSeek(t));}FinishTvIntro(false);}
            tvIntroPlayedFor=matchKey;tvIntroManual=false;
        }
        // Immersion : interview bord terrain et causerie au vestiaire, horloge manuelle, une réponse simulée chacune.
        IEnumerator QaImmersion()
        {
            QaProbe.Context="immersion";tvSceneManual=true;
            yield return QaScreen("interview",()=>{ShowInterview(null);TvSceneSeek(2.6f);});
            if(tvScene!=null)yield return QaScreen("interview-reponse",()=>{FilmAnswer(1);TvSceneSeek(tvSceneTime+.8f);});
            CloseScene(false);
            yield return QaScreen("vestiaire",()=>{ShowLockerRoom(null);TvSceneSeek(2.6f);});
            yield return QaScreen("vestiaire-reactions",()=>{FilmAnswer(1);TvSceneSeek(tvSceneTime+2.4f);});
            CloseScene(false);tvSceneManual=false;
        }
        IEnumerator QaAutoplayRoutine()
        {
            string pass=QaProbe.TextValue("-qa-pass","qa");int matchSeconds=QaProbe.IntValue("-qa-match-seconds",100);
            var metrics=gameObject.AddComponent<QaMetrics>();
            QaProbe.Mark("START","pass="+pass+" screen="+Screen.width+"x"+Screen.height+" dpi="+Screen.dpi+" gpu="+SystemInfo.graphicsDeviceName+" api="+SystemInfo.graphicsDeviceType+" dev="+Debug.isDebugBuild);
            // Mode léger : le rendu logiciel de l'émulateur bloquait le fil principal plus de 5 s (ANR) au lancement du match.
            int quality=QaProbe.IntValue("-qa-quality",0);PlayerPrefs.SetInt("render-quality",quality);GetComponent<RenderBudget>()?.SetQuality(quality);QaProbe.Mark("QUALITY","render-quality="+quality);
            QaProbe.Context="launch-menu";yield return new WaitForSecondsRealtime(3);QaShot("menu");
            QaProbe.Context="create-career";launchDraftManager="QA";launchBusy=true;yield return CreateLaunchCareerSteps();yield return new WaitForSecondsRealtime(QaSettle);for(int i=0;i<4;i++)yield return null;
            if(!careerSelected){QaProbe.Mark("ERROR","career not created");QaProbe.Mark("DONE","failed");yield break;}
            QaShot("bureau");
            if(QaProbe.TextValue("-qa-scenario","")=="national"){yield return QaNationalRoutine(metrics,pass);yield break;} // parcours « sélection » (QaNationalScenario.cs)
            if(QaProbe.TextValue("-qa-scenario","")=="saison"){yield return QaSeasonRoutine(metrics,pass);yield break;} // parcours « histoire du club » (QaSeasonScenario.cs)
            if(QaProbe.TextValue("-qa-scenario","")=="sponsors"){yield return QaSponsorRoutine(metrics,pass);yield break;} // parcours « partenariats » (QaSponsorScenario.cs)
            if(QaProbe.TextValue("-qa-scenario","")=="match"){yield return QaMatchRoutine(metrics,pass);yield break;} // parcours « match complet » (QaMatchScenario.cs)
            if(QaProbe.TextValue("-qa-scenario","")=="ui"){yield return QaInterfaceRoutine(metrics,pass);yield break;} // parcours « refonte » (QaInterfaceScenario.cs)
            foreach(var screen in new[]{"Effectif","Direction","Statistiques","Tactique","Calendrier"}){var target=screen;yield return QaScreen(target,()=>Navigate(target));}
            yield return QaScreen("Tactique-roles",()=>{tacticalTab="Rôles";Navigate("Tactique");});tacticalTab="Composition";
            yield return QaScreen("Tactique-phases",()=>{tacticalTab="Phases";Navigate("Tactique");});
            yield return QaScreen("Tactique-sans-ballon",()=>{tacticalTab="Sans ballon";Navigate("Tactique");});
            yield return QaScreen("Tactique-systeme",()=>{tacticalTab="Composition";Navigate("Tactique");OpenFormationSheet();});CloseModal();
            foreach(var screen in new[]{"Équipes","Fins de contrat","Vie du match","Sélection"}){var target=screen;yield return QaScreen(target.Replace(' ','-').Replace("é","e").Replace("É","E"),()=>Navigate(target));}
            // Recrutement : quelques cibles suivies, deux observations et une journée de détection tenue tout de suite.
            try{var targets=Database.players.Where(p=>p.team!=Career.club&&Database.clubs.Any(c=>c.id==p.team&&c.playable)).OrderByDescending(p=>p.value).Take(4).ToList();
                foreach(var t in targets)if(!Career.shortlist.Contains(t.id))Career.ToggleShortlist(t.id);foreach(var t in targets.Take(2))try{Career.Scout(Database,t.id);}catch(Exception){}
                var trial=Career.ActiveYouthTrial??Career.OrganiseYouthTrial(Database,Career.HomeCountry(Database));trial.day=Career.life.day;Career.YouthTrialsDay(Database);}catch(Exception e){QaProbe.Mark("ERROR","recrutement "+e.Message);}
            yield return QaScreen("Recrutement-suivis",()=>{recruitmentTab="Suivis";Navigate("Recrutement");});
            yield return QaScreen("Recrutement-detection",()=>{recruitmentTab="Détection";Navigate("Recrutement");});
            yield return QaScreen("Recrutement-marche",()=>{recruitmentTab="Marché";Navigate("Recrutement");});
            var squadPair=Database.Squad(Career.club).Where(p=>!p.Goalkeeper).OrderByDescending(p=>p.rating).Take(2).ToArray();
            if(squadPair.Length==2){yield return QaScreen("Profil-radar",()=>{profileStartTab="Attributs";PlayerProfile(squadPair[0].id);});CloseModal();
                yield return QaScreen("Comparaison-radar",()=>ComparePlayers(squadPair[0].id,squadPair[1].id));CloseModal();}
            yield return QaScreen("Reglages",()=>Navigate("Réglages"));
            yield return QaScreen("Pack-logos",LogoPackScreen);CloseModal();
            // Match : on avance au jour du match, comme le bouton « Jusqu'au match ».
            if(Career.life.nextFixture!=int.MaxValue)Career.life.day=Math.Max(Career.life.day,Career.life.nextFixture);
            yield return QaScreen("lobby",()=>Navigate("Match"));
            tvIntroManual=true; // générique figé : capturé plus bas (QaTvPresentation), sans coup d'envoi automatique
            QaProbe.Context="match-start";using(QaProbe.Stage("match.all")){RunDecision(()=>StartCareerMatch(false));float loadStart=Time.realtimeSinceStartup;while((matchLoading||arena==null)&&Time.realtimeSinceStartup-loadStart<180)yield return null;}yield return new WaitForSecondsRealtime(QaSettle);for(int i=0;i<4;i++)yield return null;
            if(arena==null||Career.match==null){QaProbe.Mark("ERROR","match not started");QaProbe.Mark("DONE","failed");yield break;}
            QaShot("prematch");QaProbe.Context="prematch";yield return new WaitForSecondsRealtime(3);for(int i=0;i<3;i++)yield return null;
            if(presentationPending)yield return QaTvPresentation();
            if(presentationPending)yield return QaImmersion();
            if(QaProbe.IntValue("-qa-stadium",1)==1)yield return QaStadiumTour(); // au coup d'envoi : le ballon est au centre, la caméra cadre le terrain entier
            arena.SetNameDisplay(MatchNameDisplay.All);arena.SetLiveSpeed(QaProbe.IntValue("-qa-speed",5)); // x5 : le rendu logiciel de l'émulateur est trop lent pour avancer le match à x1
            if(QaProbe.IntValue("-qa-goal",1)==1)yield return QaSeekGoal();
            if(presentationPending){CancelPresentation();StartPresentedMatch();}else{CloseModal();arena.Paused=false;}
            float started=Time.realtimeSinceStartup;bool profiling=QaProbe.IntValue("-qa-profiler",0)==1,profiled=false;int shots=0;
            QaProbe.Dynamic=()=>{var m=Career.match;if(arena==null||m==null)return "match";return (arena.GoalReplayActive?"match-replay":arena.Paused?"match-paused":"match")+":min"+(Mathf.FloorToInt(m.clock/m.SecondsPerMinute)/10*10).ToString("00");};
            if(profiling){Profiler.logFile=Path.Combine(Application.persistentDataPath,"qa-"+pass+".raw");Profiler.enableBinaryLog=true;Profiler.enabled=true;profiled=true;QaProbe.Mark("PROFILER","start "+Profiler.logFile);}
            while(Time.realtimeSinceStartup-started<matchSeconds&&Career.match!=null&&!Career.match.finished)
            {
                float t=Time.realtimeSinceStartup-started;
                if(profiled&&t>30){Profiler.enabled=false;Profiler.enableBinaryLog=false;profiled=false;QaProbe.Mark("PROFILER","stop");}
                if(shots<3&&t>8+shots*Mathf.Max(10,matchSeconds/4f)){QaShot("match-"+(++shots));}
                QaGoalShots(started);
                if(arena.Paused&&!arena.GoalReplayActive&&Career.match.halfTime){arena.Simulation.ResumeHalf();arena.Paused=false;}
                yield return null;
            }
            if(profiled){Profiler.enabled=false;Profiler.enableBinaryLog=false;}
            QaProbe.Dynamic=null;
            QaProbe.Context="match-options";using(QaProbe.Stage("options.all"))MatchOptions();yield return new WaitForSecondsRealtime(QaSettle);for(int i=0;i<4;i++)yield return null;QaShot("match-options");CloseModal();
            QaProbe.Context="match-pause";arena.Paused=true;
            metrics.Report(pass);PerfMonitor.Instance?.WriteBenchmark(pass);
            yield return ReportProblemRoutine(false); // bundle seul : TL_QA_REPORT
            QaProbe.Context="share";ReportProblem();QaProbe.Mark("DONE","ok"); // la feuille de partage met le jeu en pause : le script la capture après DONE
        }
    }
}
