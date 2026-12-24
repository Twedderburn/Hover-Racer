// Mixes one colour scheme into a car's textures. Pass 0 = base colour, pass 1 = mask map.
Shader "Hidden/HoverRacer/PaintMix"
{
    Properties
    {
        _MainTex ("Rest or Mask", 2D) = "black" {}
        _Zones ("Zones", 2D) = "black" {}
        _Main ("Main", Color) = (1,1,1,1)
        _Accent ("Accent", Color) = (1,0,0,1)
        _Metal ("Metallic", Float) = 0
        _Smooth ("Smoothness", Float) = 0.86
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        CGINCLUDE
        #include "UnityCG.cginc"
        sampler2D _MainTex, _Zones;
        float4 _Main, _Accent;
        float _Metal, _Smooth;
        ENDCG
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            float4 frag(v2f_img i) : SV_Target
            {
                float3 z = tex2D(_Zones, i.uv).rgb;
                float3 rest = tex2D(_MainTex, i.uv).rgb * saturate(1 - z.r - z.g);
                return float4(rest + (_Main.rgb * z.r + _Accent.rgb * z.g) * z.b, 1);
            }
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            float4 frag(v2f_img i) : SV_Target
            {
                float4 m = tex2D(_MainTex, i.uv);
                float2 z = tex2D(_Zones, i.uv).rg;
                float paint = saturate(z.r + z.g);
                return float4(max(m.r, _Metal * paint), m.g, 1, saturate(m.a + (_Smooth - 0.86) * paint));
            }
            ENDCG
        }
    }
}
