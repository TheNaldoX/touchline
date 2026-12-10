using System;

namespace Touchline.Core
{
    // Transition offensive : après une perte de balle face à un adversaire engagé (CounterOn), le porteur attaque l'espace
    // tout de suite (conduite ou passe vers l'avant) et frappe plus tôt s'il est lancé, au lieu de temporiser.
    public sealed partial class MatchSimulation
    {
        const float TransitionCarrySpace=6f;        // espace libre (m) autour de la cible de conduite à partir duquel le porteur attaque l'espace
        const float TransitionCarryBonus=5f;        // points de score de conduite ajoutés quand l'espace est ouvert (contre-attaque)
        const float TransitionThroughBonus=2f;      // points de score ajoutés à une passe en profondeur pendant une contre-attaque
        const float TransitionShootDistance=30f;    // distance maximale au but (m) pour frapper en contre-attaque, lancé et angle ouvert
        const float TransitionShotMinOpening=.15f;   // angle de tir minimal (rad) pour frapper en contre-attaque
        const float TransitionShotMinSpace=.9f;    // espace minimal autour du tireur (m) pour frapper en contre-attaque
        const float TransitionShotPassMargin=.95f;  // le tir est choisi si sa chance vaut ce multiple de celle de la meilleure passe
        const float TransitionDecisionScale=.6f;    // facteur sur le délai entre deux décisions du porteur en contre-attaque (jeu plus vif)
        const float TransitionForwardWeight=.45f;   // poids du gain vers l'avant d'une passe pendant une contre-attaque (0,22 auparavant)
        const float TransitionCarrySpeed=1.1f;      // facteur de vitesse du porteur qui conduit en contre-attaque (balle au pied dans l'espace)
        const float TransitionPreferredExtra=14f;   // m : longueur de passe préférée en plus pendant une contre-attaque (on joue long vers l'espace)
        const float TransitionLongForward=12f;      // gain vers l'avant (m) à partir duquel une passe de contre-attaque est valorisée
        const float TransitionLongForwardBonus=6f;  // points de score d'une passe longue vers l'avant en contre-attaque (pondérés par la sécurité)
        const float TransitionRecoverySpeed=.88f;   // facteur de vitesse des défenseurs dépassés qui rentrent (replis à contre-pied, appuis perdus)
        const float TransitionRecoveryWindow=6f;    // s après la récupération pendant lesquelles le repli est ralenti
        const float TransitionRecoveryPaceSlope=.003f; // variation du facteur de repli par point de vitesse de pointe d'écart (défenseur - porteur)
        const float TransitionRecoveryMin=.78f,TransitionRecoveryMax=.97f; // bornes du facteur de repli
        const float TransitionRunnerSpace=5f;       // espace libre (m) autour d'un partenaire lancé pour que la passe vers lui soit valorisée
        const float TransitionRunnerBonus=3f;       // points de score d'une passe vers un partenaire lancé dans l'espace en contre-attaque
        const float TransitionCommitSlow=.15f;      // ralentissement du repli par unité d'engagement offensif (0-1) de l'équipe qui a perdu le ballon
        const float TransitionRunSpeed=1.05f;       // facteur de vitesse des coéquipiers qui s'élancent en contre-attaque

        const int TransitionPassedMin=6;            // adversaires de champ dépassés par le ballon pour qu'une récupération lance une contre-attaque, quelle que soit la mentalité
        const float TransitionMaxBallX=35f;         // abscisse maximale du ballon récupéré (m, repère du vainqueur) : plus loin, on est déjà dans le dernier tiers
        const float TransitionPassedMargin=2f;      // m : un adversaire est dépassé s'il est au moins à cette distance derrière le ballon

        // Le ballon vient d'être récupéré par p face à un bloc dépassé : au moins TransitionPassedMin adversaires de champ sont derrière le ballon.
        bool OutnumberedDefence(Actor p)
        {
            int dir=Direction(p.side);float bx=State.ball.position.x*dir;if(bx>TransitionMaxBallX)return false;
            int passed=0;foreach(var a in State.actors)if(!a.sentOff&&a.side!=p.side&&a.slot>0&&a.position.x*dir<bx-TransitionPassedMargin)passed++;
            return passed>=TransitionPassedMin;
        }

        // Repli d'un défenseur dépassé : plus lent que le porteur s'il est moins rapide, au mieux presque à sa vitesse s'il est plus rapide.
        float TransitionRecoveryFactor(Actor defender,Actor carrier)
        {
            float gap=carrier==null?0:Skill(defender,"sprintSpeed")-Skill(carrier,"sprintSpeed");
            return Mathx.Clamp(TransitionRecoverySpeed+gap*TransitionRecoveryPaceSlope-TransitionCommitSlow*Math.Max(0,MentalityCommit(Tactic(defender.side))),TransitionRecoveryMin,TransitionRecoveryMax);
        }

        // Contre-attaque en cours pour l'équipe de p : ballon récupéré il y a moins de 5 s face à un adversaire engagé.
        bool TransitionAttack(Actor p)=>p.slot>0&&CounterOn(p.side)&&State.clock-State.turnoverAt<5;
    }
}
