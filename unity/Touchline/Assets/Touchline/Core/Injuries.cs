using System;
using System.Linq;

namespace Touchline.Core
{
    // Rechutes : un joueur de retour de blessure a plus de risque de se blesser de nouveau, surtout du meme type, pendant une fenetre propre au type.
    public partial class Career
    {
        public const int RelapseWindowLigament=45,RelapseWindowMuscle=28,RelapseWindowBruise=7;   // jours apres la reprise
        public const float RelapseExtraLigament=1f,RelapseExtraMuscle=1.5f,RelapseExtraBruise=.5f; // surrisque maximal (x1 + extra) le jour de la reprise
        public const float RelapseSameTypeChance=.6f,RelapseDurationFactor=1.3f;                  // meme type de blessure ; duree d'une rechute
        public const float AiRelapseWeeklyBase=.05f;                                             // risque hebdomadaire de rechute d'un joueur IA (x surrisque)

        public static int RelapseWindow(string type)=>type=="ligament"?RelapseWindowLigament:type=="muscle"?RelapseWindowMuscle:type=="bruise"?RelapseWindowBruise:0;
        static float RelapseExtra(string type)=>type=="ligament"?RelapseExtraLigament:type=="muscle"?RelapseExtraMuscle:RelapseExtraBruise;
        // Surrisque (1 = aucun) a `daysSince` jours de la reprise.
        public static float RelapseMultiplier(string type,int daysSince){int w=RelapseWindow(type);return w<=0||daysSince>=w||daysSince<0?1f:1f+RelapseExtra(type)*(1f-daysSince/(float)w);}

        MedicalCase LastClosedInjury(string id)=>life.medical.LastOrDefault(c=>c.player==id&&c.closed>=0&&!string.IsNullOrEmpty(c.type));
        public float RelapseFactor(string id){var c=LastClosedInjury(id);return c==null?1f:RelapseMultiplier(c.type,life.day-c.closed);}
        MedicalCase RecentInjuryOfType(string id,string type){var c=LastClosedInjury(id);return c!=null&&c.type==type&&life.day-c.closed<RelapseWindow(type)?c:null;}
        // Le type de la nouvelle blessure : souvent celui de la precedente pendant la fenetre.
        string RollInjuryType(string id,string fallback){var c=LastClosedInjury(id);return c!=null&&life.day-c.closed<RelapseWindow(c.type)&&Roll()<RelapseSameTypeChance?c.type:fallback;}
    }
}
