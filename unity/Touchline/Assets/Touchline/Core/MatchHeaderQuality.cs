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
        public const float ShotFinishingDivisor=205f; // cadrage : finition / 205 (225 avant, qui compensait les ~0,15 but par match entrés sans tir, retirés)
        public const float ShotComposureReference=40f,ShotComposureAccuracy=.12f,ShotComposurePressureRange=4f; // m : sous 4 m d'un adversaire, un joueur lucide (composure > 40) cadre mieux, un nerveux moins bien
        public static float ShotComposureAccuracyBonus(float composure,float nearestOpponent)=>(composure-ShotComposureReference)/100f*ShotComposureAccuracy*Mathx.Clamp((ShotComposurePressureRange-nearestOpponent)/ShotComposurePressureRange,0,1);
        // Coup franc direct : le mur dévie ou bloque une partie des frappes d'un tireur imprécis (précision de coup franc 0-100) ;
        // un bon tireur contourne le mur. Le gardien (réflexes 0-100) réduit la zone où le tireur peut viser.
        public const float FreeKickWallBlock=.32f,FreeKickKeeperReach=.30f,FreeKickSkillFloor=35f,FreeKickSkillSpan=55f,FreeKickKeeperReferenceReflexes=50f,FreeKickKeeperReflexSpan=40f;
        public static float FreeKickAccuracy(float baseAccuracy,float freeKickSkill)=>baseAccuracy*(1-FreeKickWallBlock*(1-Mathx.Clamp((freeKickSkill-FreeKickSkillFloor)/FreeKickSkillSpan,0,1)));
        public static float FreeKickPlacement(float freeKickSkill,float keeperReflexes)=>Mathx.Clamp((freeKickSkill-FreeKickSkillFloor)/FreeKickSkillSpan,0,1)*(1-FreeKickKeeperReach*Mathx.Clamp((keeperReflexes-FreeKickKeeperReferenceReflexes)/FreeKickKeeperReflexSpan,-1,1));
        // Placement d'une frappe (hors coups de pied arrêtés) : l'écart de finition au pivot ne compte qu'en partie. À 1, les finisseurs
        // sous 68 marquaient 0,4 but par xG et ceux au-dessus de 84 1,14 : les grands écarts de niveau étaient amplifiés deux fois (occasions puis conversion).
        public const float ShotExecutionPivot=61f,ShotExecutionSensitivity=.2f; // finition moyenne des tireurs (0–99) ; part de l'écart au pivot conservée (0–1)
        public static float ShotExecutionSkill(float finishing)=>ShotExecutionPivot+(finishing-ShotExecutionPivot)*ShotExecutionSensitivity;
        // Même principe côté gardien (réflexes, plongeon, prise de balle face à une frappe) : à 1, les tirs au pied convertissaient 1,09 but par xG
        // contre un gardien sous 66 et 0,58 au-dessus de 84 ; les outsiders (0,66) butaient sur les gardiens des favoris (1,03), classes 6–10 et 10+ hors cible.
        public const float KeeperSavePivot=72f,KeeperSaveSensitivity=.5f; // note moyenne des gardiens titulaires de 1re division (0–99) ; part de l'écart conservée (0–1)
        public static float KeeperSaveSkill(float skill)=>KeeperSavePivot+(skill-KeeperSavePivot)*KeeperSaveSensitivity;
        // Temps de réaction du gardien (s) : 0,19 s à 75 de réflexes, 0,002 s par point (formule inchangée, regroupée ici), plancher 0,14 s (hypothèse du balayage de contact).
        public const float KeeperReactionReference=.19f,KeeperReactionReferenceReflexes=75f,KeeperReactionPerPoint=.002f,KeeperReactionFloor=.14f;
        public static float KeeperReactionTime(float reflexes)=>Math.Max(KeeperReactionFloor,KeeperReactionReference+(KeeperReactionReferenceReflexes-reflexes)*KeeperReactionPerPoint);
        // Gardien masqué : chaque joueur de champ dans le couloir de la frappe (à moins de ScreenCorridor m de sa ligne, à plus de ScreenMinDistance m
        // du tireur et devant le gardien) retarde sa réaction de ScreenDelayPerPlayer s, au plus ScreenMaxPlayers joueurs. Les frappes de 14–25 m marquaient 0,3–0,4 but par xG.
        public const float ScreenCorridor=1.5f,ScreenMinDistance=2f,ScreenDelayPerPlayer=.02f;public const int ScreenMaxPlayers=3;
        public static float KeeperScreenDelay(Point from,Point end,Point keeper,System.Collections.Generic.IEnumerable<Point> fieldPlayers)
        {
            var line=end-from;float length=line.Length;if(length<.01f)return 0;var unit=line.Normalized;
            float keeperAlong=(keeper.x-from.x)*unit.x+(keeper.z-from.z)*unit.z;int count=0;
            foreach(var q in fieldPlayers){float along=(q.x-from.x)*unit.x+(q.z-from.z)*unit.z;if(along<ScreenMinDistance||along>keeperAlong)continue;
                float lateral=Math.Abs((q.x-from.x)*unit.z-(q.z-from.z)*unit.x);if(lateral<ScreenCorridor)count++;}
            return Math.Min(count,ScreenMaxPlayers)*ScreenDelayPerPlayer;
        }
        // De loin, le tireur frappe en force plutôt qu'en placement : vitesse x1 jusqu'à DistantShotNear m, x(1 + DistantShotSpeedGain) à DistantShotFar m et au-delà.
        public const float DistantShotNear=14f,DistantShotFar=25f,DistantShotSpeedGain=.25f;
        public static float DistantShotSpeedFactor(float distance)=>1+DistantShotSpeedGain*Mathx.Clamp((distance-DistantShotNear)/(DistantShotFar-DistantShotNear),0,1);
        // Une frappe lointaine (flottante, plongeante) se lit plus tard : retard de réaction du gardien nul à DistantShotReadNear m, DistantShotReadDelay s à DistantShotFar m et au-delà.
        // L'effet est à seuil : sous ~0,08 s à 22 m, le gardien arrive encore sur presque toutes les frappes cadrées (0,4 but par xG).
        public const float DistantShotReadNear=15f,DistantShotReadDelay=.13f;
        public static float DistantShotReadDelayFor(float distance)=>DistantShotReadDelay*Mathx.Clamp((distance-DistantShotReadNear)/(DistantShotFar-DistantShotReadNear),0,1);
        public static float ShotSpreadExponentFor(float finishing)=>ShotSpreadExponentPoor+(ShotSpreadExponentElite-ShotSpreadExponentPoor)*Mathx.Clamp((finishing-35)/55,0,1);
    }
}
