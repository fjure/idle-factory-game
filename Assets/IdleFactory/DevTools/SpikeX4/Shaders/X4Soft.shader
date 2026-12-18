Shader "IdleFactory/Spike/X4/Soft"
{
    // F007-X4 art slice (SPIKE ONLY, DevTools). Soft stylized: wrapped diffuse, hemispheric ambient, tinted soft shadows, gentle GGX highlight and a warm sheen.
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
        _Params ("Style params", Vector) = (0.45, 0.32, 0.25, 0.6)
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

            // _Params: x wrap, y shadow lift, z sheen strength, w specular strength
            half3 SoftLight(X4Surface s, Light l, half atten)
            {
                half ndl = dot(s.normalWS, l.direction);
                half wrap = saturate((ndl + _Params.x) / (1.0 + _Params.x));
                half sh = lerp(_Params.y, 1.0, atten);
                half3 diffuse = s.albedo * (1.0 - 0.6 * s.metal) * wrap * wrap * lerp(_ShadowTint.rgb, 1.0, sh) * sh;
                half3 h = normalize(l.direction + s.viewWS);
                half r2 = max(0.08, s.rough * s.rough);
                half nh = saturate(dot(s.normalWS, h));
                half d = nh * nh * (r2 * r2 - 1.0) + 1.0;
                half spec = (r2 * r2) / (4.0 * d * d) * saturate(ndl) * sh;
                half3 specCol = lerp(half3(0.04, 0.04, 0.04), s.albedo, s.metal);
                return l.color * (diffuse + min(spec, 4.0) * specCol * _Params.w);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                X4Surface s = X4Sample(i);
                Light m = X4MainLight(s.positionWS);
                half hemi = s.normalWS.y * 0.5 + 0.5;
                half3 amb = lerp(_GroundColor.rgb, _SkyColor.rgb, hemi * hemi) * s.albedo * (1.0 - 0.45 * s.metal);
                half3 c = amb + SoftLight(s, m, m.shadowAttenuation * m.distanceAttenuation);
            #if defined(_ADDITIONAL_LIGHTS)
                uint n = GetAdditionalLightsCount();
                for (uint li = 0u; li < n; ++li)
                {
                    Light a = GetAdditionalLight(li, s.positionWS);
                    c += SoftLight(s, a, a.distanceAttenuation * a.shadowAttenuation);
                }
            #endif
                c *= s.ao;
                half fres = pow(1.0 - saturate(dot(s.normalWS, s.viewWS)), 4.0);
                c += fres * _RimColor.rgb * _Params.z * s.ao * saturate(s.normalWS.y + 0.6);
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
