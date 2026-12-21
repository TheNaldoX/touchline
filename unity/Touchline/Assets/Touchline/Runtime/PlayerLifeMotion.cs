using UnityEngine;
using Touchline.Core;

namespace Touchline
{
    // Presentation only : regard et respiration d'un joueur de champ en attente ou en course. Calque additif posé après la
    // capture : le bassin, les jambes et les appuis ne bougent pas, aucun état du moteur n'est lu au-delà de l'acteur affiché.
    public static class LifeMotion
    {
        public static bool Enabled=true; // films témoins (nom « sans-vie ») et tests : coupe le calque
        public const float GazeYawLimit=50,GazePitchUp=15,GazePitchDown=25;      // ° : amplitude maximale de la nuque et de la tête
        public const float GazeTurnRate=210;                                       // °/s : vitesse maximale du regard
        public const float GazeFullSpeed=3.5f,GazeFadeSpeed=7.5f;                 // m/s : le regard se fond dans la course en sprint
        public const float NeckShare=.4f;                                          // part de la rotation portée par la nuque (le reste par la tête)
        public const float RestBreathHz=.26f,EffortBreathHz=.62f;                  // cycles par seconde, au repos et à l'effort maximal
        public const float RestBreathDegrees=.35f,EffortBreathDegrees=1.6f;        // ° d'oscillation du haut du buste
        public const float EffortRiseSeconds=3,EffortFallSeconds=14;               // s : l'essoufflement monte vite et retombe lentement

        // Part du regard appliquée selon la vitesse : plein à l'arrêt, nul en sprint.
        public static float GazeWeight(float speed)=>1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(GazeFullSpeed,GazeFadeSpeed,speed));
        // Rotation visée (tangage vers le bas positif, lacet vers la droite positif), en degrés, dans le repère du buste.
        public static Vector2 GazeAngles(Vector3 localDirection)
        {
            float horizontal=Mathf.Sqrt(localDirection.x*localDirection.x+localDirection.z*localDirection.z);
            float yaw=Mathf.Atan2(localDirection.x,localDirection.z)*Mathf.Rad2Deg;
            float pitch=-Mathf.Atan2(localDirection.y,Mathf.Max(.001f,horizontal))*Mathf.Rad2Deg;
            return new Vector2(Mathf.Clamp(pitch,-GazePitchUp,GazePitchDown),Mathf.Clamp(yaw,-GazeYawLimit,GazeYawLimit));
        }
        // Effort 0..1 : vitesse récente et fatigue ; état lissé par l'appelant.
        public static float EffortTarget(float speed,float fitness)=>Mathf.Clamp01(Mathf.InverseLerp(2.5f,7,speed)*.8f+Mathf.Clamp01((100-fitness)/60)*.5f);
        public static float BreathHz(float effort)=>Mathf.Lerp(RestBreathHz,EffortBreathHz,effort);
        public static float BreathDegrees(float effort)=>Mathf.Lerp(RestBreathDegrees,EffortBreathDegrees,effort);
        // Déphasage individuel stable (0..2 pi) : 22 joueurs ne respirent pas à l'unisson.
        public static float BreathOffset(int identity)=>((unchecked((uint)identity*2654435761u)>>8)&0xFFFF)/65535f*Mathf.PI*2;
    }

    public sealed partial class PlayerView
    {
        // Lacet monde (°) de l'axe avant de la tête : mesure du regard (films) et tests.
        public float HeadWorldYaw(){if(!bones.TryGetValue("head",out var head))return transform.eulerAngles.y;var forward=head.TransformDirection(Vector3.forward);return Mathf.Atan2(forward.x,forward.z)*Mathf.Rad2Deg;}
        Vector2 gazeState;float effortState,breathCycle,gazeWeightState;
        void MecanimLifeLayer(Actor actor,float dt,bool reset,Vector3 ballPosition,PlayerMotionContext context)
        {
            if(!LifeMotion.Enabled)return;
            if(reset){gazeState=Vector2.zero;gazeWeightState=0;breathCycle=LifeMotion.BreathOffset(motionIdentity);effortState=0;}
            bool free=actor.slot!=0&&(actor.action=="idle"||actor.action=="run")&&context.reaction==0&&!context.keeperClaim.active&&!actor.sentOff;
            float speed=actor.velocity.Length;
            float step=Mathf.Max(0,dt);
            // Essoufflement : monte quand le joueur court, retombe lentement (état lissé, aucun saut).
            float effortWanted=free?LifeMotion.EffortTarget(speed,actor.fitness):0;
            effortState=Mathf.MoveTowards(effortState,effortWanted,step/(effortWanted>effortState?LifeMotion.EffortRiseSeconds:LifeMotion.EffortFallSeconds));
            if(!free&&gazeWeightState<=.001f&&gazeState==Vector2.zero)return;
            // Regard : nuque et tête vers le ballon, vitesse angulaire bornée, fondu à l'entrée et à la sortie des gestes.
            if(bones.TryGetValue("neck01",out var neck)&&bones.TryGetValue("head",out var head)){
                float weightWanted=free?LifeMotion.GazeWeight(speed):0;
                gazeWeightState=Mathf.MoveTowards(gazeWeightState,weightWanted,step*4);
                var eye=head.position;var toBall=neck.parent.InverseTransformDirection(ballPosition+Vector3.up*(context.carrying?.15f:.1f)-eye);
                var wanted=LifeMotion.GazeAngles(toBall)*gazeWeightState;
                if(context.carrying)wanted.x=Mathf.Max(wanted.x,8*gazeWeightState); // porteur du ballon : le regard reste un peu baissé
                gazeState=reset?wanted:Vector2.MoveTowards(gazeState,wanted,LifeMotion.GazeTurnRate*step);
                if(gazeState.sqrMagnitude>.0001f){
                    var total=Quaternion.Euler(gazeState.x,gazeState.y,0);
                    neck.localRotation=Quaternion.Slerp(Quaternion.identity,total,LifeMotion.NeckShare)*neck.localRotation;
                    head.localRotation=Quaternion.Slerp(Quaternion.identity,total,1-LifeMotion.NeckShare)*head.localRotation;
                }
            }
            // Respiration : haut du buste et épaules, d'autant plus ample et rapide que l'effort est grand ; effacée en course établie.
            float calm=1-Mathf.InverseLerp(1.5f,4,speed);
            if(free&&calm>0&&bones.TryGetValue("spine01",out var chest)){
                if(!reset)breathCycle+=step*LifeMotion.BreathHz(effortState)*Mathf.PI*2;
                float wave=Mathf.Sin(breathCycle),amplitude=LifeMotion.BreathDegrees(effortState)*calm;
                chest.localRotation=Quaternion.Euler(-wave*amplitude,0,0)*chest.localRotation;
                float shrug=wave*amplitude*.6f;
                if(bones.TryGetValue("clavicle.L",out var left))left.localRotation=Quaternion.Euler(0,0,shrug)*left.localRotation;
                if(bones.TryGetValue("clavicle.R",out var right))right.localRotation=Quaternion.Euler(0,0,-shrug)*right.localRotation;
            }
        }
    }
}
