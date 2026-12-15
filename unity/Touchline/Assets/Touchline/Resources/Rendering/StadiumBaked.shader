// Stade précalculé (Touchline) : le stade Blender (Resources/Models/StadiumBowl) est statique ; son
// éclairage (soleil, ciel, rebonds, ombre douce du toit ; le soir : projecteurs) est cuit par Cycles dans
// une lightmap par ambiance (tools/Blender/make_stadium_bowl.py). Couleur = texture (UV1) × lightmap (UV2)
// × _LightRange, puis brouillard. Aucune lumière temps réel : moins cher que Lit sur téléphone.
// Ombres portées et profondeur : passes de Lit (même géométrie, sans découpe alpha).
Shader "Touchline/StadiumBaked"
{
    Properties
    {
        [MainTexture] _BaseMap("Albedo", 2D) = "white" {}
        [MainColor] _BaseColor("Color", Color) = (1,1,1,1)
        _LightMap("Lightmap (UV2)", 2D) = "grey" {}
        _LightRange("Lightmap range", Float) = 3.0
        _Exposure("Exposure", Float) = 1.0
        _Cutoff("Alpha Cutoff", Range(0.0, 1.0)) = 0.5
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        LOD 100

        Pass
        {
            Name "StadiumBaked"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_LightMap); SAMPLER(sampler_LightMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _LightRange;
                half _Exposure;
                half _Cutoff;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; float2 lightmapUV : TEXCOORD1; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float2 lightmapUV : TEXCOORD1; half fog : TEXCOORD2; };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.lightmapUV = input.lightmapUV;
                output.fog = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb * _BaseColor.rgb;
                half3 light = SAMPLE_TEXTURE2D(_LightMap, sampler_LightMap, input.lightmapUV).rgb * (_LightRange * _Exposure);
                return half4(MixFog(albedo * light, input.fog), 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
