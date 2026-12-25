// Smears the world with the camera, and each other car with its own speed across the screen. The own car stays almost sharp.
Shader "Hidden/HoverRacer/CityBlur"
{
    HLSLINCLUDE
    #pragma target 4.5
    #pragma only_renderers d3d11 vulkan metal

    #include "Packages/com.unity.render-pipelines.high-definition/Runtime/RenderPipeline/RenderPass/CustomPass/CustomPassCommon.hlsl"

    TEXTURE2D_X(_CityColor);   // the finished frame, before post-processing
    TEXTURE2D_X(_CityMotion);  // HDRP motion vectors
    TEXTURE2D_X(_CityCars);    // cars: speed across the screen in xy, z = 1 for the own car, 0.5 for the others, 0 = no car
    float _CityStrength;       // blur length compared with one frame of motion
    float _CityFrame;          // changes the noise each frame, so anti-aliasing averages it away
    float _CityMaxLength;      // longest blur, as a share of the screen

    float _CityLook;           // self-check only

    #define SAMPLES 20
    #define OWN 0.15          // how much of its blur the own car keeps

    int2 Pixel(float2 uv) { return int2(clamp(uv * _ScreenSize.xy, 0.0, _ScreenSize.xy - 1.0)); }

    float2 Motion(float2 uv)
    {
        float2 m = LOAD_TEXTURE2D_X(_CityMotion, Pixel(uv)).xy;
        return m.x > 1.0 ? float2(0.0, 0.0) : m; // above 1 means "no motion"
    }

    // Very bright pixels count for less, or single neon samples show up as stripes
    float Weight(float3 c) { return rcp(1.0 + 0.6 * max(c.r, max(c.g, c.b))); }

    float4 Car(float2 uv) { return LOAD_TEXTURE2D_X(_CityCars, Pixel(uv)); }
    bool Out(float2 p) { return any(p < 0.0) || any(p > 1.0); }

    float2 Stretch(float2 v)
    {
        v *= _CityStrength;
        return v * min(1.0, _CityMaxLength / max(length(v), 1e-6));
    }

    float4 Blur(Varyings varyings) : SV_Target
    {
        UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(varyings);
        float2 pixel = varyings.positionCS.xy;
        float2 uv = pixel * _ScreenSize.zw;
        float4 own = LOAD_TEXTURE2D_X(_CityColor, int2(pixel));
        float4 car = LOAD_TEXTURE2D_X(_CityCars, int2(pixel));
        if (_CityLook == 1.0) return float4(abs(car.xy) * 40.0, car.z * 0.3, 1.0);
        if (_CityLook == 2.0) return float4(abs(LOAD_TEXTURE2D_X(_CityMotion, int2(pixel)).xy) * 40.0, 0.0, 1.0);
        float noise = frac(52.9829189 * frac(dot(pixel + 5.588238 * _CityFrame, float2(0.06711056, 0.00583715)))) - 0.5;
        float weight = Weight(own.rgb);
        float3 sum = own.rgb * weight;
        int i;

        if (car.z > 0.0) // a car: only its own speed counts
        {
            bool mine = car.z > 0.75;
            float2 v = Stretch(car.xy) * (mine ? OWN : 1.0);
            if (length(v) * _ScreenSize.x < 1.0) return own;
            for (i = 0; i < SAMPLES; i++)
            {
                float2 p = uv + v * ((i + 0.5 + noise) / SAMPLES - 0.5);
                if (Out(p) || (Car(p).z > 0.75) != mine) continue; // the own car never mixes with the rest
                float3 c = LOAD_TEXTURE2D_X(_CityColor, Pixel(p)).rgb;
                float w = Weight(c);
                sum += c * w; weight += w;
            }
            return float4(sum / weight, own.a);
        }

        // The world. Take the fastest motion close by, so building edges smear into the sky too
        float2 v = Motion(uv);
        float best = dot(v, v);
        int k;
        for (k = 0; k < 8; k++)
        {
            float a = k * 0.7854;
            float2 near = uv + float2(cos(a), sin(a) * _ScreenSize.x * _ScreenSize.w) * 0.012;
            if (Out(near) || Car(near).z > 0.0) continue;
            float2 m = Motion(near);
            if (dot(m, m) > best) { best = dot(m, m); v = m; }
        }
        v = Stretch(v);
        if (length(v) * _ScreenSize.x >= 1.0)
            for (i = 0; i < SAMPLES; i++)
            {
                float2 p = uv + v * ((i + 0.5 + noise) / SAMPLES - 0.5);
                if (Out(p) || Car(p).z > 0.0) continue; // never drag a car over the road
                float3 c = LOAD_TEXTURE2D_X(_CityColor, Pixel(p)).rgb;
                float w = Weight(c);
                sum += c * w; weight += w;
            }
        float3 world = sum / weight;

        // A fast car close by smears out over this pixel
        float2 fast = 0.0;
        best = 0.0;
        for (k = 0; k < 24; k++)
        {
            float a = (k + noise) * 0.7854 + (k / 8) * 0.26;
            float2 near = uv + float2(cos(a), sin(a) * _ScreenSize.x * _ScreenSize.w) * (k < 8 ? 0.008 : k < 16 ? 0.02 : 0.038);
            if (Out(near)) continue;
            float4 c = Car(near);
            if (c.z > 0.0 && c.z < 0.75 && dot(c.xy, c.xy) > best) { best = dot(c.xy, c.xy); fast = c.xy; }
        }
        fast = Stretch(fast);
        if (length(fast) * _ScreenSize.x < 2.0) return float4(world, own.a);
        float3 paint = 0.0;
        float hits = 0.0, total = 0.0, share = 0.0;
        for (i = 0; i < SAMPLES; i++)
        {
            float2 p = uv + fast * ((i + 0.5 + noise) / SAMPLES - 0.5);
            if (Out(p)) continue;
            total += 1.0;
            float z = Car(p).z;
            if (z == 0.0 || z > 0.75) continue;
            float3 c = LOAD_TEXTURE2D_X(_CityColor, Pixel(p)).rgb;
            float w = Weight(c);
            paint += c * w; share += w; hits += 1.0;
        }
        if (hits == 0.0) return float4(world, own.a);
        return float4(lerp(world, paint / share, hits / total), own.a);
    }

    float4 Copy(Varyings varyings) : SV_Target
    {
        UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(varyings);
        return LOAD_TEXTURE2D_X(_CityColor, int2(varyings.positionCS.xy));
    }
    ENDHLSL

    SubShader
    {
        Tags { "RenderPipeline" = "HDRenderPipeline" }
        Pass
        {
            Name "Blur"
            ZWrite Off ZTest Always Blend Off Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Blur
            ENDHLSL
        }
        Pass
        {
            Name "Copy"
            ZWrite Off ZTest Always Blend Off Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Copy
            ENDHLSL
        }
        Pass // the cars, with their speed across the screen
        {
            Name "Cars"
            ZWrite Off ZTest LEqual Blend Off Cull Back
            Offset -1, -1
            HLSLPROGRAM
            #pragma vertex CarVert
            #pragma fragment CarFrag

            float4x4 _CityNow, _CityWas; // from a place in the world to the screen, now and one frame ago
            float _CityCar;

            struct Point { float4 at : SV_POSITION; float4 now : TEXCOORD0; float4 was : TEXCOORD1; };

            Point CarVert(float3 vertex : POSITION)
            {
                Point o;
                float3 near = TransformObjectToWorld(vertex);
                float4 world = float4(GetAbsolutePositionWS(near), 1.0);
                o.at = TransformWorldToHClip(near);
                o.now = mul(_CityNow, world);
                o.was = mul(_CityWas, world);
                return o;
            }

            float4 CarFrag(Point i) : SV_Target
            {
                float2 v = i.was.w < 0.1 ? float2(0.0, 0.0) : (i.now.xy / i.now.w - i.was.xy / i.was.w) * 0.5;
                return float4(v.x, -v.y, _CityCar, 1.0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
