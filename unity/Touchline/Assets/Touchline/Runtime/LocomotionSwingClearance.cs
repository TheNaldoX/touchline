using UnityEngine;

namespace Touchline
{
    // Presentation only : un pied qui balance à vitesse de course garde un dégagement au-dessus du gazon au lieu de raser l'herbe.
    // Le pied d'appui (immobile dans le repère du monde) et le pied haut ne sont pas touchés.
    public static class LocomotionSwingClearance
    {
        public const float MaxLiftMetres=.065f;  // m : dégagement ajouté à pleine vitesse de balancier
        public const float FullSpeed=4.5f;       // m/s : vitesse du pied dans le monde pour le dégagement complet
        public const float MinSpeed=1.5f;        // m/s : en dessous, pied d'appui ou pas lent : aucun ajout
        public const float FadeOutHeight=.20f;   // m : au-dessus, le pied est déjà dégagé
        // worldSpeed : vitesse horizontale du pied dans le monde (m/s) ; height : hauteur de la cheville au-dessus du gazon (m).
        public static float Lift(float worldSpeed,float height)
        {
            if(float.IsNaN(worldSpeed)||float.IsNaN(height))return 0;
            float speed=Mathf.SmoothStep(0,1,Mathf.InverseLerp(MinSpeed,FullSpeed,worldSpeed));
            float low=1-Mathf.InverseLerp(FadeOutHeight*.6f,FadeOutHeight,height);
            return MaxLiftMetres*speed*low;
        }
    }
}
