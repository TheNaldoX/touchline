using UnityEngine;

namespace Touchline
{
    // Plans « bord terrain » de la présentation d'avant-match, calés sur l'horloge du générique TV (secondes).
    // Repère du terrain : x le long du terrain (buts à ±52,5 m), z en largeur (lignes de touche à ±34 m),
    // caméra principale côté +z. La caméra reste hors du terrain, au ras de la pelouse.
    public static class PitchsideShots
    {
        public const float Touchline=34f;           // m : demi-largeur du terrain
        public const float TouchlineOffset=2.5f;    // m : caméra derrière la ligne de touche
        public const float EyeHeight=1.4f;          // m : caméra à hauteur d'homme
        public const float CraneHeight=9f;          // m : plan final en grue
        public const float TeamDollyStart=24f,TeamDollyEnd=6f; // m du centre : travelling le long d'une équipe
        // Minutage, aligné sur TvIntroSequence (TvBillOut, TvHomeIn, TvAwayIn, TvKeyIn).
        public const float OpeningEnd=4.4f,HomeStart=4.5f,AwayStart=6.9f,TeamLength=2.4f,KeysStart=9.3f,End=12f;

        // homeSign : côté du terrain occupé par l'équipe à domicile au coup d'envoi (-1 ou +1).
        public static (Vector3 position,Vector3 look) Shot(float t,float homeSign)
        {
            float side=Touchline+TouchlineOffset;
            if(t<OpeningEnd){ // ouverture : depuis le poteau de corner, lente poussée vers le rond central
                float k=Smooth(t/OpeningEnd);
                return (new Vector3(Mathf.Lerp(-44,-30,k),Mathf.Lerp(2.4f,1.8f,k),side),new Vector3(0,1.2f,0));
            }
            if(t<KeysStart){ // travelling le long d'une équipe alignée dans sa moitié
                bool home=t<AwayStart;float k=Smooth((t-(home?HomeStart:AwayStart))/TeamLength);float sign=home?homeSign:-homeSign;
                float x=sign*Mathf.Lerp(TeamDollyStart,TeamDollyEnd,k);
                return (new Vector3(x,EyeHeight,side),new Vector3(sign*Mathf.Lerp(26,14,k),1f,0));
            }
            float c=Smooth((t-KeysStart)/(End-KeysStart)); // grue : vue d'ensemble du stade
            return (new Vector3(0,Mathf.Lerp(EyeHeight,CraneHeight,c),side+Mathf.Lerp(0,8,c)),new Vector3(0,0,0));
        }
        static float Smooth(float t){t=Mathf.Clamp01(t);return t*t*(3-2*t);}
    }
}
