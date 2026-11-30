// F007 T625 (C1 feasibility spike): the "lit floor" variant (owner checkpoint 1: measure a lit floor besides the unlit default).
// A sprite shader for the Universal Renderer that takes the main light and the per-pixel additional lights (the lamps) with a fixed ground normal,
// so the 2D floor reacts to the same lights as the C meshes. Dev-only; the shipped 2D renderer never sees it. It mirrors
// "Universal Render Pipeline/2D/Sprite-Unlit-Default" (one forward pass, premultiplied alpha blend, SRP Batcher compatible) and adds 2 variants
// (_ADDITIONAL_LIGHTS off or on). Sprite tint and flip come from the renderer (unity_SpriteColor), as in the URP sprite shader.
Shader "IdleFactory/F007/C1SpikeLitSprite"
{
    Properties
    {
        _MainTex ("Sprite Texture", 2D) = "white" {}
        [HideInInspector] _Color ("Tint", Color) = (1, 1, 1, 1)
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1, 1, 1, 1)
        _AmbientColor ("Baked cool ambient", Color) = (0.55, 0.58, 0.68, 1)
        _GroundNormal ("Ground normal (world)", Vector) = (0, 0.866, -0.5, 0)
        [MaterialToggle] _ZWrite ("ZWrite", Float) = 0
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }

        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite [_ZWrite]

        Pass
        {
            Name "ForwardLitSprite"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4 _Color;
                half4 _AmbientColor;
                half4 _GroundNormal;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
                half4  color      : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 uv         : TEXCOORD1;
                half4  color      : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs positions = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = positions.positionCS;
                output.positionWS = positions.positionWS;
                output.uv = TRANSFORM_TEX(input.uv, _MainTex);
                output.color = input.color * _Color * unity_SpriteColor;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 texel = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv) * input.color;
                half3 normal = normalize(_GroundNormal.xyz);

                Light mainLight = GetMainLight();
                half3 lit = mainLight.color * saturate(dot(normal, mainLight.direction));

                #if defined(_ADDITIONAL_LIGHTS)
                    uint lightCount = GetAdditionalLightsCount();
                    for (uint index = 0u; index < lightCount; ++index)
                    {
                        Light lamp = GetAdditionalLight(index, input.positionWS);
                        lit += lamp.color * (saturate(dot(normal, lamp.direction)) * lamp.distanceAttenuation);
                    }
                #endif

                half3 colour = texel.rgb * (_AmbientColor.rgb + lit);
                return half4(colour, texel.a);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
