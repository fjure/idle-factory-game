// F007-X4 art slice (SPIKE ONLY, DevTools): shared inputs of the three X4 render styles (refined toon, soft stylized, stylized PBR).
// Every style reads the same baked maps from Blender (mockups/x4/tools/x4_blender.py, mode export):
//   _BaseMap   albedo (procedural material baked, wear and dust included, no AO)
//   _NormalMap tangent-space normal (MikkTSpace, OpenGL Y+), surface detail and brick mortar
//   _OrmMap    R ambient occlusion (Cycles AO bake), G roughness, B metallic
//   _EmissionMap emissive colour (molten metal, bulbs, windows); black when the asset has none
// One UnityPerMaterial constant buffer for all passes (SRP Batcher compatible); _Params carries the style's own numbers.
#ifndef X4_COMMON_INCLUDED
#define X4_COMMON_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

TEXTURE2D(_BaseMap);
SAMPLER(sampler_BaseMap);
TEXTURE2D(_NormalMap);
SAMPLER(sampler_NormalMap);
TEXTURE2D(_OrmMap);
SAMPLER(sampler_OrmMap);
TEXTURE2D(_EmissionMap);
SAMPLER(sampler_EmissionMap);

CBUFFER_START(UnityPerMaterial)
    half4 _ShadowTint;
    half4 _RimColor;
    half4 _SkyColor;
    half4 _GroundColor;
    half4 _Params;          // style-specific (see each shader)
    half _NormalStrength;
    half _AOStrength;
    half _EmissionStrength;
CBUFFER_END

struct Attributes
{
    float4 positionOS : POSITION;
    float3 normalOS   : NORMAL;
    float4 tangentOS  : TANGENT;
    float2 uv         : TEXCOORD0;
};

struct Varyings
{
    float4 positionCS : SV_POSITION;
    float3 positionWS : TEXCOORD0;
    half3  normalWS   : TEXCOORD1;
    half4  tangentWS  : TEXCOORD2;
    float2 uv         : TEXCOORD3;
};

struct X4Surface
{
    half3 albedo;
    half3 normalWS;
    half3 viewWS;
    half  ao;
    half  rough;
    half  metal;
    half3 emission;
    float3 positionWS;
};

Varyings X4Vert(Attributes v)
{
    Varyings o;
    VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
    VertexNormalInputs n = GetVertexNormalInputs(v.normalOS, v.tangentOS);
    o.positionCS = p.positionCS;
    o.positionWS = p.positionWS;
    o.normalWS = half3(n.normalWS);
    o.tangentWS = half4(n.tangentWS, v.tangentOS.w * GetOddNegativeScale());
    o.uv = v.uv;
    return o;
}

X4Surface X4Sample(Varyings i)
{
    X4Surface s;
    s.albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb;
#if defined(_X4_NO_NORMAL)
    // isolation switch (X5 cost measurements): no normal-map fetch, vertex normal only
    s.normalWS = normalize(i.normalWS);
#else
    half3 nTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, i.uv), _NormalStrength);
    half3 nWS = normalize(i.normalWS);
    half3 tWS = normalize(i.tangentWS.xyz);
    half3 bWS = cross(nWS, tWS) * i.tangentWS.w;
    s.normalWS = normalize(mul(nTS, half3x3(tWS, bWS, nWS)));
#endif
#if defined(_X4_NO_ORM)
    // isolation switch: no ORM fetch, constant AO 1, roughness 0.6, non-metal
    half3 orm = half3(1.0h, 0.6h, 0.0h);
#else
    half3 orm = SAMPLE_TEXTURE2D(_OrmMap, sampler_OrmMap, i.uv).rgb;
#endif
    s.ao = lerp(1.0h, orm.r, _AOStrength);
    s.rough = orm.g;
    s.metal = orm.b;
    s.emission = SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, i.uv).rgb * _EmissionStrength;
    s.positionWS = i.positionWS;
    s.viewWS = normalize(GetWorldSpaceViewDir(i.positionWS));
    return s;
}

Light X4MainLight(float3 positionWS)
{
    return GetMainLight(TransformWorldToShadowCoord(positionWS));
}

// ---------------------------------------------------------------- depth-only passes (shared by every style)
float3 _LightDirection;
float3 _LightPosition;

float4 X4ShadowVert(Attributes v) : SV_POSITION
{
    float3 positionWS = TransformObjectToWorld(v.positionOS.xyz);
    float3 normalWS = TransformObjectToWorldNormal(v.normalOS);
#if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
    float3 lightDir = normalize(_LightPosition - positionWS);
#else
    float3 lightDir = _LightDirection;
#endif
    float4 cs = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDir));
#if UNITY_REVERSED_Z
    cs.z = min(cs.z, UNITY_NEAR_CLIP_VALUE);
#else
    cs.z = max(cs.z, UNITY_NEAR_CLIP_VALUE);
#endif
    return cs;
}

float4 X4DepthVert(Attributes v) : SV_POSITION
{
    return TransformObjectToHClip(v.positionOS.xyz);
}

half4 X4NullFrag() : SV_Target
{
    return 0;
}

#endif
