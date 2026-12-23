// Soft round puffs of steam and a glow of hot metal, without a texture: every quad carries its round shape in its coordinates (-1 to 1) and its premultiplied colour in its vertices. A puff covers what is behind it, a glow
// (alpha 0) only adds light. One material and one mesh for the whole site (F007VapourView).
Shader "IdleFactory/F007/Vapour"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }

        Pass
        {
            Name "Vapour"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Blend One OneMinusSrcAlpha, Zero One
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float3 positionOS : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                half2 uv : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.color = input.color;
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half rim = saturate(1.0h - dot(input.uv, input.uv));
                half4 color = input.color * (rim * rim * (3.0h - 2.0h * rim));
                color.rgb *= 1.0h + color.a * 0.35h * (input.uv.y - input.uv.x); // the light of the site falls from the upper left
                return color;
            }
            ENDHLSL
        }
    }
}
