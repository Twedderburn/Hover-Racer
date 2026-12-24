// Smears everything that is not the road or a craft along its own motion on screen.
Shader "Hidden/HoverRacer/CityBlur"
{
    HLSLINCLUDE
    #pragma vertex Vert
    #pragma target 4.5
    #pragma only_renderers d3d11 vulkan metal

    #include "Packages/com.unity.render-pipelines.high-definition/Runtime/RenderPipeline/RenderPass/CustomPass/CustomPassCommon.hlsl"

    TEXTURE2D_X(_CityColor);   // the finished frame, before post-processing
    TEXTURE2D_X(_CityMotion);  // HDRP motion vectors
    TEXTURE2D_X(_CityMask);    // above 0 where the road or a craft is visible
    float _CityStrength;       // blur length compared with one frame of motion
    float _CityFrame;          // changes the noise each frame, so anti-aliasing averages it away
    float _CityMaxLength;      // longest blur, as a share of the screen

    #define SAMPLES 20

    int2 Pixel(float2 uv) { return int2(clamp(uv * _ScreenSize.xy, 0.0, _ScreenSize.xy - 1.0)); }

    float2 Motion(float2 uv)
    {
        float2 m = LOAD_TEXTURE2D_X(_CityMotion, Pixel(uv)).xy;
        return m.x > 1.0 ? float2(0.0, 0.0) : m; // above 1 means "no motion"
    }

    // Very bright pixels count for less, or single neon samples show up as stripes
    float Weight(float3 c) { return rcp(1.0 + 0.6 * max(c.r, max(c.g, c.b))); }

    bool IsRoad(float2 uv) { return LOAD_TEXTURE2D_X(_CityMask, Pixel(uv)).r > 0.01; }

    float4 Blur(Varyings varyings) : SV_Target
    {
        UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(varyings);
        float2 pixel = varyings.positionCS.xy;
        float2 uv = pixel * _ScreenSize.zw;
        float4 own = LOAD_TEXTURE2D_X(_CityColor, int2(pixel));
        if (IsRoad(uv)) return own;

        // Take the fastest motion close by, so building edges smear into the sky too
        float2 v = Motion(uv);
        float best = dot(v, v);
        for (int k = 0; k < 8; k++)
        {
            float a = k * 0.7854;
            float2 near = uv + float2(cos(a), sin(a) * _ScreenSize.x * _ScreenSize.w) * 0.012;
            if (any(near < 0.0) || any(near > 1.0) || IsRoad(near)) continue;
            float2 m = Motion(near);
            if (dot(m, m) > best) { best = dot(m, m); v = m; }
        }

        v *= _CityStrength;
        float len = length(v);
        if (len * _ScreenSize.x < 1.0) return own;
        v *= min(1.0, _CityMaxLength / len);

        float noise = frac(52.9829189 * frac(dot(pixel + 5.588238 * _CityFrame, float2(0.06711056, 0.00583715)))) - 0.5;
        float weight = Weight(own.rgb);
        float3 sum = own.rgb * weight;
        for (int i = 0; i < SAMPLES; i++)
        {
            float2 p = uv + v * ((i + 0.5 + noise) / SAMPLES - 0.5);
            if (any(p < 0.0) || any(p > 1.0) || IsRoad(p)) continue; // never drag the road into the buildings
            float3 c = LOAD_TEXTURE2D_X(_CityColor, Pixel(p)).rgb;
            float w = Weight(c);
            sum += c * w;
            weight += w;
        }
        return float4(sum / weight, own.a);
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
            #pragma fragment Blur
            ENDHLSL
        }
        Pass
        {
            Name "Copy"
            ZWrite Off ZTest Always Blend Off Cull Off
            HLSLPROGRAM
            #pragma fragment Copy
            ENDHLSL
        }
    }
    Fallback Off
}
