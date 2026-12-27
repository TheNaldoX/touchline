// Cinématiques pré-calculées (Touchline, tools/Blender/cine) : la vidéo porte deux images côte à côte,
// à gauche le rendu Cycles, à droite le masque de teinte (rouge = couleur principale de l'équipe qui marque,
// vert = couleur secondaire). Les objets à teinter sont rendus en gris neutre ; ici : rendu × couleur.
// _Crop.xy : part de l'image montrée dans la vue (recadrage centré) ; hors de l'image : noir.
Shader "Touchline/CineTint"
{
    Properties
    {
        _MainTex("Video (rendu | masque)", 2D) = "black" {}
        _Primary("Couleur principale", Color) = (1,1,1,1)
        _Secondary("Couleur secondaire", Color) = (1,1,1,1)
        _Crop("Recadrage", Vector) = (1,1,0,0)
        _Gain("Gain des zones teintees", Float) = 1.2
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            fixed4 _Primary, _Secondary;
            float4 _Crop;
            float _Gain;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert(appdata_img v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord; return o; }
            fixed4 frag(v2f i) : SV_Target
            {
                float2 uv = (i.uv - 0.5) * _Crop.xy + 0.5;
                if (uv.x < 0 || uv.x > 1 || uv.y < 0 || uv.y > 1) return fixed4(0, 0, 0, 1);
                fixed3 c = tex2D(_MainTex, float2(uv.x * 0.5, uv.y)).rgb;
                fixed3 m = tex2D(_MainTex, float2(0.5 + uv.x * 0.5, uv.y)).rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                m = LinearToGammaSpace(m); // le masque est une donnée, pas une couleur
                #endif
                // bord commun aux deux moitiés : pas de bavure du rendu dans le masque
                float edge = step(0.004, uv.x) * step(uv.x, 0.996);
                float wp = saturate(m.r * 1.08 - 0.04) * edge, ws = saturate(m.g * 1.08 - 0.04) * edge;
                c *= lerp(fixed3(1, 1, 1), _Primary.rgb * _Gain, wp);
                c *= lerp(fixed3(1, 1, 1), _Secondary.rgb * _Gain, ws);
                return fixed4(c, 1);
            }
            ENDCG
        }
    }
}
