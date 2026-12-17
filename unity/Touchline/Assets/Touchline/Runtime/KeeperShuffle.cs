using UnityEngine;

namespace Touchline
{
    // Presentation only : pas chassés du gardien. Le buste penche dans le sens du déplacement latéral et les pieds s'écartent
    // légèrement (base large), sans modifier la position ni la vitesse du moteur.
    public static class KeeperShuffle
    {
        public const float MaxRollDegrees=6f;    // ° : roulis du buste à pleine vitesse latérale
        public const float FullLateralSpeed=2.2f; // m/s : vitesse latérale pour l'effet complet
        public const float MaxWiden=.04f;        // m : écart ajouté de chaque pied
        static float Weight(float lateralSpeed)=>Mathf.Clamp(lateralSpeed/FullLateralSpeed,-1,1);
        // lateralSpeed : vitesse dans le repère du gardien (positif = vers sa gauche, axe x local).
        public static float RollDegrees(float lateralSpeed)=>float.IsNaN(lateralSpeed)?0:MaxRollDegrees*Weight(lateralSpeed);
        public static float Widen(float lateralSpeed)=>float.IsNaN(lateralSpeed)?0:MaxWiden*Mathf.Abs(Weight(lateralSpeed));
    }
}
