// F007 T626, Direction C (brief C section 7): the clay-frame shader. The model reference of the flaw tag: the exact exported mesh in the same pose, camera and scale with one flat neutral grey,
// no ramp, no rim, no emissive, no lamps, no shadow. One variant. Dev diagnostics only; nothing in a release build references it.
Shader "IdleFactory/F007/CClay"
{
    Properties
    {
        _ClayColor ("Clay colour (one flat neutral grey)", Color) = (0.5, 0.5, 0.5, 1)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "ForwardClay"
            Tags { "LightMode" = "UniversalForward" }

            Cull Back
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _ClayColor;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                return half4(_ClayColor.rgb, 1.0h);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
