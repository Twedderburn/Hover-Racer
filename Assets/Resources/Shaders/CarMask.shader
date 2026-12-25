// White where the camera sees the car of the showroom. It is laid over the last frames, so the edges come out smooth.
Shader "Hidden/HoverRacer/CarMask"
{
    HLSLINCLUDE
    #pragma target 4.5
    #pragma only_renderers d3d11 vulkan metal
    #include "Packages/com.unity.render-pipelines.high-definition/Runtime/RenderPipeline/RenderPass/CustomPass/CustomPassCommon.hlsl"
    float4 _CarMiddle, _CarHalf;
    float4 Mask(Varyings varyings) : SV_Target
    {
        UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(varyings);
        float depth = LoadCameraDepth(varyings.positionCS.xy);
        PositionInputs at = GetPositionInput(varyings.positionCS.xy, _ScreenSize.zw, depth, UNITY_MATRIX_I_VP, UNITY_MATRIX_V);
        float3 p = abs(GetAbsolutePositionWS(at.positionWS) - _CarMiddle.xyz);
        float on = depth > 0 && all(p < _CarHalf.xyz) ? 1 : 0;
        return float4(on, on, on, 0.2);
    }
    ENDHLSL
    SubShader
    {
        Tags { "RenderPipeline" = "HDRenderPipeline" }
        Pass
        {
            ZWrite Off ZTest Always Blend SrcAlpha OneMinusSrcAlpha Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Mask
            ENDHLSL
        }
    }
    Fallback Off
}
