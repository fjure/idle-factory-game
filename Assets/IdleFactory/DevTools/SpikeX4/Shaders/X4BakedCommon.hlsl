#ifndef X4_BAKED_COMMON_INCLUDED
#define X4_BAKED_COMMON_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

TEXTURE2D(_BaseMap);
SAMPLER(sampler_BaseMap);
TEXTURE2D(_MaskMap);
SAMPLER(sampler_MaskMap);

// Keep the layout identical in the forward, shadow and depth passes for SRP batching.
CBUFFER_START(UnityPerMaterial)
    half4 _ShadowTint;
    half4 _RimColor;
    half4 _SkyColor;
    half4 _GroundColor;
    half4 _EmissionColor;
    half4 _TopLight;
    half4 _Params; // wrap, shadow lift, rim strength, specular strength
    half _EmissionStrength;
CBUFFER_END

#if defined(_MAIN_LIGHT_SHADOWS) && !defined(_MAIN_LIGHT_SHADOWS_CASCADE) && !defined(_MAIN_LIGHT_SHADOWS_SCREEN)
    #define X4_BAKED_VERTEX_SHADOW_COORD
#endif

struct X4BakedAttributes
{
    float4 positionOS : POSITION;
    float3 normalOS : NORMAL;
    float2 uv : TEXCOORD0;
};

struct X4BakedVaryings
{
    float4 positionCS : SV_POSITION;
    float3 positionWS : TEXCOORD0;
    half3 normalWS : TEXCOORD1;
    float2 uv : TEXCOORD2;
#if defined(X4_BAKED_VERTEX_SHADOW_COORD)
    float4 shadowCoord : TEXCOORD3;
#endif
};

X4BakedVaryings X4BakedVert(X4BakedAttributes input)
{
    X4BakedVaryings output;
    VertexPositionInputs position = GetVertexPositionInputs(input.positionOS.xyz);
    output.positionCS = position.positionCS;
    output.positionWS = position.positionWS;
    output.normalWS = TransformObjectToWorldNormal(input.normalOS);
    output.uv = input.uv;
#if defined(X4_BAKED_VERTEX_SHADOW_COORD)
    output.shadowCoord = TransformWorldToShadowCoord(position.positionWS);
#endif
    return output;
}

Light X4BakedMainLight(X4BakedVaryings input)
{
#if defined(X4_BAKED_VERTEX_SHADOW_COORD)
    return GetMainLight(input.shadowCoord);
#elif defined(_MAIN_LIGHT_SHADOWS_CASCADE) || defined(_MAIN_LIGHT_SHADOWS_SCREEN)
    return GetMainLight(TransformWorldToShadowCoord(input.positionWS));
#else
    return GetMainLight();
#endif
}

// Match X4Common's shadow bias and depth-only passes with this shader's material layout.
float3 _LightDirection;
float3 _LightPosition;

float4 X4BakedShadowVert(X4BakedAttributes input) : SV_POSITION
{
    float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
    float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
#if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
    float3 lightDirection = normalize(_LightPosition - positionWS);
#else
    float3 lightDirection = _LightDirection;
#endif
    float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirection));
#if UNITY_REVERSED_Z
    positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
#else
    positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
#endif
    return positionCS;
}

float4 X4BakedDepthVert(X4BakedAttributes input) : SV_POSITION
{
    return TransformObjectToHClip(input.positionOS.xyz);
}

half4 X4BakedNullFrag() : SV_Target
{
    return 0;
}

#endif
