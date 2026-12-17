using UnityEngine;

namespace Touchline
{
    // Presentation only : relance du gardien (lancer à la main ou passe au sol). Le buste se charge en arrière avant le lâcher
    // puis accompagne vers l'avant ; l'amplitude suit la distance visée (un lancer long arme plus qu'une passe courte).
    public static class KeeperDistributionLean
    {
        public const float MinDegrees=3f,MaxDegrees=9f;   // ° d'amplitude pour une relance courte / longue
        public const float ShortMetres=10f,LongMetres=40f; // m : bornes de la distance visée
        // progress : 0 au début du geste, 1 à sa fin ; contactAt : fraction du geste au lâcher du ballon.
        public static float Degrees(float distance,float progress,float contactAt)
        {
            if(float.IsNaN(distance)||float.IsNaN(progress)||float.IsNaN(contactAt)||progress<0||progress>1)return 0;
            contactAt=Mathf.Clamp(contactAt,.1f,.9f);
            float amplitude=Mathf.Lerp(MinDegrees,MaxDegrees,Mathf.InverseLerp(ShortMetres,LongMetres,distance));
            // armé : jusqu'au lâcher, buste en arrière (négatif) ; ensuite, retour puis suivi vers l'avant.
            if(progress<contactAt)return -amplitude*Mathf.Sin(Mathf.PI*.5f*progress/contactAt);
            float after=(progress-contactAt)/(1-contactAt);
            return Mathf.Lerp(-amplitude,amplitude*.6f,Mathf.SmoothStep(0,1,Mathf.Min(1,after*2)))*(1-Mathf.SmoothStep(0,1,Mathf.Max(0,after-.5f)*2));
        }
    }
}
