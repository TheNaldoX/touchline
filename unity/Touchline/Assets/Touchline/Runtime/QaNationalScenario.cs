using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using Touchline.Core;

namespace Touchline
{
    // Parcours QA « sélection » (-qa-scenario=national, branche qa/selection…) : nomination, liste de 23, onze et consignes,
    // match de sélection complet dans l'arène 3D, puis résultat, Elo et calendrier. Les écrans sont appelés directement, comme QaAutoplay.
    public sealed partial class TouchlineApp
    {
        const string QaNation="France";
        const float QaLiveSeconds=12; // secondes réelles de jeu affiché à chaque étape (coup d'envoi, reprise, fin de match)
        // Avance la simulation sans affichage jusqu'à la minute visée (tranches de 30 s de jeu, une image toutes les 5 tranches).
        IEnumerator QaAdvanceTo(float minute)
        {
            var live=arena.Simulation;float target=minute*live.State.SecondsPerMinute;int steps=0;
            while(live.State.clock<target&&!live.State.finished&&!live.State.halfTime&&steps++<600){live.Advance(Mathf.Min(30,target-live.State.clock));if(steps%5==0)yield return null;}
        }
        IEnumerator QaLive(float seconds){float t=Time.realtimeSinceStartup;while(Time.realtimeSinceStartup-t<seconds&&Career.match!=null&&!Career.match.finished)yield return null;}
        IEnumerator QaSettleShot(string label){yield return new WaitForSecondsRealtime(QaSettle);for(int i=0;i<4;i++)yield return null;QaShot(label);}
        IEnumerator QaNationalRoutine(QaMetrics metrics,string pass)
        {
            string Fail(string why){QaProbe.Mark("ERROR",why);return why;}
            string failure=null;var c=Career;
            QaProbe.Context="national-appoint";
            try{c.NationalDayForTests(Database);c.AppointNationalManager(Database,QaNation);}catch(Exception e){failure=Fail("nomination : "+e.Message);}
            if(failure==null&&!c.ManagesNation)failure=Fail("nomination sans effet");
            if(failure!=null){QaProbe.Mark("DONE","failed");yield break;}
            yield return QaScreen("sel-poste",()=>{nationalTab="Poste";Navigate("Sélection");});
            yield return QaScreen("sel-liste",()=>{nationalTab="Liste";Navigate("Sélection");});
            try{c.SetNationalSquad(Database,c.NationalSquadIds(Database));}catch(Exception e){failure=Fail("liste : "+e.Message);}
            // Jour du match : comme le calendrier y mènerait après les matchs de club (sautés ici).
            var fixture=c.NextNationalFixture();if(fixture==null){Fail("aucun match de sélection au calendrier");QaProbe.Mark("DONE","failed");yield break;}
            int clubFixture=c.life.nextFixture;c.life.day=Math.Max(c.life.day,fixture.day);c.life.nextFixture=int.MaxValue;c.NationalDayForTests(Database);
            if(c.PendingNationalFixture()!=fixture){Fail("le match du jour n'est pas le prochain match de sélection");QaProbe.Mark("DONE","failed");yield break;}
            float eloBefore=c.Elo(QaNation);int rankBefore=c.NationalRank(QaNation);string opponent=fixture.home==QaNation?fixture.away:fixture.home;float eloOpponent=c.Elo(opponent);
            QaProbe.Mark("NATIONAL","fixture="+fixture.id+" "+fixture.home+"-"+fixture.away+" comp="+fixture.comp+" elo="+eloBefore.ToString("0")+" rank="+rankBefore+" opponent_elo="+eloOpponent.ToString("0"));
            yield return QaScreen("sel-bureau",()=>Navigate("Bureau"));
            yield return QaScreen("sel-calendrier-avant",()=>{nationalTab="Calendrier";Navigate("Sélection");});
            yield return QaScreen("sel-tactique",()=>{tacticNational=true;Navigate("Tactique");});
            if(!c.InNationalContext)failure=Fail("Tactique : contexte national inactif");
            tacticNational=false;nationalTab="Calendrier";Navigate("Sélection");

            QaProbe.Context="national-match-start";
            using(QaProbe.Stage("national.arena")){PlayNationalArena();float loadStart=Time.realtimeSinceStartup;while((matchLoading||arena==null)&&Time.realtimeSinceStartup-loadStart<180)yield return null;}
            if(arena==null||c.match==null||c.match.homeSquad.Count==0){Fail("arène du match de sélection absente");QaProbe.Mark("DONE","failed");yield break;}
            if(page!="Match")failure=Fail("page après lancement : "+page);
            yield return QaSettleShot("sel-match-avant");
            arena.SetNameDisplay(MatchNameDisplay.All);arena.SetLiveSpeed(QaProbe.IntValue("-qa-speed",5));CloseModal();arena.Paused=false;
            QaProbe.Dynamic=()=>{var m=Career.match;if(arena==null||m==null)return "national-match";return "national-match:min"+(Mathf.FloorToInt(m.clock/m.SecondsPerMinute)/10*10).ToString("00");};
            yield return QaLive(QaLiveSeconds);QaShot("sel-match-direct");
            QaProbe.Context="national-seek";yield return QaAdvanceTo(46);
            if(c.match.halfTime){yield return QaSettleShot("sel-mi-temps");arena.Simulation.ResumeHalf();}
            arena.Paused=false;yield return QaLive(QaLiveSeconds);QaShot("sel-seconde-periode");
            yield return QaAdvanceTo(88);arena.Paused=false;
            float endStart=Time.realtimeSinceStartup;
            while(c.match!=null&&!c.match.finished&&Time.realtimeSinceStartup-endStart<240){if(arena.Paused&&!arena.GoalReplayActive)arena.Paused=false;yield return null;}
            if(c.match!=null&&!c.match.finished){QaProbe.Mark("NATIONAL","fin forcée hors affichage");while(!c.match.finished)arena.Simulation.Advance(30);}
            QaProbe.Dynamic=null;
            if(c.match==null){Fail("match perdu avant la fin");QaProbe.Mark("DONE","failed");yield break;}
            var state=c.match;QaProbe.Mark("NATIONAL","full-time "+state.home+" "+state.score[0]+"-"+state.score[1]+" "+state.away+" recorded="+c.life.recordedMatch);
            yield return QaSettleShot("sel-fin-de-match");
            yield return QaScreen("sel-analyse",()=>MatchAnalysis());CloseModal();

            // Retour : bouton de fin de match (même action que « Retour … » sous le score).
            QaProbe.Context="national-after";
            using(QaProbe.Stage("national.leave"))LeaveFinishedMatch();
            yield return new WaitForSecondsRealtime(6); // les captures de fin de match (arène) retardent la file adb : sans attente, l'image suivante est prise trop tard
            yield return QaSettleShot("sel-resultat");
            float eloAfter=c.Elo(QaNation);
            QaProbe.Mark("NATIONAL","after played="+fixture.played+" via_engine="+fixture.viaEngine+" score="+fixture.hg+"-"+fixture.ag+" elo="+eloBefore.ToString("0.0")+"->"+eloAfter.ToString("0.0")+" rank="+rankBefore+"->"+c.NationalRank(QaNation)+" pending="+(c.PendingNationalFixture()?.id??"none")+" next="+(c.NextNationalFixture()?.id??"none")+" page="+page+" match="+(c.match==null?"closed":"open"));
            if(!fixture.played)failure=Fail("match non enregistré au calendrier");
            if(Mathf.Approximately(eloBefore,eloAfter)&&!(fixture.comp=="FR"&&fixture.hg==fixture.ag&&Mathf.Approximately(eloBefore,eloOpponent)))failure=Fail("Elo inchangé");
            if(c.match!=null)failure=Fail("match resté ouvert après le retour");
            if(page!="Sélection")failure=Fail("retour vers "+page+" au lieu de Sélection");
            yield return QaScreen("sel-classements",()=>{nationalTab="Classements";Navigate("Sélection");});
            yield return QaScreen("sel-actualites",()=>{nationalTab="Actualités";Navigate("Sélection");});
            yield return QaScreen("sel-messages",()=>Navigate("Messages"));
            c.life.nextFixture=clubFixture;
            metrics.Report(pass);
            QaProbe.Mark("DONE",failure==null?"ok":"failed");
        }
    }
}
