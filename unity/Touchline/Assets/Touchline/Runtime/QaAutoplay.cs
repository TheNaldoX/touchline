using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Profiling;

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
            QaProbe.Context="screen:"+label;open();yield return new WaitForSecondsRealtime(QaSettle);for(int i=0;i<4;i++)yield return null;QaShot(label); // 4 images au moins : le rendu logiciel de l'émulateur peut descendre sous 1 image/s
        }
        IEnumerator QaAutoplayRoutine()
        {
            string pass=QaProbe.TextValue("-qa-pass","qa");int matchSeconds=QaProbe.IntValue("-qa-match-seconds",100);
            var metrics=gameObject.AddComponent<QaMetrics>();
            QaProbe.Mark("START","pass="+pass+" screen="+Screen.width+"x"+Screen.height+" dpi="+Screen.dpi+" gpu="+SystemInfo.graphicsDeviceName+" api="+SystemInfo.graphicsDeviceType+" dev="+Debug.isDebugBuild);
            QaProbe.Context="launch-menu";yield return new WaitForSecondsRealtime(3);QaShot("menu");
            QaProbe.Context="create-career";launchDraftManager="QA";CreateLaunchCareer();yield return new WaitForSecondsRealtime(QaSettle);for(int i=0;i<4;i++)yield return null;
            if(!careerSelected){QaProbe.Mark("ERROR","career not created");QaProbe.Mark("DONE","failed");yield break;}
            QaShot("bureau");
            foreach(var screen in new[]{"Effectif","Direction","Statistiques","Tactique","Calendrier"}){var target=screen;yield return QaScreen(target,()=>Navigate(target));}
            yield return QaScreen("Tactique-roles",()=>{tacticalTab="Rôles";Navigate("Tactique");});tacticalTab="Composition";
            yield return QaScreen("Reglages",()=>Navigate("Réglages"));
            // Match : on avance au jour du match, comme le bouton « Jusqu'au match ».
            if(Career.life.nextFixture!=int.MaxValue)Career.life.day=Math.Max(Career.life.day,Career.life.nextFixture);
            yield return QaScreen("lobby",()=>Navigate("Match"));
            QaProbe.Context="match-start";RunDecision(()=>StartCareerMatch(false));yield return new WaitForSecondsRealtime(QaSettle);for(int i=0;i<4;i++)yield return null;
            if(arena==null||Career.match==null){QaProbe.Mark("ERROR","match not started");QaProbe.Mark("DONE","failed");yield break;}
            QaShot("prematch");QaProbe.Context="prematch";yield return new WaitForSecondsRealtime(3);for(int i=0;i<3;i++)yield return null;
            arena.SetNameDisplay(MatchNameDisplay.All);arena.SetLiveSpeed(QaProbe.IntValue("-qa-speed",5)); // x5 : le rendu logiciel de l'émulateur est trop lent pour avancer le match à x1
            if(presentationPending){CancelPresentation();StartPresentedMatch();}else{CloseModal();arena.Paused=false;}
            float started=Time.realtimeSinceStartup;bool profiling=QaProbe.IntValue("-qa-profiler",0)==1,profiled=false;int shots=0;
            QaProbe.Dynamic=()=>{var m=Career.match;if(arena==null||m==null)return "match";return (arena.GoalReplayActive?"match-replay":arena.Paused?"match-paused":"match")+":min"+(Mathf.FloorToInt(m.clock/m.SecondsPerMinute)/10*10).ToString("00");};
            if(profiling){Profiler.logFile=Path.Combine(Application.persistentDataPath,"qa-"+pass+".raw");Profiler.enableBinaryLog=true;Profiler.enabled=true;profiled=true;QaProbe.Mark("PROFILER","start "+Profiler.logFile);}
            while(Time.realtimeSinceStartup-started<matchSeconds&&Career.match!=null&&!Career.match.finished)
            {
                float t=Time.realtimeSinceStartup-started;
                if(profiled&&t>30){Profiler.enabled=false;Profiler.enableBinaryLog=false;profiled=false;QaProbe.Mark("PROFILER","stop");}
                if(shots<3&&t>8+shots*Mathf.Max(10,matchSeconds/4f)){QaShot("match-"+(++shots));}
                if(arena.Paused&&!arena.GoalReplayActive&&Career.match.halfTime){arena.Simulation.ResumeHalf();arena.Paused=false;}
                yield return null;
            }
            if(profiled){Profiler.enabled=false;Profiler.enableBinaryLog=false;}
            QaProbe.Dynamic=null;QaProbe.Context="match-options";MatchOptions();yield return new WaitForSecondsRealtime(QaSettle);for(int i=0;i<4;i++)yield return null;QaShot("match-options");CloseModal();
            QaProbe.Context="match-pause";arena.Paused=true;
            metrics.Report(pass);
            yield return ReportProblemRoutine(false); // bundle seul : TL_QA_REPORT
            QaProbe.Context="share";ReportProblem();QaProbe.Mark("DONE","ok"); // la feuille de partage met le jeu en pause : le script la capture après DONE
        }
    }
}
