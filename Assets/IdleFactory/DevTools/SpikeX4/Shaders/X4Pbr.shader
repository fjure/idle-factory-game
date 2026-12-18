Shader "IdleFactory/Spike/X4/Pbr"
{
    // F007-X4 art slice (SPIKE ONLY, DevTools). Stylized PBR: URP's BRDF (InitializeBRDFData / LightingPhysicallyBased / GlobalIllumination) on hand-tuned baked maps.
    // Inputs and depth passes: X4Common.hlsl. Lit by the main light (with shadows) and per-pixel additional lights (forward).
    Properties
    {
        _BaseMap ("Albedo", 2D) = "white" {}
        [Normal] _NormalMap ("Normal", 2D) = "bump" {}
        _OrmMap ("AO Rough Metal", 2D) = "white" {}
        _EmissionMap ("Emission", 2D) = "black" {}
        _NormalStrength ("Normal strength", Range(0, 2)) = 1
        _AOStrength ("AO strength", Range(0, 1)) = 1
        _EmissionStrength ("Emission strength", Range(0, 4)) = 1
        _ShadowTint ("Shadow tint", Color) = (0.62, 0.56, 0.66, 1)
        _RimColor ("Rim", Color) = (1, 0.86, 0.66, 1)
        _SkyColor ("Sky ambient", Color) = (0.66, 0.66, 0.70, 1)
        _GroundColor ("Ground ambient", Color) = (0.42, 0.36, 0.31, 1)
        _Params ("Style params", Vector) = (1.0, 0, 0, 0)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex X4Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma shader_feature_local_fragment _ _X4_NO_NORMAL
            #pragma shader_feature_local_fragment _ _X4_NO_ORM
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "X4Common.hlsl"

            // URP physically based BRDF on the baked maps; ambient from the scene SH (trilight), _Params.x = ambient boost
            half4 Frag(Varyings i) : SV_Target
            {
                X4Surface s = X4Sample(i);
                BRDFData brdf;
                half alpha = 1.0h;
                InitializeBRDFData(s.albedo, s.metal, half3(0, 0, 0), 1.0h - s.rough, alpha, brdf);
                Light m = X4MainLight(s.positionWS);
                // indirect: scene SH for diffuse, the same sky/ground gradient as the other styles for specular (the slice has no reflection probe)
                half3 r = reflect(-s.viewWS, s.normalWS);
                half3 envSpec = lerp(_GroundColor.rgb, _SkyColor.rgb, saturate(r.y * 0.5 + 0.5)) * 1.1;
                half fres = Pow4(1.0h - saturate(dot(s.normalWS, s.viewWS)));
                half3 c = EnvironmentBRDF(brdf, SampleSH(s.normalWS) * _Params.x, envSpec, fres) * s.ao;
                c += LightingPhysicallyBased(brdf, m, s.normalWS, s.viewWS);
            #if defined(_ADDITIONAL_LIGHTS)
                uint n = GetAdditionalLightsCount();
                for (uint li = 0u; li < n; ++li)
                {
                    Light a = GetAdditionalLight(li, s.positionWS);
                    c += LightingPhysicallyBased(brdf, a, s.normalWS, s.viewWS);
                }
            #endif
                return half4(c + s.emission, 1);
            }

            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0
            HLSLPROGRAM
            #pragma vertex X4ShadowVert
            #pragma fragment X4NullFrag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "X4Common.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma vertex X4DepthVert
            #pragma fragment X4NullFrag
            #include "X4Common.hlsl"
            ENDHLSL
        }
    }
}
