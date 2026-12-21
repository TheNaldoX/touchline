// Peau des joueurs (Touchline) : éclairage PBR d'URP (même entrée et mêmes passes que
// Universal Render Pipeline/Lit, donc compatible SRP Batcher, ombres et profondeur), plus
// une diffusion sous la surface approchée peu coûteuse :
//  - éclairage « enveloppé » teinté de rouge sur la lumière principale (adoucit le terminateur),
//  - léger contre-jour sur les bords fins (oreilles, nez) quand la lumière est derrière.
// Aucun échantillon de texture en plus de Lit. Constantes nommées ci-dessous.
Shader "Touchline/PlayerSkin"
{
    Properties
    {
        [MainTexture] _BaseMap("Albedo", 2D) = "white" {}
        [MainColor] _BaseColor("Color", Color) = (1,1,1,1)
        _Cutoff("Alpha Cutoff", Range(0.0, 1.0)) = 0.5
        _Smoothness("Smoothness", Range(0.0, 1.0)) = 0.3
        _Metallic("Metallic", Range(0.0, 1.0)) = 0.0
        _SpecColor("Specular", Color) = (0.2, 0.2, 0.2)
        _BumpScale("Scale", Float) = 1.0
        _OcclusionStrength("Strength", Range(0.0, 1.0)) = 1.0
        [HDR] _EmissionColor("Color", Color) = (0,0,0)
        _DetailAlbedoMapScale("Scale", Range(0.0, 2.0)) = 1.0
        _DetailNormalMapScale("Scale", Range(0.0, 2.0)) = 1.0
        [NoScaleOffset] _BumpMap("Normal Map", 2D) = "bump" {}
        _DetailAlbedoMap("Detail Albedo", 2D) = "linearGrey" {}
        [NoScaleOffset] _DetailNormalMap("Detail Normal Map", 2D) = "bump" {}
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
            #pragma fragment SkinPassFragment

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma shader_feature_local _NORMALMAP
            #pragma shader_feature_local_fragment _DETAIL_MULX2
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"

            // Diffusion sous la peau (valeurs sans unité, 0–1).
            #define SKIN_WRAP 0.45                              // part d'éclairage enveloppé au-delà du terminateur
            #define SKIN_SCATTER half3(0.55, 0.16, 0.08)       // teinte de la lumière diffusée (rouge sang)
            #define SKIN_SCATTER_STRENGTH 0.65
            #define SKIN_BACKLIGHT 0.28                         // contre-jour sur les bords fins
            #define SKIN_BACKLIGHT_POWER 3.0
            #define SKIN_SHADOW_SOFTEN 0.35                     // la diffusion éclaire un peu l'ombre propre
            #define GROUND_AO 0.7                               // luminosité au ras du sol (ombre de contact)
            #define GROUND_AO_HEIGHT 0.5                        // m

            void SkinPassFragment(Varyings input, out half4 outColor : SV_Target0)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                SurfaceData surfaceData;
                InitializeStandardLitSurfaceData(input.uv, surfaceData);
                InputData inputData;
                InitializeInputData(input, surfaceData.normalTS, inputData);

                half4 color = UniversalFragmentPBR(inputData, surfaceData);
                color.rgb *= lerp(GROUND_AO, 1.0h, saturate(inputData.positionWS.y / GROUND_AO_HEIGHT));

                Light mainLight = GetMainLight(inputData.shadowCoord, inputData.positionWS, inputData.shadowMask);
                half nDotL = dot(inputData.normalWS, mainLight.direction);
                half wrapped = saturate((nDotL + SKIN_WRAP) / (1.0 + SKIN_WRAP)) - saturate(nDotL);
                half shadow = lerp(mainLight.shadowAttenuation, 1.0, SKIN_SHADOW_SOFTEN);
                half3 light = mainLight.color * (mainLight.distanceAttenuation * shadow);
                half3 scatter = surfaceData.albedo * SKIN_SCATTER * (SKIN_SCATTER_STRENGTH * wrapped);
                half rim = pow(saturate(1.0 - dot(inputData.normalWS, inputData.viewDirectionWS)), SKIN_BACKLIGHT_POWER);
                half behind = saturate(dot(-inputData.viewDirectionWS, mainLight.direction));
                scatter += surfaceData.albedo * SKIN_SCATTER * (SKIN_BACKLIGHT * rim * behind);
                color.rgb += scatter * light;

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
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitDepthNormalsPass.hlsl"
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}
