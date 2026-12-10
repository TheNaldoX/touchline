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
        const float TransitionShootDistance=26f;    // distance maximale au but (m) pour frapper en contre-attaque, lancé et angle ouvert
        const float TransitionShotMinOpening=.2f;   // angle de tir minimal (rad) pour frapper en contre-attaque
        const float TransitionShotMinSpace=2.2f;    // espace minimal autour du tireur (m) pour frapper en contre-attaque
        const float TransitionShotPassMargin=.95f;  // le tir est choisi si sa chance vaut ce multiple de celle de la meilleure passe
        const float TransitionDecisionScale=.7f;    // facteur sur le délai entre deux décisions du porteur en contre-attaque (jeu plus vif)
        const float TransitionForwardWeight=.45f;   // poids du gain vers l'avant d'une passe pendant une contre-attaque (0,22 auparavant)
        const float TransitionCarrySpeed=1.1f;      // facteur de vitesse du porteur qui conduit en contre-attaque (balle au pied dans l'espace)
        const float TransitionPreferredExtra=10f;   // m : longueur de passe préférée en plus pendant une contre-attaque (on joue long vers l'espace)
        const float TransitionLongForward=12f;      // gain vers l'avant (m) à partir duquel une passe de contre-attaque est valorisée
        const float TransitionLongForwardBonus=4f;  // points de score d'une passe longue vers l'avant en contre-attaque (pondérés par la sécurité)
        const float TransitionRunSpeed=1.05f;       // facteur de vitesse des coéquipiers qui s'élancent en contre-attaque

        // Contre-attaque en cours pour l'équipe de p : ballon récupéré il y a moins de 5 s face à un adversaire engagé.
        bool TransitionAttack(Actor p)=>p.slot>0&&CounterOn(p.side)&&State.clock-State.turnoverAt<5;
    }
}
