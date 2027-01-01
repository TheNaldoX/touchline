using System;

namespace Touchline.Core
{
    // Loi de déplacement (voir docs/MATCH_NATUREL.md, lot 4).
    // Avant : vitesse voulue = min(2 x distance, vitesse max), rejointe à l'accélération maximale du joueur. Toute correction, même
    // de 0,5 m/s, était un à-coup : 15 % des pas à plus de 3 m/s2 (1,6 % en réel), un marqueur pompait entre course et arrêt.
    // Désormais, pour un joueur qui court librement (action « run » ou « idle ») :
    // 1. anticipation : la vitesse de la destination (l'adversaire suivi) s'ajoute à la vitesse voulue ;
    // 2. freinage progressif : l'allure d'approche est celle qui permet de s'arrêter sur la destination à MotionBrake ;
    // 3. accélération selon l'urgence : une petite correction se fait en douceur (réponse du premier ordre), un grand écart ou une
    //    action sur le ballon à pleine accélération ;
    // 4. inertie : à pleine course, la part latérale du changement de vitesse est bornée (virage arrondi au lieu d'un angle).
    public sealed partial class MatchSimulation
    {
        public static bool MotionLaw=true;
        public static float MotionBrake=3f;          // m/s2 : freinage confortable d'une arrivée sur la destination
        public static float MotionGain=2f;           // 1/s : près de la destination, allure = gain x distance (arrivée sans oscillation)
        public static float MotionGoalRate=12f;      // m/s : vitesse maximale à laquelle la destination suivie rejoint la destination décidée (0 = sans limite)
        public static float MotionLead=1f;           // part (0-1) de la vitesse de la destination ajoutée à la vitesse voulue
        public static float MotionLeadMax=7f;        // m/s : vitesse de destination au-delà de laquelle c'est un saut de cible, pas un mouvement
        public static float MotionLeadFilter=.25f;   // s : constante de temps de l'estimation de la vitesse de la destination
        public static float MotionCalmTau=.45f;      // s : temps de réponse d'une petite correction d'allure
        public static float MotionSharpTau=.12f;     // s : temps de réponse d'une correction urgente
        public static float MotionCalmAccel=2.4f;    // m/s2 : accélération d'un déplacement sans urgence (sous le seuil de 3 m/s2 d'un à-coup visible)
        public static float MotionGapWeight=0f;      // poids (0-1) de l'écart de vitesse dans l'urgence : 0 = seul l'enjeu compte
        public static float MotionStakeNear=10f;     // m : ballon (ou point de chute de la passe) à cette distance ou moins = enjeu entier
        public static float MotionStakeFar=22f;      // m : au-delà, aucun enjeu
        public static float MotionRunUrgency=.6f;    // urgence minimale des appels (profondeur, contre, poteaux, débordement)
        public static float MotionErrorLow=1f;       // m/s : écart de vitesse sous lequel la correction est entièrement douce
        public static float MotionErrorHigh=3.5f;    // m/s : écart de vitesse à partir duquel elle est entièrement urgente
        public static float MotionPressUrgency=.5f;  // urgence minimale (0-1) du pressing, de la couverture et du porteur
        public static float MotionTurnSpeed=3f;      // m/s : au-dessus, le virage est arrondi
        public static float MotionTurnAccel=4.5f;    // m/s2 : accélération latérale maximale d'un joueur lancé
        // Intentions qui suivent un corps ou le ballon : leur destination a une vitesse propre que le joueur anticipe.
        static bool MotionTracks(string intent)
        {
            switch(intent){case "mark":case "track-runner":case "cover":case "zone":return true;default:return false;}
        }
        // Urgence minimale (0-1) imposée par ce que fait le joueur ; le reste vient de l'écart de vitesse à combler.
        float MotionUrgencyFloor(Actor p)
        {
            if(p.slot==0)return 1;
            switch(p.intent)
            {
                case "loose-ball":case "receive":case "attack-cross":case "sweep":case "duel":case "recover-chase":return 1;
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
        bool MotionFree(Actor p)=>MotionLaw&&State.restart<=0&&(p.action=="run"||p.action=="idle");
        // Vitesse voulue vers la destination : anticipation et freinage progressif.
        Point MotionDesired(Actor p,ref Point target,float maxSpeed)
        {
            bool fresh=State.clock-p.goalClock<Step*1.5f;
            // Cible tenue : une destination qui saute (changement de rôle, d'adversaire marqué, de possession) se rejoint à MotionGoalRate,
            // au lieu d'être suivie dans le pas. Une destination qui se déplace moins vite que cela n'est pas retardée.
            if(fresh&&MotionGoalRate>0&&MotionUrgencyFloor(p)<1){var shift=target-p.goalSeen;float reach=MotionGoalRate*Step;if(shift.Length>reach)target=p.goalSeen+shift.Normalized*reach;}
            var delta=target-p.position;float distance=delta.Length;
            var seen=(target-p.goalSeen)*(1/Step);bool tracked=fresh&&MotionTracks(p.intent)&&seen.Length<=MotionLeadMax;
            p.goalVelocity=tracked?p.goalVelocity+(seen-p.goalVelocity)*(1-(float)Math.Exp(-Step/MotionLeadFilter)):default;
            p.goalSeen=target;p.goalClock=State.clock;
            float speed=Math.Min(maxSpeed,Math.Min(distance*MotionGain,(float)Math.Sqrt(2*MotionBrake*distance)));
            var desired=delta.Normalized*speed+p.goalVelocity*MotionLead;
            if(desired.Length>maxSpeed)desired=desired.Normalized*maxSpeed;
            return desired;
        }
        // Changement de vitesse appliqué ce pas : douceur pour une petite correction, pleine accélération pour un grand écart, virage arrondi.
        Point MotionChange(Actor p,Point desired,float acceleration,bool dodging)
        {
            var error=desired-p.velocity;float gap=error.Length;if(gap<.0001f)return default;
            float need=1-MotionGapWeight+MotionGapWeight*Mathx.Clamp((gap-MotionErrorLow)/(MotionErrorHigh-MotionErrorLow),0,1);float urgency=dodging?1:Math.Max(MotionUrgencyFloor(p),MotionStake(p)*need);
            float tau=MotionCalmTau+(MotionSharpTau-MotionCalmTau)*urgency,calm=Math.Min(acceleration,MotionCalmAccel),limit=calm+(acceleration-calm)*urgency;
            var change=error*Math.Min(1,Step/tau);float maxChange=limit*Step;if(change.Length>maxChange)change=change.Normalized*maxChange;
            float pace=p.velocity.Length;
            if(!dodging&&urgency<1&&pace>MotionTurnSpeed){
                var ahead=p.velocity/pace;float along=Point.Dot(change,ahead);var side=change-ahead*along;float lateral=side.Length,cap=MotionTurnAccel*Step;
                if(lateral>cap)change=ahead*along+side*(cap/lateral);
            }
            if(MoDbgOn&&State.phase=="play"&&p.slot>0&&change.Length>.3f){string k=p.intent+(dodging?" dodge":MotionStake(p)>=1?" stake1":MotionStake(p)>0?" stake":MotionUrgencyFloor(p)>0?" floor":" calm")+(Point.Dot(change,p.velocity)<0?" brake":" go");lock(MoDbg){MoDbg.TryGetValue(k,out var c);MoDbg[k]=c+1;}}
            return change;
        }
        public static bool MoDbgOn;public static System.Collections.Generic.Dictionary<string,int> MoDbg=new System.Collections.Generic.Dictionary<string,int>();
    }
}
