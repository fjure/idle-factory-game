Shader "IdleFactory/F007/Baked"
{
    // Production F007 R3-blob baked soft-stylized shader.
    // Relief, AO, curvature wear and emission are baked offline into _BaseMap and _MaskMap.
    Properties
    {
        [NoScaleOffset] _BaseMap ("Baked albedo", 2D) = "white" {}
        [NoScaleOffset] _MaskMap ("Specular / gloss / emission / AO", 2D) = "white" {}
        _ShadowTint ("Shadow tint", Color) = (0.62, 0.56, 0.66, 1)
        _RimColor ("Rim", Color) = (1, 0.86, 0.66, 1)
        _SkyColor ("Sky ambient", Color) = (0.66, 0.66, 0.70, 1)
        _GroundColor ("Ground ambient", Color) = (0.42, 0.36, 0.31, 1)
        _EmissionColor ("Emission tint", Color) = (0, 0, 0, 1)
        _TopLight ("Approximate top light", Color) = (0, 0, 0, 1)
        _Tint ("Tint of the whole machine", Color) = (1, 1, 1, 1)
        _Params ("Wrap / shadow lift / rim / specular", Vector) = (0.45, 0.32, 0.25, 0.6)
        _EmissionStrength ("Emission strength", Range(0, 4)) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex F007BakedVert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "F007BakedCommon.hlsl"

            half4 Frag(F007BakedVaryings input) : SV_Target
            {
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb;
                half4 mask = SAMPLE_TEXTURE2D(_MaskMap, sampler_MaskMap, input.uv);
                half3 normalWS = normalize(input.normalWS);
                half3 viewWS = normalize(GetWorldSpaceViewDir(input.positionWS));
                Light mainLight = F007BakedMainLight(input);
                half ndl = dot(normalWS, mainLight.direction);
                half wrap = saturate((ndl + _Params.x) / (1.0h + _Params.x));
                half diffuse = wrap * wrap;
                half shadow = lerp(_Params.y, 1.0h, mainLight.shadowAttenuation * mainLight.distanceAttenuation);
                half3 diffuseTint = lerp(_ShadowTint.rgb, 1.0h, shadow);
                half3 halfDirection = normalize(mainLight.direction + viewWS);
                half specular = pow(saturate(dot(normalWS, halfDirection)), exp2(mask.g * 6.0h + 2.0h));
                specular *= mask.r * _Params.w * saturate(ndl);
                half3 specularTint = lerp(1.0h, saturate(albedo * 1.6h), mask.r);
                half3 highlight = mainLight.color * shadow * specularTint * specular;
                half3 light = mainLight.color * shadow * diffuseTint * diffuse;

                half hemi = normalWS.y * 0.5h + 0.5h;
                light += lerp(_GroundColor.rgb, _SkyColor.rgb, hemi * hemi) * mask.a;
                light += _TopLight.rgb * saturate(normalWS.y);

            #if defined(_ADDITIONAL_LIGHTS)
                uint count = GetAdditionalLightsCount();
                for (uint index = 0u; index < count; ++index)
                {
                    Light lamp = GetAdditionalLight(index, input.positionWS);
                    light += lamp.color * (saturate(dot(normalWS, lamp.direction)) * lamp.distanceAttenuation * lamp.shadowAttenuation);
                }
            #endif

                // The project renders in gamma space. The square root takes the summed light back to the space of the baked albedo, so a surface in full light (1) shows
                // exactly its baked colour and a face at a quarter of the light keeps half of it: shaded parts stay readable on a small screen.
                half3 color = albedo * sqrt(max(light, 0.0h)) + highlight;

                half rim = 1.0h - saturate(dot(normalWS, viewWS));
                half rimSquared = rim * rim;
                color += _RimColor.rgb * (_Params.z * rimSquared * rimSquared);
                color += _EmissionColor.rgb * (_EmissionStrength * mask.b);
                return half4(color * _Tint.rgb, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0
            HLSLPROGRAM
            #pragma vertex F007BakedShadowVert
            #pragma fragment F007BakedNullFrag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "F007BakedCommon.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma vertex F007BakedDepthVert
            #pragma fragment F007BakedNullFrag
            #include "F007BakedCommon.hlsl"
            ENDHLSL
        }
    }
}
