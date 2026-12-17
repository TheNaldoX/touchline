using UnityEngine;

namespace Touchline
{
    // Presentation only : le buste accompagne un contrôle du pied (se penche sur le ballon) et un duel debout (épaule vers l'adversaire).
    public static class ContactLean
    {
        public const float FootControlDegrees=4f,StandingDuelDegrees=7f; // ° de tangage maximal du buste (positif = vers l'avant)
        // progress : 0 au début du geste, 1 à sa fin ; enveloppe douce nulle aux deux bouts.
        public static float Envelope(float progress)=>float.IsNaN(progress)?0:Mathf.Sin(Mathf.PI*Mathf.Clamp01(progress));
        public static float FootControl(float progress)=>FootControlDegrees*Envelope(progress);
        public static float StandingDuel(float progress)=>StandingDuelDegrees*Envelope(progress);
    }
}
