using UnityEngine;

namespace Touchline
{
    // Presentation only : variété individuelle de posture (même clip, silhouettes différentes). Déterministe selon l'identité du joueur.
    public static class PlayerVariety
    {
        public const float PostureRangeDegrees=2.5f;   // ° : écart maximal de tangage du buste de course, de part et d'autre
        public const float SideRangeDegrees=1.5f;      // ° : écart maximal de roulis du buste (épaules légèrement penchées)
        static float Unit(int identity,int salt)
        {
            uint h=unchecked((uint)identity*2654435761u+(uint)salt*40503u);h^=h>>15;h=unchecked(h*2246822519u);h^=h>>13;
            return (h&0xFFFF)/65535f*2-1;              // -1..1, uniforme
        }
        public static float PostureDegrees(int identity)=>PostureRangeDegrees*Unit(identity,1);
        public static float SideDegrees(int identity)=>SideRangeDegrees*Unit(identity,2);
    }
}
