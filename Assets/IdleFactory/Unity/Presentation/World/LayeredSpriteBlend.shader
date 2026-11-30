// F007 T647: the blend shader of the layered machine view (LayeredMachineView). One sprite shader, two materials:
//  * additive emissive: Blend One One, the contribution is rgb * alpha * tint (the emissive mask of look B is additive, without bloom);
//  * multiply shadow:   Blend DstColor Zero, the contribution is lerp(1, tint, alpha) (the shadow mask of look B is multiplied; the tint is the manifest multiplyTint).
// The default sprite material blends neither way, and the 2D renderer's default sprite material is editor-only under other renderers (C-spike F1), so these layers get an explicit material.
// Two passes with the tags of the URP 2D sprite shaders ("Universal2D" and "UniversalForward"), so the one shader runs under the shipped 2D renderer and the dev Universal renderer.
// No dependency on 2D lights: the layers are unlit by design (an emissive layer is light, a shadow is a multiply).
Shader "IdleFactory/Presentation/LayeredSpriteBlend"
{
    Properties
    {
        _MainTex ("Sprite Texture", 2D) = "white" {}
        [HideInInspector] _Color ("Tint", Color) = (1, 1, 1, 1)
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1, 1, 1, 1)
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Source blend", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Destination blend", Float) = 1
        [Toggle(_MASK_MULTIPLY)] _MaskMultiply ("Multiply mask (shadow)", Float) = 0
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" "PreviewType" = "Plane" }

        Blend [_SrcBlend] [_DstBlend]
        Cull Off
        ZWrite Off

        HLSLINCLUDE
        #pragma target 3.0
        #pragma vertex Vert
        #pragma fragment Frag
        #pragma shader_feature_local_fragment _MASK_MULTIPLY

        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        TEXTURE2D(_MainTex);
        SAMPLER(sampler_MainTex);

        CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST;
            half4 _Color;
        CBUFFER_END

        struct Attributes
        {
            float3 positionOS : POSITION;
            float2 uv         : TEXCOORD0;
            half4  color      : COLOR;
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float2 uv         : TEXCOORD0;
            half4  color      : COLOR;
        };

        Varyings Vert(Attributes input)
        {
            Varyings output;
            output.positionCS = TransformObjectToHClip(input.positionOS);
            output.uv = TRANSFORM_TEX(input.uv, _MainTex);
            output.color = input.color * _Color * unity_SpriteColor;
            return output;
        }

        half4 Frag(Varyings input) : SV_Target
        {
            half4 texel = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
        #if defined(_MASK_MULTIPLY)
            half strength = texel.a * input.color.a;
            return half4(lerp(half3(1, 1, 1), input.color.rgb, strength), 1);
        #else
            return half4(texel.rgb * input.color.rgb * (texel.a * input.color.a), 1);
        #endif
        }
        ENDHLSL

        Pass
        {
            Name "LayeredSprite2D"
            Tags { "LightMode" = "Universal2D" }
            HLSLPROGRAM
            ENDHLSL
        }

        Pass
        {
            Name "LayeredSpriteForward"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            ENDHLSL
        }
    }

    Fallback Off
}
