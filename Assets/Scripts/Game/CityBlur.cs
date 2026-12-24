using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace HoverRacer
{
    /// Motion blur for the city only. The road and the crafts are on SharpLayer and stay clear.
    public class CityBlur : CustomPass
    {
        public const int SharpLayer = 10;

        /// Set when the camera jumps, so that one frame is not smeared across the screen.
        public static bool Skip { set { if (value) skipped = Time.frameCount; } }
        static int skipped = -1;

        /// 1 = a normal film camera. Higher = more sense of speed.
        public float amount = 1.6f;

        Material blur, mask;
        RTHandle temp;
        MaterialPropertyBlock block;

        protected override void Setup(ScriptableRenderContext renderContext, CommandBuffer cmd)
        {
            name = "City blur";
            var shader = Resources.Load<Shader>("Shaders/CityBlur");
            var maskShader = Shader.Find("Hidden/HDRP/CustomPassRenderersUtils");
            if (shader == null || maskShader == null) { Debug.LogWarning("City blur is off: a shader is missing."); return; }
            blur = CoreUtils.CreateEngineMaterial(shader);
            mask = CoreUtils.CreateEngineMaterial(maskShader);
            block = new MaterialPropertyBlock();
            temp = RTHandles.Alloc(Vector2.one, TextureXR.slices, dimension: TextureXR.dimension,
                colorFormat: UnityEngine.Experimental.Rendering.GraphicsFormat.R16G16B16A16_SFloat, useDynamicScale: true, name: "City blur");
        }

        protected override void Execute(CustomPassContext ctx)
        {
            if (Time.frameCount - skipped < 2) return; // for every camera, not only the first
            if (blur == null || ctx.hdCamera.camera.cameraType != CameraType.Game) return;

            // 1. Mark the pixels where the road or a craft is in front
            CoreUtils.SetRenderTarget(ctx.cmd, ctx.customColorBuffer.Value, ctx.cameraDepthBuffer, ClearFlag.Color, Color.clear);
            var state = new RenderStateBlock(RenderStateMask.Depth | RenderStateMask.Raster)
            {
                depthState = new DepthState(false, CompareFunction.LessEqual),
                rasterState = new RasterState(CullMode.Back, -1, -1f)
            };
            CustomPassUtils.DrawRenderers(ctx, 1 << SharpLayer, RenderQueueType.All, mask, mask.FindPass("DepthToColorPass"), state);

            // 2. Blur the rest. The length does not depend on the frame rate.
            float frame = Mathf.Max(Time.deltaTime, 0.001f);
            block.SetTexture("_CityColor", ctx.cameraColorBuffer);
            block.SetTexture("_CityMotion", ctx.cameraMotionVectorsBuffer);
            block.SetTexture("_CityMask", ctx.customColorBuffer.Value);
            block.SetFloat("_CityStrength", amount * (1f / 60f) / frame);
            block.SetFloat("_CityMaxLength", 0.09f);
            block.SetFloat("_CityFrame", Time.frameCount % 8);
            CoreUtils.SetRenderTarget(ctx.cmd, temp);
            CoreUtils.DrawFullScreen(ctx.cmd, blur, block, 0);

            // 3. Put the result back
            block.SetTexture("_CityColor", temp);
            CoreUtils.SetRenderTarget(ctx.cmd, ctx.cameraColorBuffer);
            CoreUtils.DrawFullScreen(ctx.cmd, blur, block, 1);
        }

        protected override void Cleanup()
        {
            CoreUtils.Destroy(blur);
            CoreUtils.Destroy(mask);
            if (temp != null) temp.Release();
        }
    }
}
