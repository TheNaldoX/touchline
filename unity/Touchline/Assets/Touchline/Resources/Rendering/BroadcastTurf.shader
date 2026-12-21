// Pelouse « retransmission » (Touchline) : éclairage PBR d'URP identique à Lit (mêmes passes,
// SRP Batcher, ombres, brouillard), carte de normales et détail ×2 toujours actifs, plus :
//  - anti-répétition : le détail relu à grande échelle module l'albédo (1 lecture de texture),
//  - tonte vue de la caméra : chaque bande de 10,5 m est couchée vers +x ou −x ; la bande couchée
//    vers la caméra paraît plus sombre, l'autre plus claire (les bandes changent avec l'angle),
//  - éclat rasant : vers le fond du terrain, l'herbe renvoie le ciel (pelouse plus claire et
//    moins saturée au loin, comme à la télévision) et un reflet doux en contre-jour.
// Quelques opérations par pixel, aucune passe ni appel de rendu en plus.
Shader "Touchline/BroadcastTurf"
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
            #pragma fragment BroadcastTurfFragment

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

            #define TURF_STRIPE_WIDTH 10.5      // m, comme PitchTurf.StripeWidth
            #define TURF_MACRO_SCALE 0.137      // échelle de la seconde lecture du détail (≈ 12,8 m par motif)
            #define TURF_DETAIL_MEAN_INV 4.8h   // 1 / albédo moyen linéaire du détail
            #define TURF_GAIN 1.06h             // albédo plus clair (plan rapproché de jour moins sombre)
            #define TURF_RICHNESS 1.0h         // saturation de l'herbe autour de sa luminance
            #define TURF_MACRO_STRENGTH 0.4    // part de cette lecture dans l'albédo (plus fort : taches de 13 m qui brouillent les bandes de 10,5 m)
            #define TURF_MOW 0.045               // ± luminosité selon le sens de tonte vu de la caméra (renforce les bandes de base vues de la tribune principale ; 0,10 doublait l'écart des couleurs de base)
            #define TURF_PLAQUE_SCALE 0.05      // échelle de la lecture de grande échelle (≈ 35 m par motif)
            #define TURF_PLAQUE_STRENGTH 0.35   // part de cette lecture dans l'albédo
            #define TURF_DAMP_GLOSS 0.35        // brillance ajoutée par unité de motif au-dessus de la moyenne
            #define TURF_GRAZING_POWER 3.0
            #define TURF_GRAZING 0.2           // ciel renvoyé à incidence rasante (× albédo éclairci) ; plus fort, voile gris qui effaçait les bandes
            #define TURF_SHEEN 0.10             // reflet doux du soleil en contre-jour
            #define TURF_SHEEN_POWER 4.0

            void BroadcastTurfFragment(Varyings input, out half4 outColor : SV_Target0)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                SurfaceData surfaceData;
                InitializeStandardLitSurfaceData(input.uv, surfaceData);
                float2 macroUv = input.uv * _DetailAlbedoMap_ST.xy * TURF_MACRO_SCALE + 0.37;
                // Détail gris moyen (sRGB 126 ≈ 0,21 linéaire) : rapporté à 1 en moyenne (unity_ColorSpaceDouble n'existe pas en URP).
                half macro = SAMPLE_TEXTURE2D(_DetailAlbedoMap, sampler_DetailAlbedoMap, macroUv).g * TURF_DETAIL_MEAN_INV;
                surfaceData.albedo *= lerp(1.0h, macro, TURF_MACRO_STRENGTH);
                // Plaques de grande échelle (~35 m) : relit le détail très étiré (1 lecture), casse l'uniformité des bandes.
                half plaque = SAMPLE_TEXTURE2D(_DetailAlbedoMap, sampler_DetailAlbedoMap, input.uv * _DetailAlbedoMap_ST.xy * TURF_PLAQUE_SCALE + 0.71).g * TURF_DETAIL_MEAN_INV;
                surfaceData.albedo *= lerp(1.0h, plaque, TURF_PLAQUE_STRENGTH);
                // Humidité : les zones claires du motif de grande échelle renvoient un peu plus de lumière (rosée, herbe plus lisse).
                surfaceData.smoothness = saturate(surfaceData.smoothness + max(macro - 1.0h, 0.0h) * TURF_DAMP_GLOSS);
                // Vert « retransmission » : herbe un peu plus claire et plus riche (saturation autour de la luminance), sans fluo.
                half albedoLuma = dot(surfaceData.albedo, half3(0.2126h, 0.7152h, 0.0722h));
                surfaceData.albedo = max(lerp(albedoLuma.xxx, surfaceData.albedo, TURF_RICHNESS) * TURF_GAIN, 0.0h);

                InputData inputData;
                InitializeInputData(input, surfaceData.normalTS, inputData);
                // Ambiance (harmoniques sphériques : ciel ou sondes de lumière du joueur) : InitializeInputData ne la remplit plus depuis URP 17.
                inputData.bakedGI = SampleSH(inputData.normalWS);
                float band = floor((input.positionWS.x + 52.5) / TURF_STRIPE_WIDTH);
                half lay = fmod(band, 2.0) < 0.5 ? 1.0h : -1.0h;
                // Tondeuse menée d'une touche à l'autre (axe z) : brins couchés vers +z ou −z. Bande paire (plus claire à la base)
                // couchée à l'opposé de la tribune principale (+z) : plus claire encore vue de là, inversée vue du côté opposé.
                half2 toCamera = normalize(inputData.viewDirectionWS.xz + 1e-4);
                surfaceData.albedo *= 1.0h + TURF_MOW * lay * abs(toCamera.y); // vue du côté opposé : bandes gardées (sinon annulées par la tonte)

                half4 color = UniversalFragmentPBR(inputData, surfaceData);

                Light mainLight = GetMainLight(inputData.shadowCoord, inputData.positionWS, inputData.shadowMask);
                half grazing = pow(1.0h - saturate(dot(inputData.normalWS, inputData.viewDirectionWS)), TURF_GRAZING_POWER);
                half luma = max(dot(surfaceData.albedo, half3(0.2126h, 0.7152h, 0.0722h)), 1e-3h);
                half3 tint = lerp(surfaceData.albedo / luma, 1.0h, 0.3h) * luma; // même clarté, couleur à peine adoucie
                half3 sky = min(SampleSH(half3(0.0h, 1.0h, 0.0h)), 1.0h); // ciel HDRI intense : borné
                half back = pow(saturate(dot(-inputData.viewDirectionWS, mainLight.direction)), TURF_SHEEN_POWER);
                half sun = mainLight.distanceAttenuation * mainLight.shadowAttenuation;
                color.rgb += grazing * (tint * sky * TURF_GRAZING + mainLight.color * (sun * back * TURF_SHEEN) * lerp(tint / luma, 1.0h, 0.5h) * 0.1h);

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
