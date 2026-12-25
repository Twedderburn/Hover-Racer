using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace HoverRacer
{
    /// Motion blur in three parts. The world smears with the speed of the camera, every other car with its own speed
    /// across the screen, so a car beside you stays clear and a car you fly past does not. Your own car stays almost sharp.
    public class CityBlur : CustomPass
    {
        /// Set when the camera jumps, so that one frame is not smeared across the screen.
        public static bool Skip { set { if (value) skipped = Time.frameCount; } }
        static int skipped = -1;
        public static int Look; // self-check only: 1 draws the cars and their speed, 2 the motion of the world

        /// Every car in the scene. CraftView adds itself.
        public static readonly List<CraftView> Cars = new List<CraftView>();
        /// The car that each camera follows.
        public static readonly Dictionary<Camera, CraftView> Own = new Dictionary<Camera, CraftView>();

        /// 1 = a normal film camera. Higher = more sense of speed.
        public float amount = 1.6f;

        class Seen { public Matrix4x4 now, was; public int frame = -9; }
        readonly Dictionary<Camera, Seen> seen = new Dictionary<Camera, Seen>();

        Material blur;
        RTHandle temp, cars;
        MaterialPropertyBlock block;

        protected override void Setup(ScriptableRenderContext renderContext, CommandBuffer cmd)
        {
            name = "City blur";
            var shader = Resources.Load<Shader>("Shaders/CityBlur");
            if (shader == null) { Debug.LogWarning("City blur is off: its shader is missing."); return; }
            blur = CoreUtils.CreateEngineMaterial(shader);
            block = new MaterialPropertyBlock();
            temp = Target("City blur"); cars = Target("City blur cars");
        }

        static RTHandle Target(string name)
        {
            return RTHandles.Alloc(Vector2.one, TextureXR.slices, dimension: TextureXR.dimension,
                colorFormat: UnityEngine.Experimental.Rendering.GraphicsFormat.R16G16B16A16_SFloat, useDynamicScale: true, name: name);
        }

        protected override void Execute(CustomPassContext ctx)
        {
            Camera cam = ctx.hdCamera.camera;
            if (blur == null || cam.cameraType != CameraType.Game) return;

            // Where this camera was one frame ago
            Seen s;
            if (!seen.TryGetValue(cam, out s)) seen[cam] = s = new Seen();
            bool follows = s.frame == Time.frameCount - 1;
            s.was = s.now; s.now = cam.nonJitteredProjectionMatrix * cam.worldToCameraMatrix; s.frame = Time.frameCount;
            if (!follows || Time.frameCount - skipped < 2) return; // for every camera, not only the first

            // 1. Draw each car's speed across the screen, and whose car it is
            CoreUtils.SetRenderTarget(ctx.cmd, cars, ctx.cameraDepthBuffer, ClearFlag.Color, Color.clear);
            CraftView own;
            Own.TryGetValue(cam, out own);
            ctx.cmd.SetGlobalMatrix("_CityNow", s.now);
            for (int i = Cars.Count - 1; i >= 0; i--)
            {
                CraftView car = Cars[i];
                if (car.Root == null) { Cars.RemoveAt(i); continue; }
                if (!car.Root.gameObject.activeInHierarchy) continue;
                ctx.cmd.SetGlobalMatrix("_CityWas", s.was * car.Back);
                ctx.cmd.SetGlobalFloat("_CityCar", car == own ? 1f : 0.5f);
                foreach (Renderer r in car.Skins)
                    if (r != null) for (int m = 0; m < r.sharedMaterials.Length; m++) ctx.cmd.DrawRenderer(r, blur, m, 2);
            }

            // 2. Blur. The length does not depend on the frame rate.
            float frame = Mathf.Max(Time.deltaTime, 0.001f);
            block.SetTexture("_CityColor", ctx.cameraColorBuffer);
            block.SetTexture("_CityMotion", ctx.cameraMotionVectorsBuffer);
            block.SetTexture("_CityCars", cars);
            block.SetFloat("_CityStrength", amount * (1f / 60f) / frame);
            block.SetFloat("_CityMaxLength", 0.09f);
            block.SetFloat("_CityLook", Look);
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
            if (temp != null) temp.Release();
            if (cars != null) cars.Release();
        }
    }
}
