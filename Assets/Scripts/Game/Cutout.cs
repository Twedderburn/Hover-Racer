using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace HoverRacer
{
    /// Marks the pixels of the showroom car, so that the menus can put it on their own paper. See Tube.Car.
    public class Cutout : CustomPass
    {
        public bool on;
        Material mask;
        RTHandle target;

        protected override void Setup(ScriptableRenderContext context, CommandBuffer cmd)
        {
            var s = Resources.Load<Shader>("Shaders/CarMask");
            if (s == null) { Debug.LogWarning("The car in the menus is off: its shader is missing."); return; }
            mask = CoreUtils.CreateEngineMaterial(s);
        }

        protected override void Execute(CustomPassContext ctx)
        {
            if (!on || mask == null || Tube.Mask == null || ctx.hdCamera.camera.targetTexture != Tube.Scene) return;
            if (target == null || target.rt != Tube.Mask) { target?.Release(); target = RTHandles.Alloc(Tube.Mask); }
            mask.SetVector("_CarMiddle", Showroom.Place + Vector3.up * 0.3f);
            mask.SetVector("_CarHalf", new Vector4(2.2f, 1.6f, 4.4f, 0f));
            CoreUtils.DrawFullScreen(ctx.cmd, mask, target);
        }

        protected override void Cleanup()
        {
            CoreUtils.Destroy(mask);
            target?.Release(); target = null;
        }
    }
}
