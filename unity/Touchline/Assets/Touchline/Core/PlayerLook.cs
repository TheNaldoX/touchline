using System;

namespace Touchline.Core
{
    // Apparence générique et stable d'un joueur dans l'arène 3D : carrure tirée de sa taille et de
    // son poids (base de données), puis variantes visuelles (peau, coiffure, barbe, visage,
    // crampons) tirées d'un générateur à graine sur son identifiant. Aucun visage réel : ce sont
    // des combinaisons de formes MakeHuman, pas des ressemblances.
    public sealed class PlayerLook
    {
        public const int SkinTones=6;      // 3 textures de peau MakeHuman x 2 nuances
        public const int HairStyles=10;    // 0 = coque d'origine, 1..9 = formes « Coiffure … » du modèle
        public const int HairShades=8;     // teintes de cheveux (noir -> blond clair)
        public const int BeardStyles=3;    // 0 rasé, 1 barbe courte, 2 barbe fournie
        public const int BootShades=12;    // teintes de crampons
        public const int FaceShapes=8;     // formes de visage MakeHuman (carré, rond, ovale, mâchoire, menton, nez…)
        public const int FaceFeatureSets=3;// jeux de traits MakeHuman (« Visage A/B/C »)

        // Indice de masse corporelle (kg/m²) : footballeurs professionnels ~21–25.
        public const float SlimBmi=22.2f;      // en dessous : silhouette affinée
        public const float HeavyBmi=24.2f;     // au-dessus : silhouette plus lourde
        public const float BmiSpan=2.2f;       // kg/m² pour atteindre la forme complète
        public const float DefaultBmi=23.1f;   // poids inconnu : moyenne d'un effectif pro
        public const float UnknownBmiSpread=.9f; // kg/m², dispersion tirée au hasard si le poids manque
        public const float MaxFaceWeight=.75f; // amplitude maximale d'une forme de visage (0–1)

        public int skinTone,hairStyle,hairShade,beard,bootShade;
        public float slim,heavy,muscle;  // poids des formes de carrure (0–1)
        public float bmi;
        public readonly float[] face=new float[FaceShapes];
        public readonly float[] features=new float[FaceFeatureSets];

        // Teintes de cheveux plausibles selon la famille de peau (clair, moyen, foncé).
        static readonly int[][] HairWeights={new[]{2,4,4,3,2,2,1,0},new[]{6,5,2,1,0,0,0,1},new[]{10,2,0,0,0,0,0,1}};
        // Coiffures : fréquences relatives (court, ras, volume, houppe, crête, afro, dégradé, plaqué, bouclé, long).
        static readonly int[] HairStyleWeights={6,4,3,3,1,1,3,2,2,1};
        static readonly int[] AfroHairStyleWeights={3,5,1,1,1,3,4,0,4,0}; // peaux foncées : cheveux crépus plus fréquents
        static readonly int[] BeardWeights={11,6,3};
        // Crampons : noir le plus souvent, puis blanc, puis couleurs vives.
        static readonly int[] BootWeights={6,0,0,3,0,1,1,1,1,1,1,1};

        public static PlayerLook For(string id,int heightCm,int weightKg)
        {
            var rng=new Rng("look|"+(id??"player"));var look=new PlayerLook();
            float metres=heightCm>=145&&heightCm<=215?heightCm*.01f:1.8f;
            look.bmi=weightKg>=45&&weightKg<=130?weightKg/(metres*metres):DefaultBmi+UnknownBmiSpread*rng.Signed();
            look.slim=Clamp01((SlimBmi-look.bmi)/BmiSpan);
            look.heavy=Clamp01((look.bmi-HeavyBmi)/BmiSpan);
            // Tous athlètes : musculature moyenne à forte, un peu plus chez les plus lourds.
            look.muscle=Clamp01(.25f+.45f*rng.Unit()+.12f*(look.bmi-DefaultBmi));
            look.skinTone=rng.Range(SkinTones);
            int family=look.skinTone/2;
            look.hairShade=Pick(rng,HairWeights[family]);
            look.hairStyle=Pick(rng,family==2?AfroHairStyleWeights:HairStyleWeights);
            look.beard=Pick(rng,BeardWeights);
            look.bootShade=Pick(rng,BootWeights);
            for(int i=0;i<FaceShapes;i++)look.face[i]=rng.Unit()<.45f?MaxFaceWeight*rng.Unit():0;
            // Traits : mélange de trois jeux, sans lien imposé avec la peau (visages génériques).
            float total=0;for(int i=0;i<FaceFeatureSets;i++){look.features[i]=rng.Unit();total+=look.features[i];}
            for(int i=0;i<FaceFeatureSets;i++)look.features[i]=look.features[i]/Math.Max(1e-4f,total)*MaxFaceWeight;
            return look;
        }

        static int Pick(Rng rng,int[] weights)
        {
            int total=0;foreach(int w in weights)total+=w;
            int pick=rng.Range(total);
            for(int i=0;i<weights.Length;i++){if(pick<weights[i])return i;pick-=weights[i];}
            return 0;
        }
        static float Clamp01(float v)=>v<0?0:v>1?1:v;

        // splitmix64 à graine (identifiant du joueur) : jamais UnityEngine/System.Random.
        sealed class Rng
        {
            ulong state;
            public Rng(string key){ulong h=14695981039346656037UL;foreach(char c in key)h=unchecked((h^c)*1099511628211UL);state=h;}
            ulong Next(){unchecked{state+=0x9E3779B97F4A7C15UL;ulong z=state;z=(z^(z>>30))*0xBF58476D1CE4E5B9UL;z=(z^(z>>27))*0x94D049BB133111EBUL;return z^(z>>31);}}
            public float Unit()=>(Next()>>40)/16777216f;
            public float Signed()=>Unit()*2-1;
            public int Range(int count)=>(int)(Unit()*count)%Math.Max(1,count);
        }
    }
}
