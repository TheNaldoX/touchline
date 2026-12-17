using UnityEngine;

namespace Touchline
{
    // Presentation only : inclinaison du buste vers l'intérieur d'un virage (gîte), jamais appliquée à la racine ni aux appuis.
    // Le roulis suit la vitesse angulaire du cap multipliée par la vitesse (accélération centripète), borné et lissé.
    public sealed class LocomotionTurnLean
    {
        public const float MaxLeanDegrees=11f;      // ° : gîte maximale du buste
        public const float DegreesPerCentripetal=1.6f; // ° par m/s² d'accélération centripète (vitesse x vitesse angulaire)
        public const float MinSpeed=1.2f;           // m/s : en dessous, un pivot sur place ne penche pas
        public const float ResponseRate=9f;         // 1/s : réponse exponentielle, identique à 30, 60 et 120 Hz
        bool initialized,clocked;float previousClock,previousAngle,target,value;
        public float Value=>value;
        // angle : cap de l'acteur en radians (Actor.angle) ; retourne le roulis en degrés, positif = penche vers la droite du joueur.
        public float Sample(float angle,float speed,float elapsed,bool hasClock,float clock,bool reset=false)
        {
            if(float.IsNaN(angle)||float.IsInfinity(angle)||float.IsNaN(speed)||float.IsInfinity(speed)||float.IsNaN(elapsed)||float.IsInfinity(elapsed)||elapsed<0||
                hasClock&&(float.IsNaN(clock)||float.IsInfinity(clock)))return value;
            if(reset||!initialized||clocked!=hasClock||hasClock&&(clock<previousClock||clock-previousClock>1.01f)){
                initialized=true;clocked=hasClock;previousClock=clock;previousAngle=angle;target=value=0;return value;
            }
            float interval=hasClock?clock-previousClock:elapsed;
            if(interval>.00001f){
                float yawRate=Mathf.DeltaAngle(previousAngle*Mathf.Rad2Deg,angle*Mathf.Rad2Deg)*Mathf.Deg2Rad/interval; // rad/s, positif = vers la droite
                float gate=Mathf.InverseLerp(MinSpeed,MinSpeed+1.3f,speed);
                target=Mathf.Clamp(yawRate*speed*DegreesPerCentripetal,-MaxLeanDegrees,MaxLeanDegrees)*gate;
                previousAngle=angle;previousClock=clock;
            }
            value=Mathf.Lerp(value,target,1-Mathf.Exp(-elapsed*ResponseRate));return value;
        }
    }
}
