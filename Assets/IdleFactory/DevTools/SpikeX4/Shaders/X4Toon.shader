Shader "IdleFactory/Spike/X4/Toon"
{
    // F007-X4 art slice (SPIKE ONLY, DevTools). Refined toon: two soft-edged bands with a tinted shadow colour, cast shadows, baked AO and normal detail, stepped highlight, top rim.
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
        _Params ("Style params", Vector) = (0.05, 0.09, 0.35, 0.35)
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

            // _Params: x band centre, y band half-width, z rim strength, w highlight strength
            half3 Band(X4Surface s, Light l, half3 lit, half atten)
            {
                half ndl = dot(s.normalWS, l.direction) * atten;
                half t = smoothstep(_Params.x - _Params.y, _Params.x + _Params.y, ndl);
                half3 h = normalize(l.direction + s.viewWS);
                half gloss = smoothstep(0.86, 0.9, dot(s.normalWS, h) * (1.0 - 0.5 * s.rough)) * (1.0 - s.rough) * _Params.w;
                return l.color * (lit * t + gloss * t);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                X4Surface s = X4Sample(i);
                Light m = X4MainLight(s.positionWS);
                half3 shade = s.albedo * _ShadowTint.rgb;
                half3 c = shade * lerp(_GroundColor.rgb, _SkyColor.rgb, s.normalWS.y * 0.5 + 0.5) * 1.05;
                c += Band(s, m, s.albedo * 0.92 - shade * 0.5, m.shadowAttenuation * m.distanceAttenuation);
            #if defined(_ADDITIONAL_LIGHTS)
                uint n = GetAdditionalLightsCount();
                for (uint li = 0u; li < n; ++li)
                {
                    Light a = GetAdditionalLight(li, s.positionWS);
                    c += Band(s, a, s.albedo, a.distanceAttenuation * a.shadowAttenuation);
                }
            #endif
                c *= s.ao;
                half rim = smoothstep(0.62, 0.72, 1.0 - saturate(dot(s.normalWS, s.viewWS))) * saturate(s.normalWS.y + 0.4);
                c += rim * _RimColor.rgb * _Params.z * s.ao;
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
