using UnityEngine;

namespace Touchline
{
    // Presentation only : extension du buste du gardien pendant un plongeon. Le tronc s'incurve latéralement vers le ballon
    // (allonge la portée des mains) puis revient à la réception, pour amortir la prise. Aucune position de contact n'est modifiée.
    public static class KeeperDiveStretch
    {
        public const float StretchDegrees=9f;   // ° d'incurvation latérale maximale du tronc
        public const float StretchPeak=.38f;    // fraction du plongeon où l'extension est maximale (avant la prise)
        public const float CushionDegrees=-3f;  // ° de flexion du tronc vers l'avant à la réception (amorti)
        public const float CushionFrom=.55f;    // fraction du plongeon où débute la réception
        // progress : 0 au début du plongeon, 1 à sa fin. Retourne (incurvation latérale, flexion avant) en degrés.
        public static Vector2 Degrees(float progress)
        {
            if(float.IsNaN(progress)||progress<=0||progress>=1)return Vector2.zero;
            float up=Mathf.SmoothStep(0,1,progress/StretchPeak);
            float down=1-Mathf.SmoothStep(0,1,(progress-StretchPeak)/(1-StretchPeak));
            float stretch=StretchDegrees*(progress<StretchPeak?up:down);
            float cushion=CushionDegrees*Mathf.Sin(Mathf.PI*Mathf.Clamp01((progress-CushionFrom)/(1-CushionFrom)));
            return new Vector2(stretch,cushion);
        }
    }
}
