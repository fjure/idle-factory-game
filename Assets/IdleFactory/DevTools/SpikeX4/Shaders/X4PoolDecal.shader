Shader "IdleFactory/Spike/X4/PoolDecal"
{
    Properties
    {
        [NoScaleOffset] _BaseMap ("Pool profile", 2D) = "black" {}
        _PoolColor ("Pool color", Color) = (1,1,1,1)
        _Gain ("Pool gain", Float) = 1
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }

        Pass
        {
            Name "PoolDecal"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Blend DstColor One
            ZWrite Off
            ZTest LEqual
            Cull Off
            Offset -2, -2

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _PoolColor;
                half _Gain;
            CBUFFER_END

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half mask = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).r;
                return half4(_PoolColor.rgb * (_Gain * mask), 0);
            }
            ENDHLSL
        }
    }
}
