using System;

namespace Touchline.Core
{
    // Lot « match naturel » 2 : déplacements de soutien sans pompage (voir docs/MATCH_NATUREL.md).
    // Avant : un coéquipier en soutien visait min(2 x distance, vitesse max) vers un point qui saute d'un tick à l'autre : il freinait en
    // s'approchant puis repartait quand le point s'éloignait (356 demi-cycles de 3 m/s ou plus par joueur et match), toujours à 76 % de sa vitesse max.
    // Désormais : destination de soutien lissée (premier ordre), plafond de vitesse d'un déplacement de position ou de soutien qui croît avec la distance
    // (trot près, course loin), vitesse de croisière propre à chaque joueur. Les appels, replis, marquages et pressings ne sont pas touchés (calibration).
    public sealed partial class MatchSimulation
    {
        public static bool ArrivalEnabled=true;
        public static float SupportSmoothing=.9f;     // s : constante de temps du lissage de la destination de soutien (0 = destination brute)
        public static float JogBase=3f;               // m/s : plafond de vitesse d'un déplacement de position ou de soutien à distance nulle
        public static float JogPerMeter=.25f;         // m/s par mètre de distance à la destination, ajouté à JogBase
        public static bool CarrierLeftToPressers=true;  // vrai : seuls le presseur et le couvreur désignés marquent le porteur ; les autres gardent leur zone ou leur homme
        public static float CruiseSpread=.05f;        // écart relatif maximal de la vitesse de croisière entre joueurs (tempérament stable tiré de l'identifiant)
        readonly bool[] arrivalOn=new bool[22];
        static uint ArrivalHash(string id){uint h=2166136261;foreach(char c in id){h^=c;h*=16777619;}h^=h>>13;h*=0x85ebca6b;h^=h>>16;return h;}
        public static float CruiseFactor(string id)=>1+CruiseSpread*((ArrivalHash(id)%2001)/1000f-1f);
        public static float JogCeiling(float distance)=>JogBase+JogPerMeter*distance;
        // Allure tenue : un coureur sans ballon ne passe pas de la course au pas puis à la course parce que son point de destination bouge.
        public static float PaceDecel=1.5f;     // m/s2 : freinage maximal d'une allure de placement (0 = illimité)
        public static float PaceAccel=1.5f;     // m/s2 : montée en allure maximale près de la destination (0 = illimitée)
        public static float PaceUrgent=25f;   // m : au-delà, la montée en allure n'est pas limitée
        public static float PaceStop=.6f;     // m : sous cette distance le joueur s'arrête librement
        Point SteadyPace(Actor p,Actor carrier,Point delta,Point desired,float maxSpeed)
        {
            if(p.slot==0||p==carrier||State.restart>0||p.action!="run"||carrier!=null&&Point.Distance(p.position,carrier.position)<6)return desired;
            // Soutien et forme seulement : la même retenue en marquage et en repli retardait les défenseurs (3,29 buts par match, hors plage).
            if(p.intent!="support"&&p.intent!="shape")return desired;
            float distance=delta.Length,previous=p.velocity.Length,want=desired.Length;
            if(distance<PaceStop||previous<.5f)return desired;
            var heading=distance>.01f?delta.Normalized:p.velocity.Normalized;
            if(Point.Dot(heading,p.velocity.Normalized)<.5f)return desired; // demi-tour ou virage franc : le freinage reste libre
            float speed=want;
            if(PaceDecel>0)speed=Math.Max(speed,Math.Min(maxSpeed,previous-PaceDecel*Step));
            if(PaceAccel>0&&distance<PaceUrgent)speed=Math.Min(speed,previous+PaceAccel*Step);
            return heading*speed;
        }
        // Pressing à deux : quand le presseur et le couvreur désignés sont déjà sur le porteur, un troisième défenseur ne fonce pas dessus.
        public static float ThirdManClosing=0f;   // m/s : vitesse de rapprochement maximale du troisième (99 = illimitée)
        public static float ThirdManRange=8f;      // m
        Point HoldOffThird(Actor p,Actor carrier,Point desired)
        {
            if(carrier==null||p.side==carrier.side||p.slot==0||ThirdManClosing>=99)return desired;
            if(p.intent!="shape"&&p.intent!="mark"&&p.intent!="recover"&&p.intent!="zone"&&p.intent!="track-runner")return desired;
            var rel=carrier.position-p.position;float d=rel.Length;if(d>ThirdManRange||d<1.5f)return desired;
            int near=0;foreach(var o in State.actors)if(o!=p&&!o.sentOff&&o.side==p.side&&o.slot>0&&(o.intent=="press"||o.intent=="delay"||o.intent=="cover")&&Point.Distance(o.position,carrier.position)<ThirdManRange)near++;
            if(near<2)return desired;
            var normal=rel.Normalized;float closing=Point.Dot(desired-carrier.velocity,normal);
            if(closing>ThirdManClosing)desired-=normal*(closing-ThirdManClosing);
            return desired;
        }
        // Destination effectivement suivie par le joueur i (lissée pour le soutien).
        Point ArrivalGoal(int i,Actor p,Point raw)
        {
            arrivalOn[i]=false;
            if(!ArrivalEnabled||p.slot==0||p.intent!="support"&&p.intent!="shape"||ContactMobility(p)==0){p.supportGoalOn=false;return raw;}
            arrivalOn[i]=true;
            if(p.intent=="shape"){p.supportGoalOn=false;return raw;}
            if(!p.supportGoalOn||State.clock-p.supportGoalClock>Step*2.5f)p.supportGoal=raw;
            else p.supportGoal=SupportSmoothing<=0?raw:p.supportGoal+(raw-p.supportGoal)*(1-(float)Math.Exp(-Step/SupportSmoothing));
            // Le lissage retarde l'avancée, jamais le recul : une destination derrière la ligne de hors-jeu se suit sans délai.
            int dir=Direction(p.side);if((p.supportGoal.x-raw.x)*dir>0)p.supportGoal.x=raw.x;
            p.supportGoalClock=State.clock;p.supportGoalOn=true;return p.supportGoal;
        }
    }
}
