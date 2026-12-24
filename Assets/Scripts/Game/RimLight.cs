using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace HoverRacer
{
    /// Fresnel rim light on every asset, in the colour of the sky of the course.
    public class RimLight : CustomPass
    {
        public Color tint = Color.black;
        public float strength = 1f;

        Material rim;
        MaterialPropertyBlock block;

        protected override void Setup(ScriptableRenderContext renderContext, CommandBuffer cmd)
        {
            name = "Rim light";
            var shader = Resources.Load<Shader>("Shaders/RimLight");
            if (shader == null) { Debug.LogWarning("Rim light is off: its shader is missing."); return; }
            rim = CoreUtils.CreateEngineMaterial(shader);
            block = new MaterialPropertyBlock();
        }

        protected override void Execute(CustomPassContext ctx)
        {
            if (rim == null || ctx.hdCamera.camera.cameraType != CameraType.Game) return;
            block.SetVector("_RimTint", tint); // nits: SetColor would convert them as if they were a screen colour
            block.SetFloat("_RimStrength", strength);
            CoreUtils.SetRenderTarget(ctx.cmd, ctx.cameraColorBuffer);
            CoreUtils.DrawFullScreen(ctx.cmd, rim, block, 0);
        }

        protected override void Cleanup() { CoreUtils.Destroy(rim); }
    }
}
