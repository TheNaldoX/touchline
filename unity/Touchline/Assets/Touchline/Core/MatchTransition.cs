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
        const float TransitionShootDistance=30f;    // distance de frappe en contre-attaque (m) d'un joueur au sang-froid moyen (68), lancé et angle ouvert
        const float TransitionShootPerComposure=.15f, TransitionShootMin=20f, TransitionShootMax=32f; // m par point de sang-froid au-dessus de 68, bornes
        const float TransitionShotMinOpening=.15f;   // angle de tir minimal (rad) pour frapper en contre-attaque
        const float TransitionShotMinSpace=.9f;    // espace minimal autour du tireur (m) pour frapper en contre-attaque
        const float TransitionShotPassMargin=.95f;  // le tir est choisi si sa chance vaut ce multiple de celle de la meilleure passe
        const float TransitionDecisionScale=.6f;    // facteur sur le délai entre deux décisions du porteur en contre-attaque (jeu plus vif)
        const float TransitionDecisionPerVision=.004f; // s par point de vision manquant : le meneur lucide enchaîne plus vite
        const float TransitionForwardWeight=.38f;   // poids du gain vers l'avant d'une passe pendant une contre-attaque (0,22 auparavant)
        const float TransitionCarrySpeedBase=1.04f;  // facteur de vitesse du porteur de niveau moyen (vitesse de pointe et dribble à 65) qui conduit en contre-attaque
        const float TransitionCarrySpeedSlope=.003f, TransitionCarrySpeedMin=.97f, TransitionCarrySpeedMax=1.15f; // pente par point de (vitesse + dribble)/2 au-dessus de 70, bornes
        const float TransitionPreferredExtra=11f;   // m : longueur de passe préférée en plus pendant une contre-attaque (on joue long vers l'espace)
        const float TransitionLongForward=12f;      // gain vers l'avant (m) à partir duquel une passe de contre-attaque est valorisée
        const float TransitionLongForwardBonus=4f;  // points de score d'une passe longue vers l'avant en contre-attaque (pondérés par la sécurité)
        const float TransitionRecoverySpeed=.9f;   // facteur de vitesse des défenseurs dépassés qui rentrent (replis à contre-pied, appuis perdus)
        const float TransitionRecoveryWindow=6f;    // s après la récupération pendant lesquelles le repli est ralenti
        const float TransitionRecoveryPaceSlope=.003f; // variation du facteur de repli par point de vitesse de pointe d'écart (défenseur - porteur)
        const float TransitionRecoveryMin=.78f,TransitionRecoveryMax=.97f; // bornes du facteur de repli
        const float TransitionRunnerSpace=5f;       // espace libre (m) autour d'un partenaire lancé pour que la passe vers lui soit valorisée
        const float TransitionRunnerBonus=2f;       // points de score d'une passe vers un partenaire lancé dans l'espace en contre-attaque
        const float TransitionCommitSlow=.3f;      // ralentissement du repli par unité d'engagement offensif (0-1) de l'équipe qui a perdu le ballon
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
            float gap=carrier==null?0:(Skill(defender,"sprintSpeed")+Skill(defender,"defensiveAwareness"))*.5f-(Skill(carrier,"sprintSpeed")+Skill(carrier,"dribbling"))*.5f;
            return Mathx.Clamp(TransitionRecoverySpeed+gap*TransitionRecoveryPaceSlope-TransitionCommitSlow*Math.Max(0,MentalityCommit(Tactic(defender.side))),TransitionRecoveryMin,TransitionRecoveryMax);
        }

        // Vitesse du porteur en contre-attaque : vitesse de pointe et dribble.
        float TransitionCarrySpeed(Actor p)=>Mathx.Clamp(TransitionCarrySpeedBase+((Skill(p,"sprintSpeed")+Skill(p,"dribbling"))*.5f-70)*TransitionCarrySpeedSlope,TransitionCarrySpeedMin,TransitionCarrySpeedMax);

        // Distance de frappe en contre-attaque : le sang-froid permet de frapper avant d'être fermé.
        float TransitionShotReach(Actor p)=>Mathx.Clamp(TransitionShootDistance+(Skill(p,"composure")-68)*TransitionShootPerComposure,TransitionShootMin,TransitionShootMax);

        // Lecture du jeu du porteur (vision) : amplifie les passes de contre-attaque (0,6 à 1,4 fois).
        float TransitionVisionFactor(Actor p)=>Mathx.Clamp(Skill(p,"vision")/75f,.6f,1.4f);

        const float TransitionCommitBoost=1.5f;     // gain des passes de contre-attaque par unité d'engagement offensif (0-1) de l'adversaire : un bloc très engagé laisse de vraies occasions

        // Multiplicateur des bonus de passe de contre-attaque selon l'engagement de l'adversaire.
        float TransitionCommitFactor(Actor p)=>1+Math.Max(0,MentalityCommit(Tactic(1-p.side)))*TransitionCommitBoost;

        // Contre-attaque en cours pour l'équipe de p : ballon récupéré il y a moins de 5 s face à un adversaire engagé.
        bool TransitionAttack(Actor p)=>p.slot>0&&CounterOn(p.side)&&State.clock-State.turnoverAt<5;
    }
}
