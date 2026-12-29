using UnityEngine;

namespace Touchline
{
    // Lisibilite du ballon sans repere dessine par-dessus l'image (mode Naturel) :
    // comme a la television, le ballon garde une taille minimale a l'ecran quand la
    // camera est loin, ses panneaux sombres s'eclaircissent avec la distance et son
    // ombre de contact reste visible quand il est en l'air. La simulation, la position
    // du ballon et son point de contact au sol ne changent pas.
    public static class BallVisibility
    {
        public const float TargetShare=.018f;     // diametre voulu, en part du petit cote de l'image (18 px sur 1000 ; le cercle retire en couvrait environ 20)
        public const float MaximumScale=1.8f;     // grossissement maximal (au-dela le ballon parait faux a cote des joueurs)
        public const float AirSpread=.12f;        // elargissement de l'ombre par metre de hauteur (penombre)
        public const float AirSpreadLimit=6f;     // m : au-dela l'ombre ne s'elargit plus
        public const float AirFadeHeight=6f;      // m : hauteur a laquelle l'ombre atteint sa force minimale
        public const float AirMinimumShade=.45f;  // part de l'assombrissement gardee sous un ballon tres haut (0-1)
        static readonly Color NearPrint=new Color(.025f,.032f,.04f);  // panneaux sombres vus de pres
        static readonly Color FarPrint=new Color(.2f,.215f,.24f);     // vus de loin : le ballon reste clair sur le gazon

        // Diametre apparent d'un objet de diameter m a distance m, en part du petit cote de l'image.
        public static float ScreenShare(float diameter,float distance,float fieldOfView,float aspect)
        {
            if(!(distance>0)||!(fieldOfView>0)||fieldOfView>=179||!(aspect>0)||float.IsInfinity(distance)||float.IsInfinity(aspect))return 1;
            float ofHeight=diameter/(2*distance*Mathf.Tan(fieldOfView*.5f*Mathf.Deg2Rad));
            return aspect<1?ofHeight/aspect:ofHeight;
        }
        // Grossissement du ballon affiche (1 = taille reelle) pour une camera en perspective.
        public static float Scale(float distance,float fieldOfView,float aspect)
        {
            float share=ScreenShare(FootballBallMesh.Diameter,distance,fieldOfView,aspect);
            return share>0?Mathf.Clamp(TargetShare/share,1,MaximumScale):1;
        }
        // Hauteur dont le ballon grossi est releve : son point bas reste a sa place (pas d'enfoncement dans le gazon).
        public static float Lift(float scale)=>(scale-1)*FootballBallMesh.Diameter*.5f;
        // Demi-largeur (m) de l'ombre de contact d'un ballon dont le bas est a lift m du sol.
        public static float ShadowRadius(float scale,float lift)=>ContactShadows.BallRadius*scale*(1+Mathf.Clamp(lift,0,AirSpreadLimit)*AirSpread);
        // Part de l'assombrissement (1 au sol, AirMinimumShade tres haut) : l'ombre palit sans disparaitre.
        public static float ShadowShade(float lift)=>Mathf.Lerp(1,AirMinimumShade,Mathf.Clamp01(lift/AirFadeHeight));
        public static Color PrintColour(float scale)=>Color.Lerp(NearPrint,FarPrint,Mathf.InverseLerp(1,MaximumScale,scale));
    }
}
