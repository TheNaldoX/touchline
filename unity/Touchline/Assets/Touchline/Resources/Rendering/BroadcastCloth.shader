// Tissus des joueurs (Touchline) : éclairage PBR d'URP identique à Lit (mêmes passes, SRP Batcher,
// ombres), carte de normales de plis et maille de détail toujours actives, plus un éclairage de
// contour façon retransmission : les bords de la silhouette captent le ciel et, en contre-jour, la
// lumière principale. Le joueur se détache du gazon sans lumière ni passe supplémentaire.
Shader "Touchline/BroadcastCloth"
{
    Properties
    {
        [MainTexture] _BaseMap("Albedo", 2D) = "white" {}
        [MainColor] _BaseColor("Color", Color) = (1,1,1,1)
        _BumpMap("Normal Map", 2D) = "bump" {}
        _DetailMask("Detail Mask", 2D) = "white" {}
        _DetailAlbedoMap("Detail Albedo x2", 2D) = "linearGrey" {}
        _DetailNormalMap("Detail Normal Map", 2D) = "bump" {}
        _Cutoff("Alpha Cutoff", Range(0.0, 1.0)) = 0.5
        _Smoothness("Smoothness", Range(0.0, 1.0)) = 0.3
        _Metallic("Metallic", Range(0.0, 1.0)) = 0.0
        _SpecColor("Specular", Color) = (0.2, 0.2, 0.2)
        _BumpScale("Scale", Float) = 1.0
        _OcclusionStrength("Strength", Range(0.0, 1.0)) = 1.0
        [HDR] _EmissionColor("Color", Color) = (0,0,0)
        _DetailAlbedoMapScale("Scale", Range(0.0, 2.0)) = 1.0
        _DetailNormalMapScale("Scale", Range(0.0, 2.0)) = 1.0
        _Parallax("Scale", Range(0.005, 0.08)) = 0.005
        _ClearCoatMask("Clear Coat Mask", Float) = 0.0
        _ClearCoatSmoothness("Clear Coat Smoothness", Float) = 0.0
        _Surface("__surface", Float) = 0.0
        _Cull("__cull", Float) = 2.0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        LOD 300

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex LitPassVertex
            #pragma fragment BroadcastClothFragment

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #define _NORMALMAP 1
            #define _DETAIL_MULX2 1
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"

            #define RIM_POWER 3.0       // finesse du liseré (bords seulement)
            #define RIM_SKY 0.6        // part de l'ambiance du ciel sur le bord
            #define RIM_SUN 0.55        // part de la lumière principale (maximale en contre-jour)
            #define RIM_WHITE 0.35      // le liseré tire vers le blanc (tissu satiné)
            #define GROUND_AO 0.62      // luminosité au ras du sol (ombre de contact sur chaussettes et jambes)
            #define GROUND_AO_HEIGHT 0.55 // m au-dessus de la pelouse où l'occlusion s'efface
            #define FORM_SHADE 0.30     // assombrissement des faces tournees vers le sol (dessous des bras, bas du maillot et du short) : volume lisible a la distance de jeu, sans texture ni passe en plus
            #define GRASS_STAIN 0.16    // part de tache d'herbe sur le bas des chaussettes
            #define GRASS_STAIN_HEIGHT 0.30 // m
            #define GRASS_STAIN_COLOR half3(0.10, 0.17, 0.05)

            void BroadcastClothFragment(Varyings input, out half4 outColor : SV_Target0)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                SurfaceData surfaceData;
                InitializeStandardLitSurfaceData(input.uv, surfaceData);
                InputData inputData;
                InitializeInputData(input, surfaceData.normalTS, inputData);
                // Ambiance (harmoniques sphériques : ciel ou sondes de lumière du joueur) : InitializeInputData ne la remplit plus depuis URP 17.
                inputData.bakedGI = SampleSH(inputData.normalWS);
                half low = saturate(inputData.positionWS.y / GRASS_STAIN_HEIGHT);
                surfaceData.albedo = lerp(GRASS_STAIN_COLOR * 0.5h + surfaceData.albedo * 0.5h, surfaceData.albedo, saturate(1.0h - GRASS_STAIN * (1.0h - low) * 3.0h));
                half4 color = UniversalFragmentPBR(inputData, surfaceData);
                color.rgb *= lerp(GROUND_AO, 1.0h, saturate(inputData.positionWS.y / GROUND_AO_HEIGHT));
                color.rgb *= 1.0h - FORM_SHADE * saturate(-inputData.normalWS.y);

                Light mainLight = GetMainLight(inputData.shadowCoord, inputData.positionWS, inputData.shadowMask);
                half rim = pow(1.0h - saturate(dot(inputData.normalWS, inputData.viewDirectionWS)), RIM_POWER);
                half behind = saturate(dot(-inputData.viewDirectionWS, mainLight.direction) * 0.5h + 0.5h);
                half3 light = SampleSH(inputData.normalWS) * RIM_SKY + mainLight.color * (mainLight.distanceAttenuation * behind * RIM_SUN);
                color.rgb += light * rim * lerp(surfaceData.albedo, 1.0h, RIM_WHITE);

                color.rgb = MixFog(color.rgb, inputData.fogCoord);
                color.a = 1.0;
                outColor = color;
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull Back

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthOnlyPass.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex DepthNormalsVertex
            #pragma fragment DepthNormalsFragment
            #pragma multi_compile_instancing
            #define _NORMALMAP 1
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitDepthNormalsPass.hlsl"
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}
