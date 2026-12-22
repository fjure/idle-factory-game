// F007 T626, Direction C (brief C section 7, amended by T648): the clay-frame shader. The model reference of the flaw tag: the exact exported mesh in the same pose, camera and
// scale in neutral lit clay. One untextured grey albedo, plain Lambert from the key (main) light plus the scene ambient, both reduced to their luminance so the clay stays
// neutral grey: the frame shows form (light and shade separation) and nothing of the C look. No ramp, no rim, no emissive, no lamps (additional lights), no shadow.
// One variant (no keywords). Dev diagnostics only; nothing in a release build references it.
Shader "IdleFactory/F007/CClay"
{
    Properties
    {
        _ClayColor ("Clay colour (neutral grey albedo)", Color) = (0.75, 0.75, 0.75, 1)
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _ClayColor;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half3  normalWS   : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.normalWS = half3(TransformObjectToWorldNormal(input.normalOS));
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                const half3 luma = half3(0.2126h, 0.7152h, 0.0722h);
                half3 normal = normalize(input.normalWS);
                Light mainLight = GetMainLight();
                half key = dot(mainLight.color, luma) * saturate(dot(normal, mainLight.direction));
                half ambient = dot(max(SampleSH(normal), 0.0h), luma);
                return half4(_ClayColor.rgb * (key + ambient), 1.0h);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
