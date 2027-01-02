using System;
namespace Touchline.Core {
    // Décisions jugées peu logiques par l'audit (tools/Calibration --diag) : corrections par attributs.
    public sealed partial class MatchSimulation {
        // Passe en arrière : sans pression (adversaire le plus proche au-delà de BackwardFreePressure m),
        // elle est pénalisée tant qu'un coéquipier libre se trouve nettement devant. Le coût baisse avec une vision faible
        // (le joueur ne voit pas l'option) : 0,6 + 0,008 x vision (0-100) donne 0,6 à 1,4.
        public const float BackwardPassCost=6f,BackwardFreePressure=4f,BackwardForwardGain=8f,BackwardFreeSpace=4f,BackwardMaxDistance=30f;
        float BackwardPassCost_(Actor p,float forward,float pressure,ref int freeAhead)
        {
            if(forward>=-3||pressure<BackwardFreePressure||p.slot==0)return 0;
            if(freeAhead<0){
                freeAhead=0;int dir=Direction(p.side);
                foreach(var t in State.actors){
                    if(t.sentOff||t.side!=p.side||t==p||t.slot==0)continue;
                    float fwd=(t.position.x-p.position.x)*dir;if(fwd<BackwardForwardGain||Point.Distance(t.position,p.position)>BackwardMaxDistance)continue;
                    if(Space(t.position,1-p.side)>=BackwardFreeSpace){freeAhead=1;break;}
                }
            }
            return freeAhead==1?BackwardPassCost*(.6f+Skill(p,"vision")*.008f):0;
        }
        // Conduite dans le monde : un porteur lucide (vision, sang-froid) lit mieux l'encombrement devant lui :
        // multiplicateur 1,6 (vision/sang-froid 50) à 1,0 (90+).
        public const float CarryAwarenessBase=1.9f,CarryAwarenessPerPoint=.01f;
        float CarryAwareness(Actor p)=>Mathx.Clamp(CarryAwarenessBase-(Skill(p,"vision")*.6f+Skill(p,"composure")*.4f)*CarryAwarenessPerPoint,1f,1.6f);
        // Porteur dont la trajectoire croise >= CarryCrowdReactCount adversaires : il relève la tête après CarryCrowdReactDelay s (+0,004 s par point de sang-froid manquant)
        // et la passe disponible gagne CarryCrowdPassTolerance points (x lucidité) sur la conduite.
        public const int CarryCrowdReactCount=2;public const float CarryCrowdReactDelay=.12f,CarryCrowdReactPerPoint=.004f,CarryCrowdPassTolerance=2.5f;
        // Coureur lancé vers le but : le défenseur proche le suit plus tôt et plus fermement (conscience défensive).
        public static float RunnerMinSpeed=3.5f,RunnerReachBonus=3f,RunnerPullExtra=.25f;
        public static float RunnerStartSpeed=.8f;   // m/s : une course en profondeur décidée (intention run-behind) est lue dès ses premiers mètres
        public static bool IsRunner(Actor o,int defenderDir)=>o.velocity.x*defenderDir<-RunnerMinSpeed||o.intent=="run-behind"&&o.velocity.x*defenderDir<-RunnerStartSpeed;
        // Défenseur proche d'un coureur lancé : il vise la position anticipée du coureur (côté but) au lieu de rester sur son poste.
        public static float RunnerInterceptRange=7f;   // m : distance défenseur-coureur à partir de laquelle il anticipe
        public static float RunnerLeadSeconds=.45f;    // s : anticipation de la course
        public static float RunnerInterceptPull=.8f;   // part (0-1) du chemin vers le point d'interception
        public static float RunnerGoalSide=1.5f;       // m : le défenseur se place entre le coureur et le but
        public static Point RunnerInterception(Actor defender,Actor threat,Point q,int dir,bool boxMarked,bool held=false)
        {
            if(boxMarked||threat==null||!held&&!IsRunner(threat,dir)||Point.Distance(defender.position,threat.position)>RunnerInterceptRange)return q;
            var spot=threat.position+threat.velocity*RunnerLeadSeconds-new Point(dir*RunnerGoalSide,0);
            defender.intent="track-runner";
            return Point.Lerp(q,spot,RunnerInterceptPull);
        }
        float RunnerPull(Actor defender,Actor threat,int dir,bool held=false)=>threat!=null&&(held||IsRunner(threat,dir))?RunnerPullExtra*(.5f+Skill(defender,"defensiveAwareness")*.01f):0;
    }
}
