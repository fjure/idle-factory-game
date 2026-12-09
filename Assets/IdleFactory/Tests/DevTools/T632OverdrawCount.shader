Shader "Hidden/T632/OverdrawCount"
{
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" }
        Pass
        {
            Blend One One
            ZWrite Off
            ZTest Always
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; };
            v2f vert(appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); return o; }
            // every rasterised fragment of a sprite or tilemap mesh adds exactly 1 to the float target (alpha is not tested: this counts mesh coverage, like an overdraw view)
            half4 frag(v2f i) : SV_Target { return half4(1, 0, 0, 0); }
            ENDCG
        }
    }
}
