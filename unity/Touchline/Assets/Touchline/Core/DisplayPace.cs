using System;

namespace Touchline.Core
{
    // Allure affichée d'un joueur loin du ballon : le moteur corrige sa vitesse à chaque pas (freinages et relances de 3 m/s ou plus en moins de 2,5 s),
    // ce qui se voit comme un pompage. L'affichage suit la position simulée comme un corps qui a de l'inertie : accélération bornée, aucun retard à vitesse
    // constante, rappel qui se raffermit avec l'écart. Près du ballon, pendant un geste ou à la réception, l'écart est résorbé : les contacts restent ceux du moteur.
    // Présentation seulement : ne modifie ni la simulation ni son hasard.
    public sealed class DisplayPace
    {
        public static bool Enabled=true;
        public static float FreeRate=.6f;          // 1/s : rappel vers la position simulée loin du ballon
        public static float FreeAcceleration=2f;  // m/s² : accélération affichée maximale loin du ballon
        public static float MaxOffset=.8f;          // m : écart au-delà duquel le rappel se raffermit (écart mesuré : p95 1,8 m, max 2,6 m)
        public static float NearBall=6f,FarBall=10f;// m : distance au ballon où l'écart est résorbé / entièrement libre
        public static float StrainGain=4f;         // relance du rappel quand l'écart atteint sa borne (accélération x (1 + gain))
        const float ContactRate=9f,ContactAcceleration=40f; // 1/s, m/s² : rappel près du ballon ou pendant un geste
        const float Substep=1f/60;                   // s
        Point position,velocity;bool live;
        public Point Offset { get; private set; }
        public Point Velocity=>velocity;
        public void Reset(){live=false;Offset=new Point();}

        // Part de liberté (0 = position simulée exacte visée, 1 = allure libre).
        public static float Freedom(Actor actor,Point ball)
        {
            if(!Enabled||actor.slot==0||actor.action!="run"&&actor.action!="idle"||actor.intent=="receive"||actor.intent=="carry"||actor.intent=="press"||actor.intent=="wall"||actor.intent=="ceremony")return 0;
            float t=Mathx.Clamp((Point.Distance(actor.position,ball)-NearBall)/(FarBall-NearBall),0,1);return t*t*(3-2*t);
        }
        public Point Advance(Point target,Point targetVelocity,float freedom,float dt)
        {
            if(!Enabled||dt<=0||!live||dt>.5f||Point.Distance(position+targetVelocity*dt,target)>MaxOffset*5){
                if(dt>0||!live){position=target;velocity=targetVelocity;live=Enabled;Offset=new Point();}
                return Offset;
            }
            // La cible avance à vitesse constante pendant l'image : intégration en sous-pas, indépendante de la cadence d'affichage.
            float rate=ContactRate+(FreeRate-ContactRate)*freedom,limit=ContactAcceleration+(FreeAcceleration-ContactAcceleration)*freedom;
            int steps=Math.Max(1,(int)Math.Ceiling(dt/Substep));float h=dt/steps;var start=target-targetVelocity*dt;
            for(int k=1;k<=steps;k++){
                var goal=start+targetVelocity*(h*k);var error=goal-position;
                // Plus l'écart approche de sa borne, plus le rappel est ferme.
                float strain=error.Length/MaxOffset;strain*=strain;float bound=Math.Min(ContactAcceleration,limit*(1+StrainGain*strain*strain));
                var pull=error*(rate*rate)+(targetVelocity-velocity)*(2*rate);if(pull.Length>bound)pull=pull.Normalized*bound;
                velocity+=pull*h;position+=velocity*h;
            }
            var gap=position-target;
            if(freedom<=0&&gap.Length<.005f){position=target;velocity=targetVelocity;gap=new Point();}
            return Offset=gap;
        }
    }
}
