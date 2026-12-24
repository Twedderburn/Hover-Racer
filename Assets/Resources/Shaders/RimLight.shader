// A thin line of sky light round the edge of everything: strongest where a surface turns away from the camera (fresnel).
Shader "Hidden/HoverRacer/RimLight"
{
    HLSLINCLUDE
    #pragma vertex Vert
    #pragma target 4.5
    #pragma only_renderers d3d11 vulkan metal

    #include "Packages/com.unity.render-pipelines.high-definition/Runtime/RenderPipeline/RenderPass/CustomPass/CustomPassCommon.hlsl"
    #include "Packages/com.unity.render-pipelines.high-definition/Runtime/Material/NormalBuffer.hlsl"

    float4 _RimTint;     // light from the sky, in nits
    float _RimStrength;

    float Far(int2 p)
    {
        return LinearEyeDepth(LoadCameraDepth(clamp(p, int2(0, 0), int2(_ScreenSize.xy) - 1)), _ZBufferParams);
    }

    float4 Rim(Varyings varyings) : SV_Target
    {
        UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(varyings);
        int2 pixel = int2(varyings.positionCS.xy);
        float raw = LoadCameraDepth(pixel);
        if (raw == UNITY_RAW_FAR_CLIP_VALUE) return 0;
        float d = LinearEyeDepth(raw, _ZBufferParams);
        float fade = 1.0 - smoothstep(60.0, 240.0, d);
        if (fade <= 0.0) return 0;

        NormalData n;
        DecodeFromNormalBuffer(pixel, n);
        PositionInputs at = GetPositionInput(varyings.positionCS.xy, _ScreenSize.zw, raw, UNITY_MATRIX_I_VP, UNITY_MATRIX_V);
        float3 view = GetWorldSpaceNormalizeViewDir(at.positionWS);
        float fresnel = pow(1.0 - saturate(dot(n.normalWS, view)), 3.0);

        // Only at an outline: just outside it, along the surface normal, something much further away shows
        float2 side = mul((float3x3)UNITY_MATRIX_V, n.normalWS).xy;
        float len = length(side);
        if (len < 0.05) return 0;
        side = float2(side.x, -side.y) / len;
        float width = clamp(30.0 / d, 1.5, 5.0) * _ScreenSize.y / 1080.0;
        float edge = saturate((Far(pixel + int2(round(side * width))) - d - 0.3) / (0.5 + 0.06 * d));

        float rim = fade * edge * (0.25 + 0.75 * fresnel) * _RimStrength;
        rim *= smoothstep(-0.35, 0.5, n.normalWS.y); // it comes from the sky, so nothing underneath
        return float4(rim * _RimTint.rgb * GetCurrentExposureMultiplier(), 0.0);
    }

    ENDHLSL

    SubShader
    {
        Tags { "RenderPipeline" = "HDRenderPipeline" }
        Pass
        {
            Name "Rim"
            ZWrite Off ZTest Always Blend One One Cull Off
            HLSLPROGRAM
            #pragma fragment Rim
            ENDHLSL
        }
    }
}
