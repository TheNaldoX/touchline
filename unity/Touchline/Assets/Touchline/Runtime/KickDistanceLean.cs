using UnityEngine;

namespace Touchline
{
    // Presentation only : le buste accompagne la frappe selon la distance de la livraison.
    // Passe courte : penché vers l'avant sur le ballon ; longue balle ou dégagement : buste qui se cabre pendant le geste.
    public static class KickDistanceLean
    {
        public const float ShortMetres=8f,LongMetres=30f; // m : en dessous, passe courte ; au-dessus, longue balle
        public const float ShortLeanDegrees=4f,LongLeanDegrees=-6f; // ° de tangage du buste (positif = vers l'avant)
        public const float GestureSeconds=.5f;            // s : durée de l'enveloppe autour du geste
        public static float Degrees(float distance,float elapsed)
        {
            if(float.IsNaN(distance)||float.IsNaN(elapsed)||elapsed<0||elapsed>GestureSeconds)return 0;
            float peak=Mathf.Lerp(ShortLeanDegrees,LongLeanDegrees,Mathf.InverseLerp(ShortMetres,LongMetres,distance));
            return peak*Mathf.Sin(Mathf.PI*elapsed/GestureSeconds);
        }
    }
}
