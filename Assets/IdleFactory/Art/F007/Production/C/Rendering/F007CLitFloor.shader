// F007 T626, Direction C, owner decision G2 (lit floor): the floor sprite shader of look C for the Universal renderer. The floor art is multiplied by the cool ambient and the dusk key light
// (fixed ground normal) and, in the lamp variant, by the warm lamp pool (at most four per-pixel lights). A floor chunk outside every lamp's reach sets _LampsOn to 0 (a uniform branch skips the light loop, no second shader variant):
// a lamp beyond its range adds exactly zero, so the variant switch at a chunk edge shows no seam (see reviews/directions/C-first-machine.md, "Lit floor design").
// Mirrors "Universal Render Pipeline/2D/Sprite-Unlit-Default" (one forward pass, alpha blend, SRP Batcher compatible). Variants: 2 (_ADDITIONAL_LIGHTS off or on).
Shader "IdleFactory/F007/CLitFloor"
{
    Properties
    {
        _MainTex ("Sprite Texture", 2D) = "white" {}
        [HideInInspector] _Color ("Tint", Color) = (1, 1, 1, 1)
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1, 1, 1, 1)
        _AmbientColor ("Baked cool ambient", Color) = (0.55, 0.58, 0.68, 1)
        _GroundNormal ("Ground normal (world)", Vector) = (0, 0.866, -0.5, 0)
        _Wear ("Wear (value share of the wide soft patches that never repeat with the tile)", Range(0, 0.15)) = 0.028
        _DeckGain ("Deck gain (R1, T655: per-channel scale of the lit deck, so the deck sits in the WB ground band, value and hue)", Color) = (1, 1, 1, 1)
        _LampsOn ("Read the lamp loop (1 for a chunk that a lamp reaches, 0 for the cheap key-and-ambient chunks)", Range(0, 1)) = 0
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
            Name "ForwardLitFloor"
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
                half4 _DeckGain;
                half _LampsOn;
                half _Wear;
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

            // sin(x) to within 0.002, without the sine unit: the floor fills the screen, so six real sines per pixel were a measurable share of the frame on a phone (T685). In full precision: with half the patches got hard, jagged edges in the shaders of the Android target on a desktop GPU (the exact cause is not known).
            float Wave(float x)
            {
                float t = frac(x * 0.15915494) * 2.0 - 1.0;
                float y = -4.0 * t * (1.0 - abs(t));
                return y * (0.775 + 0.225 * abs(y));
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 texel = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                texel.a = saturate(texel.a * 2.0h); // the filter mixes the empty atlas margin into the last half texel of a tile; without this a hairline shows where two tiles meet
                texel *= input.color;
                half3 normal = normalize(_GroundNormal.xyz);

                // Wide soft patches in world space, so the bare deck does not show the period of its tile.
                float2 p = input.positionWS.xy;
                float wear = Wave(p.x * 0.83 + 1.7 * Wave(p.y * 0.47 + 0.6)) * Wave(p.y * 0.71 + 1.9 * Wave(p.x * 0.39)) + 0.6 * Wave(p.x * 1.61 + p.y * 1.13 + 2.3 * Wave(p.y * 0.87 - p.x * 0.29));
                texel.rgb *= 1.0h + _Wear * (half)wear;

                Light mainLight = GetMainLight();
                half3 lit = mainLight.color * saturate(dot(normal, mainLight.direction));

                #if defined(_ADDITIONAL_LIGHTS)
                    // A uniform branch (coherent over a chunk): the key-only chunks skip the loop without a second shader variant.
                    [branch] if (_LampsOn > 0.5h)
                    {
                        uint lightCount = GetAdditionalLightsCount();
                        for (uint index = 0u; index < lightCount; ++index)
                        {
                            Light lamp = GetAdditionalLight(index, input.positionWS);
                            lit += lamp.color * (saturate(dot(normal, lamp.direction)) * lamp.distanceAttenuation);
                        }
                    }
                #endif

                half3 colour = texel.rgb * (_AmbientColor.rgb + lit) * _DeckGain.rgb;
                return half4(colour, texel.a);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
