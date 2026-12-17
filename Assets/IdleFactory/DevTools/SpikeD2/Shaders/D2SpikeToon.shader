// F007 D2 Unity spike (SPIKE ONLY, DevTools): a copy of Prototype/C/Rendering/F007CToon.shader with one change, the contact shading of the refined D2 look:
// the mesh carries a baked ambient-occlusion value per face corner in its vertex colour (red channel, ray-cast at export by art-source/f007/spike-d2/d2_spike_build.py),
// and the lit colour (key and lamps, before the shade floor) is multiplied by lerp(1, ao, _AOStrength). Cost against CToon: one COLOR vertex attribute, one interpolator,
// one lerp and one multiply per fragment; the same keyword (_ADDITIONAL_LIGHTS), so the same 2 variants. The spike's metal highlight band is a ramp row (data), not shader code.
// Second change (review 2026-12-17): emissive by colour per texel. _EmissiveTex holds the D2 emissive colour (RGB) and a mask (A) per swatch cell; the final colour is
// lerped toward that colour by mask x _EmissiveIntensity instead of adding _EmissiveColor, so molten metal stays orange, a gauge stays cyan or amber and nothing clips to cream.
// Everything below this header is F007CToon unchanged except the lines marked "D2 spike".
//
// F007 T626, Direction C (brief C section 3): the C toon shader. One ramp (toon) shader for every C mesh, Forward, SRP Batcher compatible, no depth or opaque texture dependency.
//
//  * Three bands plus a sheen window. The diffuse term (N dot L from the key) is quantised into shade, mid and light with narrow smoothsteps (AA edges), thresholds 0.15 and 0.55, and the band
//    value is looked up in the shared ramp texture (one row per material: steel, copper, concrete, cast iron, glass; a mesh selects its row through UV1.x). Column 3 is the copper sheen,
//    a narrow bright window above the light band. The point lamps pass through a stepped lift, so a lamp reads as a band shift and never as a smooth gradient.
//  * The darkest step never goes below _ShadeFloor (relative luminance 0.045, WB 14, as the colour of the final frame: the project is in Gamma colour space, so the value is a display value):
//    shade is pushed to the cool fill, never to black.
//  * Cool rim (fresnel, WB fill hue 218, capped width) on the silhouette side away from the key, weighted per ramp row (alpha of the ramp texel); it is not a state cue.
//  * Emissive: one mask texture per machine (lamp lenses). The intensity is a material property (_EmissiveIntensity, a per-machine material instance keeps SRP Batcher compatibility).
//  * Lamps are read in ground-plane light space: the mesh lies behind the sprite plane at its root depth (S3), so _RootDepth is removed from the fragment position. The floor sprites sit at z = 0, so
//    a lamp at a small negative z lights the floor and the mesh with the same distance maths.
//  * No specular, no shadows, no fog, no lightmaps, no instancing, no depth/normals pass.
//
// Variants: one keyword (_ADDITIONAL_LIGHTS) in the forward pass = 2 variants (the brief allows at most 2).
// SRP Batcher: every material property sits in one UnityPerMaterial constant buffer.
Shader "IdleFactory/DevTools/D2SpikeToon"
{
    Properties
    {
        [NoScaleOffset] _AlbedoTex ("Swatch atlas (albedo)", 2D) = "white" {}
        [NoScaleOffset] _EmissiveTex ("Emissive colour (RGB) and mask (A) per swatch (D2 spike)", 2D) = "black" {}
        [NoScaleOffset] _RampTex ("Shared ramp (rows = materials)", 2D) = "white" {}
        _ShadeFloor ("Shade floor (display space of the Gamma project: relative luminance 0.045, cool)", Color) = (0.2214, 0.2350, 0.2700, 1)
        _RimColor ("Rim colour (WB fill hue 218)", Color) = (0.55, 0.66, 0.90, 1)
        _EmissiveColor ("Emissive colour (WB key hue 42)", Color) = (1.0, 0.62, 0.20, 1)
        _Thresholds ("Band thresholds (mid, light, edge softness, sheen start)", Vector) = (0.15, 0.55, 0.02, 0.66)
        _RimParams ("Rim (fresnel start, softness, strength, key falloff)", Vector) = (0.80, 0.06, 0.55, 2.0)
        _EmissiveIntensity ("Emissive intensity", Range(0, 1)) = 1
        _RampGain ("Ramp gain (R1, T655: the ramp stores band / gain, so a band may brighten the swatch up to this factor; 1 keeps the T626 ramps)", Range(1, 4)) = 1
        _AOStrength ("Baked contact shading strength (D2 spike)", Range(0, 1)) = 0.85
        _RootDepth ("Root depth of this mesh (S3), removed from the fragment position before the lamps are read", Float) = 0
    }

    SubShader
    {
        // Route (b) of the C1 spike: the material is moved to the transparent queue (3000) by the material asset (still opaque: no blending, ZWrite on), so that the renderer's sorting layer and
        // order place the mesh among the sprites.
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

            TEXTURE2D(_AlbedoTex);
            SAMPLER(sampler_AlbedoTex);
            TEXTURE2D(_EmissiveTex);
            SAMPLER(sampler_EmissiveTex);
            TEXTURE2D(_RampTex);
            SAMPLER(sampler_RampTex);

            CBUFFER_START(UnityPerMaterial)
                half4 _ShadeFloor;
                half4 _RimColor;
                half4 _EmissiveColor;
                half4 _Thresholds;
                half4 _RimParams;
                half _EmissiveIntensity;
                half _RampGain;
                float _RootDepth;
                half _AOStrength;   // D2 spike
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uvAlbedo   : TEXCOORD0;
                float2 uvRamp     : TEXCOORD1;
                half4  color      : COLOR;      // D2 spike: baked AO in red
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3  normalWS   : TEXCOORD1;
                float2 uvAlbedo   : TEXCOORD2;
                half   rampRow    : TEXCOORD3;
                half   ao         : TEXCOORD4;  // D2 spike
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs positions = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = positions.positionCS;
                output.positionWS = positions.positionWS;
                output.normalWS = half3(TransformObjectToWorldNormal(input.normalOS));
                output.uvAlbedo = input.uvAlbedo;
                output.rampRow = half(input.uvRamp.x);
                output.ao = input.color.r;     // D2 spike
                return output;
            }

            // Lamp lift: a lamp adds at most two band steps, through the same thresholds as the key (a band shift, not a gradient).
            half Lift(half x)
            {
                half soft = max(_Thresholds.z, 0.0001h);
                return 0.35h * smoothstep(_Thresholds.x - soft, _Thresholds.x + soft, x) + 0.35h * smoothstep(_Thresholds.y - soft, _Thresholds.y + soft, x);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half3 normal = normalize(input.normalWS);
                half3 albedo = SAMPLE_TEXTURE2D(_AlbedoTex, sampler_AlbedoTex, input.uvAlbedo).rgb;
                half4 emissive = SAMPLE_TEXTURE2D(_EmissiveTex, sampler_EmissiveTex, input.uvAlbedo);   // D2 spike: colour + mask

                half2 rampUv = half2(0.125h, input.rampRow);
                half4 shadeStep = SAMPLE_TEXTURE2D_LOD(_RampTex, sampler_RampTex, rampUv, 0);
                half4 midStep = SAMPLE_TEXTURE2D_LOD(_RampTex, sampler_RampTex, half2(0.375h, input.rampRow), 0);
                half4 lightStep = SAMPLE_TEXTURE2D_LOD(_RampTex, sampler_RampTex, half2(0.625h, input.rampRow), 0);
                half4 sheenStep = SAMPLE_TEXTURE2D_LOD(_RampTex, sampler_RampTex, half2(0.875h, input.rampRow), 0);

                Light mainLight = GetMainLight();
                half ndl = saturate(dot(normal, mainLight.direction));
                half soft = max(_Thresholds.z, 0.0001h);
                half mid = smoothstep(_Thresholds.x - soft, _Thresholds.x + soft, ndl);
                half light = smoothstep(_Thresholds.y - soft, _Thresholds.y + soft, ndl);
                half sheen = smoothstep(_Thresholds.w - soft, _Thresholds.w + soft, ndl) * (1.0h - smoothstep(_Thresholds.w + 0.14h - soft, _Thresholds.w + 0.14h + soft, ndl));
                half3 band = lerp(lerp(shadeStep.rgb, midStep.rgb, mid), lightStep.rgb, light);
                band = lerp(band, sheenStep.rgb, sheen);
                half3 colour = albedo * mainLight.color * band * _RampGain;

                #if defined(_ADDITIONAL_LIGHTS)
                    uint lightCount = GetAdditionalLightsCount();
                    for (uint index = 0u; index < lightCount; ++index)
                    {
                        // Lamps live in ground-plane light space (z = 0 is the floor plane): the mesh sits behind the sprite plane at its root depth (S3), so that depth is removed here.
                        Light lamp = GetAdditionalLight(index, input.positionWS - float3(0.0, 0.0, _RootDepth));
                        half lampNdl = saturate(dot(normal, lamp.direction)) * saturate(lamp.distanceAttenuation * 4.0h);
                        colour += albedo * lamp.color * lamp.distanceAttenuation * Lift(lampNdl);
                    }
                #endif

                colour *= lerp(1.0h, input.ao, _AOStrength);   // D2 spike: baked contact shading

                // Never darker than the cool floor of the shade band (WB 14: Y 0.045), then the cool rim on the side away from the key.
                colour = max(colour, _ShadeFloor.rgb);
                half3 viewDir = normalize(GetWorldSpaceViewDir(input.positionWS));
                half fresnel = 1.0h - saturate(dot(normal, viewDir));
                half rim = smoothstep(_RimParams.x, _RimParams.x + _RimParams.y, fresnel) * _RimParams.z * shadeStep.a * saturate(1.0h - ndl * _RimParams.w);
                colour += _RimColor.rgb * rim;
                colour = lerp(colour, emissive.rgb, emissive.a * _EmissiveIntensity);   // D2 spike: emissive colour per texel, lerped (never clips)
                return half4(colour, 1.0h);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
