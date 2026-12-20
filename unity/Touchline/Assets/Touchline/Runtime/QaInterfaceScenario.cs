using System;
using System.Collections;
using System.Linq;
using Touchline.Core;

namespace Touchline
{
    // Parcours QA « refonte » (-qa-scenario=ui, branche qa/refonte…) : accueil, menu complet, écrans refaits.
    // Trois matchs sont simulés avant les captures pour que l'accueil montre des résultats et un classement.
    public sealed partial class TouchlineApp
    {
        const int QaInterfaceMatches=3; // matchs joués (sans 3D) avant les captures, comme le saut au jour du match du parcours club
        IEnumerator QaInterfaceRoutine(QaMetrics metrics,string pass)
        {
            string failure=null;
            try{var targets=Database.players.Where(p=>p.team!=Career.club&&Database.clubs.Any(c=>c.id==p.team&&c.playable)).OrderByDescending(p=>p.value).Take(4).ToList();
                foreach(var t in targets)if(!Career.shortlist.Contains(t.id))Career.ToggleShortlist(t.id);
                for(int i=0;i<QaInterfaceMatches&&Career.life.nextFixture!=int.MaxValue;i++){Career.life.day=Math.Max(Career.life.day,Career.life.nextFixture);DelegateQaFixture();Career.AdvanceDay(Database);}}
            catch(Exception e){failure=FriendlyError(e);QaProbe.Mark("ERROR","préparation "+e.Message);}
            // Bandeaux de décision masqués : ils couvriraient la moitié des captures d'écrans (la messagerie garde les dossiers).
            foreach(var m in Career.life.messages)dismissedNotifications.Add(m.id);
            yield return QaScreen("ui-accueil",()=>Navigate("Club"));
            yield return QaScreen("ui-plus",MoreMenu);yield return new UnityEngine.WaitForSecondsRealtime(QaSettle);CloseModal();
            yield return QaScreen("ui-effectif",()=>Navigate("Effectif"));
            // La capture adb arrive après la marque SHOT : les fenêtres restent ouvertes QaSettle secondes de plus.
            var star=Database.Squad(Career.club).Where(p=>!p.Goalkeeper).OrderByDescending(p=>p.rating).FirstOrDefault();
            if(star!=null){yield return QaScreen("ui-fiche",()=>PlayerProfile(star.id));yield return new UnityEngine.WaitForSecondsRealtime(QaSettle);CloseModal();}
            yield return QaScreen("ui-tactique",()=>{tacticalTab="Composition";Navigate("Tactique");});
            yield return QaScreen("ui-recrutement",()=>{recruitmentTab="Suivis";Navigate("Recrutement");});
            yield return QaScreen("ui-recrutement-marche",()=>{recruitmentTab="Marché";Navigate("Recrutement");});
            yield return QaScreen("ui-finances",()=>{financeTab="Budget";Navigate("Finances");});
            yield return QaScreen("ui-finances-compta",()=>{financeTab="Comptabilité";Navigate("Finances");});
            yield return QaScreen("ui-tactique-adjoint",()=>{tacticalTab="Adjoint";Navigate("Tactique");});
            yield return QaScreen("ui-calendrier",()=>Navigate("Calendrier"));
            yield return QaScreen("ui-messages",()=>Navigate("Messages"));
            metrics.Report(pass);
            QaProbe.Mark("DONE",failure==null?"ok":"failed");
        }
        // Match du jour simulé par le moteur, sans arène 3D, pour faire avancer le calendrier pendant la QA.
        void DelegateQaFixture()
        {
            var f=Career.NextFixture();if(f==null||f.day>Career.life.day)return;
            Career.PrepareLineup(Database);var sim=MatchSimulation.Create(Database,Career,f.home==Career.club?f.away:f.home);Career.match=sim.State;Career.world.activeFixture=f.id;Career.ApplyMatchContext(sim);
            for(int guard=0;!sim.State.finished&&guard<QaMatchSteps;guard++){if(sim.State.halfTime)sim.ResumeHalf();sim.Advance(QaMatchSlice);}
            Career.RecordMatch(Database);Career.match=null;
        }
        const int QaMatchSteps=2000;const float QaMatchSlice=30; // tranches de 30 s de jeu, garde-fou contre une boucle infinie
    }
}
