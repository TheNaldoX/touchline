using System;

namespace Touchline.Core
{
    // Loi de déplacement (voir docs/MATCH_NATUREL.md, lot 4).
    // Avant : vitesse voulue = min(2 x distance, vitesse max), rejointe à l'accélération maximale du joueur, quoi qu'il fasse. Un
    // marqueur à 30 m du ballon corrigeait sa place comme s'il disputait le ballon : 15 % des pas à plus de 3 m/s2 (1,6 % en réel).
    // Désormais, pour un joueur qui court librement (action « run » ou « idle », jeu en cours) :
    // 1. accélération selon l'urgence : pleine pour qui dispute le ballon ; pour les autres elle dépend de l'enjeu (distance au
    //    ballon ou au point de chute de la passe), de MotionCalmAccel sans enjeu au plafond de sa famille d'intention avec enjeu ;
    // 2. freinage progressif : sans enjeu, l'allure d'approche est celle qui permet de s'arrêter sur la destination à MotionBrake ;
    // 3. porteur : son point de conduite est un repère de direction, il ne freine plus en l'approchant, et il accélère moins fort
    //    balle au pied qu'un joueur libre (c'est aussi ce qui rééquilibre le duel avec des défenseurs moins vifs).
    // Les plafonds sont sous 3 m/s2, seuil d'un à-coup visible. Presseur, temporisateur, receveur, ballon libre, suivi d'un coureur,
    // gardien et défense de sa surface près du ballon gardent l'accélération entière : plafonnés, ils ne défendaient plus
    // (4 à 4,9 buts par match).
    public sealed partial class MatchSimulation
    {
        public static bool MotionLaw=true;
        public static float MotionBrake=2.5f;        // m/s2 : freinage confortable d'une arrivée sans enjeu (0 = arrivée historique partout)
        public static float MotionGain=2f;           // 1/s : allure d'approche = gain x distance (arrivée franche, historique)
        public static float MotionCalmAccel=2.4f;    // m/s2 : accélération d'un déplacement sans enjeu
        public static float MotionStakeNear=6f;      // m : ballon (ou point de chute de la passe) à cette distance ou moins = enjeu entier
        public static float MotionStakeFar=14f;      // m : au-delà, aucun enjeu
        public static float MotionPressUrgency=.5f;  // urgence minimale (0-1) du pressing, de la couverture et du porteur
        public static float MotionRunUrgency=.6f;    // urgence minimale des appels (profondeur, contre, poteaux, débordement)
        public static float MotionOffBallAccel=2.9f; // m/s2 : plafond, enjeu entier, d'un joueur sans rôle sur le ballon (marquage, forme, soutien, repli, appels)
        public static float MotionCoverAccel=2.9f;   // m/s2 : plafond du couvreur
        public static float MotionCarryAccel=2.9f;   // m/s2 : plafond du porteur
        public static float MotionCarryCruise=3f;    // m/s : allure minimale gardée par le porteur à l'approche de son point de conduite (0 = il freine dessus)
        public static float MotionCarryStop=.5f;     // m : sous cette distance du point de conduite, le porteur s'arrête
        public static float MotionBoxDepth=30f;      // m depuis sa ligne de but : zone où l'équipe sans ballon défend sans plafond...
        public static float MotionBoxNear=10f;       // m : ...pour ses joueurs à cette distance ou moins du ballon
        const float MotionUncapped=99f;              // m/s2 : valeur « sans plafond »
        bool MotionFree(Actor p)=>MotionLaw&&State.restart<=0&&(p.action=="run"||p.action=="idle");
        bool MotionOffside(Actor p)=>State.ball.side==p.side&&p.position.x*Direction(p.side)>OffsideLine(p.side)-1f; // position de hors-jeu : retour sans retenue
        // Urgence minimale (0-1) imposée par ce que fait le joueur ; le reste vient de l'enjeu.
        float MotionUrgencyFloor(Actor p)
        {
            if(p.slot==0||MotionOffside(p))return 1;
            switch(p.intent)
            {
                case "loose-ball":case "receive":case "attack-cross":case "sweep":case "duel":case "recover-chase":case "track-runner":return 1;
                case "press":case "delay":case "cover":case "mark-carrier":case "carry":return MotionPressUrgency;
                case "run-behind":case "counter":case "forward-option":case "near-post":case "far-post":case "box-arrival":case "overlap":case "third-man":return MotionRunUrgency;
                default:return 0;
            }
        }
        // Enjeu (0-1) : proximité du ballon, ou du point où la passe en vol arrive ; entier dans sa zone de but quand le ballon y est.
        float MotionStake(Actor p)
        {
            var b=State.ball;float d=Point.Distance(p.position,b.position);
            if(b.duration>0&&b.elapsed<b.duration&&b.kind!="none"&&b.kind!="loose")d=Math.Min(d,Point.Distance(p.position,b.end));
            float line=-52.5f*Direction(p.side);
            if(Math.Abs(b.position.x-line)<BoxDepth&&Math.Abs(p.position.x-line)<BoxDepth)return 1;
            return 1-Mathx.Clamp((d-MotionStakeNear)/(MotionStakeFar-MotionStakeNear),0,1);
        }
        float MotionUrgency(Actor p)=>Math.Max(MotionUrgencyFloor(p),MotionStake(p));
        // Plafond d'accélération (m/s2) à enjeu entier, par famille d'intention.
        float MotionAccelCap(Actor p)
        {
            if(p.slot==0||MotionOffside(p))return MotionUncapped;
            float line=-52.5f*Direction(p.side);var b=State.ball;
            if(p.side!=b.side&&Math.Abs(b.position.x-line)<MotionBoxDepth&&Math.Abs(p.position.x-line)<MotionBoxDepth&&Point.Distance(p.position,b.position)<MotionBoxNear)return MotionUncapped;
            switch(p.intent)
            {
                case "loose-ball":case "receive":case "attack-cross":case "sweep":case "duel":case "recover-chase":case "mark-carrier":case "track-runner":case "press":case "delay":return MotionUncapped;
                case "carry":return MotionCarryAccel;
                case "cover":return MotionCoverAccel;
                default:return MotionOffBallAccel;
            }
        }
        // Allure voulue (m/s) vers une destination à cette distance.
        float MotionSpeed(Actor p,float distance,float maxSpeed)
        {
            float speed=Math.Min(maxSpeed,distance*MotionGain);
            if(MotionBrake>0){float urgency=MotionUrgency(p);if(urgency<1)speed=Math.Min(speed,(float)Math.Sqrt(2*MotionBrake*distance)/(1-urgency));}
            if(MotionCarryCruise>0&&p.intent=="carry"&&distance>MotionCarryStop)speed=Math.Max(speed,Math.Min(maxSpeed,Math.Max(p.velocity.Length,MotionCarryCruise)));
            return speed;
        }
        // Accélération disponible ce pas (m/s2). Un joueur qui contourne un corps garde la sienne entière.
        float MotionAcceleration(Actor p,float acceleration,bool dodging)
        {
            if(dodging)return acceleration;
            float full=Math.Min(acceleration,MotionAccelCap(p)),calm=Math.Min(full,MotionCalmAccel);
            return calm+(full-calm)*MotionUrgency(p);
        }
    }
}
