// The television: scan lines, colour fringes, glow, curved glass. Pass 0 = menus, 1 = race display, 2 = glow, 3 = the cut-out car, 4 = switching off.
// Pictures come in as screen colours (not linear light) and go out the same way.
Shader "Hidden/HoverRacer/Crt"
{
    Properties { _MainTex ("Picture", 2D) = "black" {} }
    CGINCLUDE
    #include "UnityCG.cginc"
    sampler2D _MainTex, _Soft, _Wide, _Mask;
    float4 _Region;  // the picture inside the texture: x, y, width, height
    float2 _Screen, _Step; // pixels of the picture; blur step
    float _On, _Level, _Jolt, _Haze, _Off, _Clock, _First;
    struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
    v2f vert(appdata_img v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord; return o; }

    float3 Lin(float3 c) { return pow(max(c, 0), 2.2); }
    float3 Out(float3 c) { return pow(saturate(c), 1 / 2.2); }
    float2 At(float2 q) { return _Region.xy + saturate(q) * _Region.zw; }
    float4 Get(float2 q) { return tex2Dlod(_MainTex, float4(At(q), 0, 0)); }
    float Noise(float2 p) { return frac(52.9829189 * frac(dot(p, float2(0.06711056, 0.00583715)))); }
    float2 Bend(float2 q, float k)
    {
        float2 p = q * 2 - 1;
        p *= float2(1 + k * p.y * p.y, 1 + k * 1.5 * p.x * p.x) / (1 + k * 0.55);
        return p * 0.5 + 0.5;
    }
    // Red a little to the left, blue a little to the right, and slightly soft
    float3 Fringe(float2 q, float shift, float soft)
    {
        float2 px = _Screen.y / 1080 / _Screen;
        float3 c = 0;
        for (int i = 0; i < 4; i++)
        {
            float2 o = q + float2(i & 1 ? soft : -soft, i & 2 ? soft : -soft) * px;
            c += float3(Get(o + float2(shift * px.x, 0)).r, Get(o).g, Get(o - float2(shift * px.x, 0)).b);
        }
        return Lin(c * 0.25);
    }
    float Line(float2 q, float3 s)
    {
        float k = abs(frac(q.y * 1080 / 5) - 0.5) * 2 / (0.5 + 0.35 * saturate(max(s.r, max(s.g, s.b))));
        return exp(-k * k * 1.25);
    }
    float3 Dots(float2 q) { return 0.5 + 0.5 * cos(6.2831853 * (q.x * _Screen.x / max(1, _Screen.y / 1080) / 3 + float3(0, 0.333, 0.667))); }

    float3 Tv(float2 at)
    {
        float2 q = Bend(at, 0.045);
        q.x += _Jolt * (0.010 * sin(q.y * 34 + _Clock * 71) + 0.004 * sin(q.y * 210 - _Clock * 130));
        float3 s = Fringe(q, 2 + 5 * _Jolt, 0.65);
        float3 glow = 0.5 * (tex2D(_Soft, At(q)).rgb + tex2D(_Wide, At(q)).rgb);
        float3 t = s * (0.42 + 0.80 * Line(q, s)) * (0.84 + 0.32 * Dots(q)) * 1.12 + (0.10 + 0.25 * _Jolt) * glow + 0.004;
        float band = frac(_Clock * 0.055) * 1.5 - 0.25; // rolls slowly down
        float b = (1 - q.y - band) / 0.07;
        t *= 1 + 0.09 * exp(-b * b);
        t *= 1 + (Noise(at * _Screen + frac(_Clock * 7.3) * 100) - 0.5) * (0.08 + 0.35 * _Jolt);
        float2 p = at * 2 - 1;
        t *= saturate(1 - 0.40 * pow(p.x * p.x * 0.6 + p.y * p.y * 0.5, 1.3));
        float2 e = max(abs(p) * float2(0.5 * _Screen.x / _Screen.y * 1080, 540) - float2(0.5 * _Screen.x / _Screen.y * 1080 - 68, 472), 0);
        return t * saturate((64 - length(e)) / 3);
    }
    ENDCG
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass // 0: menus
        {
            Blend Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            float4 frag(v2f i) : SV_Target
            {
                float2 at = (i.uv - _Region.xy) / _Region.zw;
                if (any(at < 0) || any(at > 1)) return float4(0, 0, 0, 1);
                float3 t = _On > 0 ? Tv(at) : Lin(Get(at).rgb);
                return float4(Out(t * _Level), 1);
            }
            ENDCG
        }
        Pass // 1: race display, on top of the race
        {
            Blend One OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            float Solid(float4 c) { return max(c.a, saturate(max(c.r, max(c.g, c.b)) * 6)); }
            float4 frag(v2f i) : SV_Target
            {
                float2 q = _On > 0 ? Bend(i.uv, 0.03) : i.uv;
                q.x += _Haze * (0.006 * sin(q.y * 26 + _Clock * 83) + 0.003 * sin(q.y * 190 - _Clock * 140));
                float4 soft = tex2D(_Soft, q);
                float back = saturate(soft.a * 1.3 + Solid(Get(q)) * 0.6) * 0.80;
                float3 t;
                if (_On > 0)
                {
                    float3 s = Fringe(q, 2.4 + 9 * _Haze, 0.6);
                    float l = Line(q, s);
                    t = s * (0.22 + 0.92 * l) * (0.84 + 0.26 * Dots(q)) * 1.08;
                    t += (soft.rgb * (0.20 + 0.7 * _Haze) + tex2D(_Wide, q).rgb * (0.05 + 0.6 * _Haze)) * (0.6 + 0.4 * l);
                    t *= 1 + (Noise(i.uv * _Screen + frac(_Clock * 7.3) * 100) - 0.5) * _Haze;
                }
                else t = Lin(Get(q).rgb);
                return float4(Out(t * _Level), back * saturate(_Level * 1.5));
            }
            ENDCG
        }
        Pass // 2: glow, one direction at a time. The first step also goes over to linear light.
        {
            Blend Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            float4 frag(v2f i) : SV_Target
            {
                float4 sum = 0; float all = 0;
                for (int k = -6; k <= 6; k++)
                {
                    float w = exp(-k * k / 14.0);
                    float4 c = tex2Dlod(_MainTex, float4(i.uv + _Step * k, 0, 0));
                    if (_First > 0) c = float4(Lin(c.rgb), max(c.a, saturate(max(c.r, max(c.g, c.b)) * 6)));
                    sum += c * w; all += w;
                }
                return sum / all;
            }
            ENDCG
        }
        Pass // 3: the car, cut out of the camera picture
        {
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            float4 frag(v2f i) : SV_Target
            {
                float a = smoothstep(0.35, 0.95, tex2D(_Mask, i.uv).r);
                return float4(LinearToGammaSpace(tex2D(_MainTex, i.uv).rgb), a);
            }
            ENDCG
        }
        Pass // 4: switching off. _Off: 0 = still on, 1 = dark. The picture falls to a line, the line to a dot.
        {
            Blend Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            float4 frag(v2f i) : SV_Target
            {
                float2 at = (i.uv - _Region.xy) / _Region.zw;
                float fall = smoothstep(0, 0.45, _Off), shut = smoothstep(0.42, 0.72, _Off), end = smoothstep(0.62, 1, _Off);
                float2 size = float2(lerp(1, 0.003, shut), lerp(1, 0.0035, fall * fall * (3 - 2 * fall)));
                float2 p = at - 0.5, q = p / size + 0.5;
                float3 c = 0;
                if (all(q > 0) && all(q < 1))
                {
                    c = _On > 0 ? Tv(q) : Lin(Get(q).rgb);
                    c = lerp(c, float3(0.86, 0.95, 1), saturate(fall * 1.15 - 0.15)) * (1 + 1.2 * fall);
                }
                float2 far = max(abs(p) - size * 0.5, 0) * float2(_Region.z * _Screen.x / _Screen.y / _Region.w, 1);
                float d = length(far);
                c += float3(0.55, 0.78, 1) * fall * (0.9 * exp(-d * 90) + 0.22 * exp(-d * 14));
                return float4(Out(c * (1 - end)), 1);
            }
            ENDCG
        }
    }
}
