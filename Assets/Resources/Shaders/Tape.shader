// The shapes of the tape box menus and the race display: rounded boxes, pictures with rounded corners, leaning blocks, chevrons, trails.
Shader "Hidden/HoverRacer/Tape"
{
    Properties { _MainTex ("Picture", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Overlay" }
        Cull Off ZWrite Off ZTest Always Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _Tint, _Crop;             // colour as seen on the screen; part of the picture: x, y, width, height
            float2 _Size;                    // of the quad, in layout units
            float _Round, _Lean, _Chevron, _Fade, _Picture; // corner radius; sideways per unit of height; 1 = bent in the middle; alpha at the right end
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert(appdata_img v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord; return o; }
            float4 frag(v2f i) : SV_Target
            {
                float2 p = (i.uv - 0.5) * _Size, h = _Size * 0.5;
                float up = lerp(p.y, h.y - abs(p.y) * 2, _Chevron); // y goes up
                float room = abs(_Lean) * h.y;
                p.x -= _Lean * up;
                h.x -= room;
                float2 q = abs(p) - h + _Round;
                float d = length(max(q, 0)) + min(max(q.x, q.y), 0) - _Round;
                float a = saturate(0.5 - d / max(fwidth(d), 1e-4));
                float4 c = _Tint;
                if (_Picture > 0) { float4 t = tex2D(_MainTex, _Crop.xy + i.uv * _Crop.zw); c *= float4(LinearToGammaSpace(t.rgb), t.a); }
                c.a *= a * lerp(1, _Fade, smoothstep(0.3, 1, i.uv.x));
                return c;
            }
            ENDCG
        }
    }
}
