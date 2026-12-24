// Draws part of a ring on the screen display: the nitro gauge, the lap progress and the dot on the map.
Shader "Hidden/HoverRacer/Ring"
{
    Properties { _Color ("Colour", Vector) = (1,1,1,1) }
    SubShader
    {
        Tags { "Queue"="Overlay" }
        Cull Off ZWrite Off ZTest Always Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 _Color;
            float _Size, _Radius, _Width, _From, _To, _Soft; // pixels and turns, 0 = up, clockwise
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert(appdata_img v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord; return o; }
            float4 frag(v2f i) : SV_Target
            {
                float2 p = (i.uv - 0.5) * _Size;
                float r = length(p), soft = max(_Soft, fwidth(r));
                float turn = frac(atan2(p.x, p.y) / 6.2831853 - _From);
                float a = saturate((_Width * 0.5 - abs(r - _Radius)) / soft + 0.5);
                a *= turn <= _To - _From ? 1 : 0;
                return float4(_Color.rgb, _Color.a * a);
            }
            ENDCG
        }
    }
}
