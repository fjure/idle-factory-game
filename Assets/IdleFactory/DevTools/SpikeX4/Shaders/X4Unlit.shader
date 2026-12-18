Shader "IdleFactory/Spike/X4/Unlit"
{
    // F007-X5 isolation (SPIKE ONLY, DevTools): unlit albedo, the floor of "material complexity" (geometry, one texture fetch, no lighting, no shadow receive).
    Properties
    {
        _BaseMap ("Albedo", 2D) = "white" {}
        [Normal] _NormalMap ("Normal (unused)", 2D) = "bump" {}
        _OrmMap ("AO Rough Metal (unused)", 2D) = "white" {}
        _EmissionMap ("Emission (unused)", 2D) = "black" {}
        _NormalStrength ("Normal strength (unused)", Range(0, 2)) = 1
        _AOStrength ("AO strength (unused)", Range(0, 1)) = 1
        _EmissionStrength ("Emission strength (unused)", Range(0, 4)) = 1
        _ShadowTint ("Shadow tint (unused)", Color) = (0.62, 0.56, 0.66, 1)
        _RimColor ("Rim (unused)", Color) = (1, 0.86, 0.66, 1)
        _SkyColor ("Sky ambient (unused)", Color) = (0.66, 0.66, 0.70, 1)
        _GroundColor ("Ground ambient (unused)", Color) = (0.42, 0.36, 0.31, 1)
        _Params ("Style params (unused)", Vector) = (0.45, 0.32, 0.25, 0.6)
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
            #include "X4Common.hlsl"

            half4 Frag(Varyings i) : SV_Target
            {
                return half4(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb, 1);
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
