// F007 T625 (C1 feasibility spike): a minimal 3-band toon shader with a cool rim for the one-machine spike mesh. Dev-only: nothing in a release
// build references it. It is NOT the production C shader (T626 owns the ramp texture, the per-material rows and the emissive mask); it exists to
// measure what the C brief section 3 needs from the renderer: SRP Batcher compatibility, Forward with no depth/opaque texture, the main light plus
// at most 4 per-pixel additional lights (the lamp cap), and a variant count of at most 2.
//
// Variants: one keyword (_ADDITIONAL_LIGHTS) in the forward pass = 2 variants. No shadow, fog, lightmap, instancing or depth/normals pass.
// SRP Batcher: every material property sits in one UnityPerMaterial constant buffer.
Shader "IdleFactory/F007/C1SpikeToon"
{
    Properties
    {
        _BaseColor ("Base colour (multiplied by the vertex colour)", Color) = (1, 1, 1, 1)
        _AmbientColor ("Baked cool ambient", Color) = (0.20, 0.23, 0.30, 1)
        _RimColor ("Rim colour (WB fill hue 218)", Color) = (0.55, 0.66, 0.90, 1)
        _Thresholds ("Band thresholds (mid, light, edge softness)", Vector) = (0.15, 0.55, 0.02, 0)
        _Bands ("Band values (shade, mid, light)", Vector) = (0.40, 0.70, 1.00, 0)
        _RimParams ("Rim (power, strength)", Vector) = (3.0, 0.45, 0, 0)
    }

    SubShader
    {
        // Opaque by default. The sorting spike (route b) moves the material to the transparent queue (renderQueue 3000) with ZWrite on, which keeps
        // it opaque (no blending) but lets the renderer's sorting layer and order place it between the 2D sprites.
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            Cull Back
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _AmbientColor;
                half4 _RimColor;
                half4 _Thresholds;
                half4 _Bands;
                half4 _RimParams;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                half4  color      : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3  normalWS   : TEXCOORD1;
                half4  color      : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs positions = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = positions.positionCS;
                output.positionWS = positions.positionWS;
                output.normalWS = half3(TransformObjectToWorldNormal(input.normalOS));
                output.color = input.color;
                return output;
            }

            // Three steps with a narrow smoothstep so the edges hold at the phone's fit-all scale (brief section 3).
            half Band(half ndl)
            {
                half soft = max(_Thresholds.z, 0.0001h);
                half mid = smoothstep(_Thresholds.x - soft, _Thresholds.x + soft, ndl);
                half light = smoothstep(_Thresholds.y - soft, _Thresholds.y + soft, ndl);
                return lerp(lerp(_Bands.x, _Bands.y, mid), _Bands.z, light);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half3 normal = normalize(input.normalWS);
                half3 albedo = _BaseColor.rgb * input.color.rgb;

                Light mainLight = GetMainLight();
                half lightBand = Band(saturate(dot(normal, mainLight.direction)));
                half3 lit = mainLight.color * lightBand;

                #if defined(_ADDITIONAL_LIGHTS)
                    // Per-pixel lamps through the same ramp: a lamp reads as a band shift, not as a smooth gradient.
                    uint lightCount = GetAdditionalLightsCount();
                    for (uint index = 0u; index < lightCount; ++index)
                    {
                        Light lamp = GetAdditionalLight(index, input.positionWS);
                        half lampBand = Band(saturate(dot(normal, lamp.direction)) * saturate(lamp.distanceAttenuation * 4.0h));
                        lit += lamp.color * lampBand * lamp.distanceAttenuation;
                    }
                #endif

                half3 viewDir = normalize(GetWorldSpaceViewDir(input.positionWS));
                half rim = pow(saturate(1.0h - dot(normal, viewDir)), _RimParams.x) * _RimParams.y;
                half3 colour = albedo * (_AmbientColor.rgb + lit) + _RimColor.rgb * rim;
                return half4(colour, 1.0h);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
