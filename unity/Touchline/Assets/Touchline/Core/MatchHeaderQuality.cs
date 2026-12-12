using System;

namespace Touchline.Core
{
    // Qualité d'une tête cadrée : dépend du centreur (précision de la livraison) et du duel aérien gagné, pas seulement de la tête du receveur.
    public sealed partial class MatchSimulation
    {
        public const float AerialFreeMargin=14f;          // points de duel : avance du vainqueur quand personne ne le conteste
        const float HeaderErrorScale=4f;                  // m : écart de livraison au-delà duquel la tête est très gênée
        const float HeaderDeliveryWeight=.35f;            // part de précision perdue pour une livraison à HeaderErrorScale (0-1)
        const float HeaderDuelWeight=.30f;                // part de précision perdue pour un duel gagné de justesse (0-1)
        const float HeaderDuelFullMargin=12f;             // points de duel au-delà desquels la tête est libre (0 de perte)
        public const float HeaderShotSpeedBase=12f;       // m/s : vitesse d'une tête cadrée sans compétence (une tête reprend la vitesse du centre, pas une frappe)
        public const float HeaderShotSpeedPerSkill=.07f;  // m/s par point de tête (0-100)

        // Facteur (0-1) de la probabilité de cadrer une tête : livraison précise (mètres d'erreur) et marge du duel aérien (points).
        public static float HeaderContactQuality(float deliveryError,float duelMargin)
        {
            float delivery=Mathx.Clamp(deliveryError/HeaderErrorScale,0,1);
            float duel=1-Mathx.Clamp(duelMargin/HeaderDuelFullMargin,0,1);
            return 1-HeaderDeliveryWeight*delivery-HeaderDuelWeight*duel;
        }
    
        // Un bon finisseur place sa frappe vers les angles (exposant bas), un mauvais la laisse près du gardien (exposant haut).
        public const float ShotSpreadExponentPoor=1.15f,ShotSpreadExponentElite=.65f; // exposant de la dispersion latérale à 35 et à 90 de finition
        public const float ShotFinishingDivisor=220f; // cadrage : finition / 220 (200 avant) ; un finisseur à 70 gagne 2,7 points, un joueur à 35 gagne 1,3
        public const float ShotComposureReference=40f,ShotComposureAccuracy=.12f,ShotComposurePressureRange=4f; // m : sous 4 m d'un adversaire, un joueur lucide (composure > 40) cadre mieux, un nerveux moins bien
        public static float ShotComposureAccuracyBonus(float composure,float nearestOpponent)=>(composure-ShotComposureReference)/100f*ShotComposureAccuracy*Mathx.Clamp((ShotComposurePressureRange-nearestOpponent)/ShotComposurePressureRange,0,1);
        // Coup franc direct : le mur dévie ou bloque une partie des frappes d'un tireur imprécis (précision de coup franc 0-100) ;
        // un bon tireur contourne le mur. Le gardien (réflexes 0-100) réduit la zone où le tireur peut viser.
        public const float FreeKickWallBlock=.32f,FreeKickKeeperReach=.30f,FreeKickSkillFloor=35f,FreeKickSkillSpan=55f,FreeKickKeeperReferenceReflexes=50f,FreeKickKeeperReflexSpan=40f;
        public static float FreeKickAccuracy(float baseAccuracy,float freeKickSkill)=>baseAccuracy*(1-FreeKickWallBlock*(1-Mathx.Clamp((freeKickSkill-FreeKickSkillFloor)/FreeKickSkillSpan,0,1)));
        public static float FreeKickPlacement(float freeKickSkill,float keeperReflexes)=>Mathx.Clamp((freeKickSkill-FreeKickSkillFloor)/FreeKickSkillSpan,0,1)*(1-FreeKickKeeperReach*Mathx.Clamp((keeperReflexes-FreeKickKeeperReferenceReflexes)/FreeKickKeeperReflexSpan,-1,1));
        public static float ShotSpreadExponentFor(float finishing)=>ShotSpreadExponentPoor+(ShotSpreadExponentElite-ShotSpreadExponentPoor)*Mathx.Clamp((finishing-35)/55,0,1);
    }
}
