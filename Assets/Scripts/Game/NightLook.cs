using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace HoverRacer
{
    /// Camera, night sky, fog, street lights and ray tracing.
    public class NightLook
    {
        static readonly string[] Names = { "Ray tracing off", "Ray-traced reflections", "Ray-traced reflections + bounce light" };
        public const float LampGap = 58f; // must match CityPlan.Street

        public readonly Camera camera;
        public string LevelName { get { return canTrace ? Names[level] : "Ray tracing not available"; } }

        readonly Track track;
        readonly bool canTrace;
        readonly ScreenSpaceReflection reflections;
        readonly GlobalIllumination bounce;
        readonly List<Light> lamps = new List<Light>();
        readonly Light underglow, key;
        int level;
        readonly Scene scene;
        readonly GradientSky sky;
        readonly Fog fog;
        readonly Exposure exposure;
        readonly Light sun;
        readonly CityBlur blur;
        readonly RimLight rim;
        readonly HDAdditionalCameraData hd;
        readonly HDShadowSettings shadow;
        readonly ScreenSpaceAmbientOcclusion corners;
        readonly Bloom bloom;
        readonly ColorAdjustments grade;

        public NightLook(Track track, Transform root, string course)
        {
            scene = For(course);
            this.track = track;
            canTrace = SystemInfo.supportsRayTracing;

            // Use only our own camera and lights
            foreach (Camera c in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)) c.gameObject.SetActive(false);
            foreach (Light l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) l.gameObject.SetActive(false);

            var g = new GameObject("Race camera");
            g.transform.SetParent(root, false);
            g.AddComponent<AudioListener>();
            camera = g.AddComponent<Camera>();
            camera.nearClipPlane = 0.2f;
            camera.farClipPlane = 3000f;
            hd = g.AddComponent<HDAdditionalCameraData>();
            hd.antialiasing = HDAdditionalCameraData.AntialiasingMode.TemporalAntialiasing;
            hd.TAAQuality = HDAdditionalCameraData.TAAQualityLevel.High;
            hd.allowDynamicResolution = false; // full native resolution
            hd.stopNaNs = true;

            var volume = new GameObject("Night volume").AddComponent<Volume>();
            volume.transform.SetParent(root, false);
            volume.isGlobal = true;
            volume.priority = 100f;
            VolumeProfile p = ScriptableObject.CreateInstance<VolumeProfile>();
            volume.sharedProfile = p;

            var env = p.Add<VisualEnvironment>(true);
            env.skyType.value = (int)SkyType.Gradient;
            env.skyAmbientMode.value = SkyAmbientMode.Dynamic;
            sky = p.Add<GradientSky>(true);
            sky.top.value = new Color(0.5f, 0.6f, 1.6f);
            sky.middle.value = new Color(5.0f, 3.6f, 7.5f);
            sky.bottom.value = new Color(6.5f, 4.2f, 6.0f);
            sky.gradientDiffusion.value = 3f;

            fog = p.Add<Fog>(true);
            fog.enabled.value = true;
            fog.meanFreePath.value = 900f;
            fog.baseHeight.value = 0f;
            fog.maximumHeight.value = 220f;
            fog.maxFogDistance.value = 3000f;
            fog.enableVolumetricFog.value = true;
            fog.depthExtent.value = 160f; // how far the lamps light up the haze
            fog.quality.value = (int)ScalableSettingLevelParameter.Level.Low;

            exposure = p.Add<Exposure>(false);
            exposure.mode.Override(ExposureMode.AutomaticHistogram);
            exposure.limitMin.Override(4.2f);
            exposure.limitMax.Override(6.8f);
            exposure.compensation.Override(0f);

            p.Add<Tonemapping>(false).mode.Override(TonemappingMode.ACES);
            bloom = p.Add<Bloom>(false);
            bloom.quality.Override((int)ScalableSettingLevelParameter.Level.Medium);
            bloom.intensity.Override(0.32f);
            bloom.scatter.Override(0.72f);
            p.Add<MotionBlur>(false).intensity.Override(0f); // CityBlur does this job, and treats the cars apart
            corners = p.Add<ScreenSpaceAmbientOcclusion>(false); // dark where things meet
            corners.quality.Override((int)ScalableSettingLevelParameter.Level.Low);
            corners.intensity.Override(1.4f);
            corners.radius.Override(2.5f);
            corners.directLightingStrength.Override(0.25f);
            var vignette = p.Add<Vignette>(false);
            vignette.intensity.Override(0.22f);
            grade = p.Add<ColorAdjustments>(false);
            grade.contrast.Override(12f);
            grade.saturation.Override(8f);

            // Custom quality, so the values below are used and not the HDRP presets
            const int custom = ScalableSettingLevelParameter.LevelCount;
            reflections = p.Add<ScreenSpaceReflection>(true);
            reflections.quality.value = custom;
            reflections.mode.value = RayTracingMode.Performance;
            reflections.minSmoothness = 0.55f;
            reflections.smoothnessFadeStart = 0.65f;
            reflections.rayLength = 260f;
            reflections.clampValue = 60f;
            reflections.fullResolution = false;
            reflections.denoise = true;
            reflections.denoiserRadius = 0.5f;
            bounce = p.Add<GlobalIllumination>(true);
            bounce.quality.value = custom;
            bounce.mode.value = RayTracingMode.Performance;
            bounce.rayLength = 60f;
            bounce.clampValue = 20f;
            bounce.fullResolution = false;
            bounce.denoise = true;

            var rays = p.Add<UnityEngine.Rendering.HighDefinition.RayTracingSettings>(false);
            rays.cullingMode.Override(RTASCullingMode.Sphere);
            rays.cullingDistance.Override(450f);
            p.Add<LightCluster>(false).cameraClusterRange.Override(80f);

            sun = MakeLight(LightType.Directional, Color.white, 0.6f, 0f, root); // the moon, or the morning sun
            {
                sun.shadows = LightShadows.Soft;
                sun.GetComponent<HDAdditionalLightData>().angularDiameter = 1.6f; // wider than the real sun, for softer edges
                sun.GetComponent<HDAdditionalLightData>().SetShadowResolutionOverride(true);
                sun.GetComponent<HDAdditionalLightData>().SetShadowResolution(2048);
                shadow = p.Add<HDShadowSettings>(false);
                shadow.maxShadowDistance.Override(220f);
                shadow.cascadeShadowSplitCount.Override(3);
                if (course == "undersea") // moving water breaks the light into bright lines
                    sun.GetComponent<HDAdditionalLightData>().SetCookie(Resources.Load<Texture2D>("Scenery/Caustics"), new Vector2(46f, 46f));
            }
            moving = course == "undersea";
            for (int i = 0; i < 8; i++) lamps.Add(MakeLight(LightType.Point, i % 2 == 1 && scene == Night ? new Color(0.75f, 0.88f, 1f) : scene.lamp, scene.lampPower, scene.lampRange, root));
            underglow = MakeLight(LightType.Point, new Color(0.15f, 0.7f, 1f), 260f, 9f, root);

            key = MakeLight(LightType.Point, new Color(0.92f, 0.94f, 1f), 1500f, 14f, root); // shows off the car paint

            var pass = new GameObject("City blur").AddComponent<CustomPassVolume>();
            pass.transform.SetParent(root, false);
            pass.isGlobal = true;
            pass.injectionPoint = CustomPassInjectionPoint.BeforePostProcess;
            rim = (RimLight)pass.AddPassOfType<RimLight>();
            blur = (CityBlur)pass.AddPassOfType<CityBlur>();
            cutout = (Cutout)pass.AddPassOfType<Cutout>();

            Indoors(false);
            Apply();
        }

        /// Takes over the choices from the Video and Graphics pages.
        public void Apply()
        {
            Options.ApplyFrames();
            SetLevel(Options.Rays.at);
            int s = Options.Shadows.at;
            sun.shadows = s > 0 ? LightShadows.Soft : LightShadows.None;
            sun.GetComponent<HDAdditionalLightData>().SetShadowResolution(s == 3 ? 2048 : s == 2 ? 1024 : 512);
            shadow.maxShadowDistance.value = s == 3 ? 220f : s == 2 ? 170f : 110f;
            corners.intensity.value = Options.Corners.at > 0 ? 1.4f : 0f;
            corners.quality.value = (int)(Options.Corners.at == 2 ? ScalableSettingLevelParameter.Level.Medium : ScalableSettingLevelParameter.Level.Low);
            fog.enableVolumetricFog.value = Options.Fog.at > 0;
            fog.quality.value = (int)(Options.Fog.at == 2 ? ScalableSettingLevelParameter.Level.Medium : ScalableSettingLevelParameter.Level.Low);
            bloom.intensity.value = new[] { 0f, 0.16f, 0.32f }[Options.Bloom.at];
            blur.enabled = Options.Blur.at > 0;
            blur.amount = (indoors ? Night : scene).blur * Options.Blur.at * 0.5f;
            rim.enabled = Options.Rim.at == 1;
            hd.antialiasing = Options.Edges.at == 2 ? HDAdditionalCameraData.AntialiasingMode.TemporalAntialiasing
                : Options.Edges.at == 1 ? HDAdditionalCameraData.AntialiasingMode.SubpixelMorphologicalAntiAliasing : HDAdditionalCameraData.AntialiasingMode.None;
            hd.customRenderingSettings = true;
            hd.renderingPathCustomFrameSettingsOverrideMask.mask[(uint)FrameSettingsField.SubsurfaceScattering] = true;
            hd.renderingPathCustomFrameSettings.SetEnabled(FrameSettingsField.SubsurfaceScattering, Options.Scatter.at == 1);
            grade.postExposure.Override(Options.Lift);
        }

        HallView hall;

        /// Warehouse Nine: the sun stands where the sky picture shows it, and the two halls keep its light out.
        public void Evening(HallView view) { hall = view; Indoors(indoors); }

        void Shaded(bool on)
        {
            var hd = sun.GetComponent<HDAdditionalLightData>();
            if (!on) { hd.SetCookie(Texture2D.whiteTexture); return; }
            sun.transform.rotation = Quaternion.LookRotation(hall.Sunlight);
            sun.transform.position = hall.ShadeAt;
            hd.SetCookie(hall.Shade, hall.ShadeSize);
        }

        bool indoors;
        readonly Cutout cutout;

        readonly bool moving; // caustics

        /// The light of one course.
        class Scene
        {
            public Color top, middle, bottom, haze = Color.white, sun, lamp = new Color(1f, 0.80f, 0.58f);
            public float diffusion = 2f, fogLength, fogTop, glow, min, max, lift, blur = 0.8f, lux, lampPower, lampRange, lampOut, lampUp;
            public Vector2 angle;
        }

        static readonly Scene Night = new Scene
        {
            lamp = new Color(1f, 0.86f, 0.70f), top = new Color(0.5f, 0.6f, 1.6f), middle = new Color(5.0f, 3.6f, 7.5f), bottom = new Color(6.5f, 4.2f, 6.0f), diffusion = 3f, fogLength = 900f, fogTop = 220f,
            min = 4.2f, max = 6.8f, blur = 1.6f, sun = new Color(0.62f, 0.72f, 1f), lux = 0.6f, angle = new Vector2(48f, -35f),
            lampPower = 17000f, lampRange = 72f, lampOut = Track.HalfWidth - 2f, lampUp = 9.2f
        };

        /// The car screen: a bright, even studio, so that every line of the car can be seen.
        static readonly Scene Studio = new Scene
        {
            top = new Color(60f, 66f, 78f), middle = new Color(34f, 38f, 48f), bottom = new Color(16f, 18f, 24f), diffusion = 1.5f, fogLength = 420f, // the floor fades away before it ends
            fogTop = 220f,
            min = 5.6f, max = 6.4f, blur = 1.6f, sun = Color.white, lux = 0.6f, angle = new Vector2(48f, -35f)
        };

        static Scene For(string course)
        {
            if (course == "sakura") return new Scene // a hazy pink morning
            {
                top = new Color(95f, 104f, 128f), middle = new Color(420f, 325f, 282f), bottom = new Color(270f, 208f, 178f), fogLength = 330f, fogTop = 130f, glow = 0.75f,
                haze = new Color(1f, 0.93f, 0.92f), min = 6.0f, max = 8.2f, lift = 0.6f, sun = new Color(1f, 0.80f, 0.60f), lux = 700f, angle = new Vector2(27f, 155f),
                lampPower = 5000f, lampRange = 40f, lampOut = Track.HalfWidth + 1.5f, lampUp = 4.4f
            };
            if (course == "satoyama") return new Scene // a golden evening
            {
                top = new Color(260f, 330f, 430f), middle = new Color(760f, 520f, 310f), bottom = new Color(330f, 250f, 170f), fogLength = 3000f, fogTop = 160f, glow = 0.3f,
                haze = new Color(1f, 0.92f, 0.82f), min = 7.0f, max = 9.6f, lift = 0.4f, sun = new Color(1f, 0.76f, 0.52f), lux = 2600f, angle = new Vector2(17f, 232f),
                lampPower = 3000f, lampRange = 30f, lampOut = Track.HalfWidth + 1.5f, lampUp = 4.4f
            };
            if (course == "warehouse") return new Scene // golden sunset: a low sun outside, lamps under the roofs. HallView knows where the sun stands
            {
                top = new Color(130f, 135f, 190f), middle = new Color(520f, 340f, 225f), bottom = new Color(200f, 150f, 110f), diffusion = 2.4f, fogLength = 2400f, fogTop = 160f, glow = 0.45f,
                haze = new Color(1f, 0.90f, 0.78f), min = 5.8f, max = 9.0f, lift = 0.45f, sun = HallView.SunColour, lux = HallView.SunLux, angle = new Vector2(11f, 0f),
                lamp = new Color(1f, 0.88f, 0.70f), lampPower = 90000f, lampRange = 120f, lampOut = 22f, lampUp = 34f
            };
            if (course == "undersea") return new Scene // sunlight through deep water
            {
                top = new Color(70f, 190f, 260f), middle = new Color(7f, 40f, 84f), bottom = new Color(3f, 16f, 34f), diffusion = 1.6f, fogLength = 270f, fogTop = 400f, glow = 0.45f,
                haze = new Color(0.35f, 0.72f, 1f), min = 4.8f, max = 7.4f, lift = 0.45f, sun = new Color(0.62f, 0.92f, 1f), lux = 520f, angle = new Vector2(66f, 30f),
                lamp = new Color(0.45f, 0.92f, 1f), lampPower = 9000f, lampRange = 50f, lampOut = Track.HalfWidth + 1.5f, lampUp = 8f
            };
            return Night;
        }

        /// The showroom always has the night light; outside it is the light of the course.
        public void Indoors(bool inside)
        {
            Scene c = inside ? Studio : scene;
            indoors = inside;
            cutout.on = inside;
            // One car and time to look at it: every pixel gets its own rays
            reflections.fullResolution = inside;
            reflections.mode.value = inside ? RayTracingMode.Quality : RayTracingMode.Performance;
            reflections.sampleCount.value = 2;
            reflections.bounceCount.value = 1;
            reflections.denoiserRadius = inside ? 0.25f : 0.5f;
            sky.top.value = c.top; sky.middle.value = c.middle; sky.bottom.value = c.bottom;
            sky.gradientDiffusion.value = c.diffusion;
            fog.meanFreePath.value = c.fogLength;
            fog.maximumHeight.value = c.fogTop;
            fog.anisotropy.value = c.glow;
            fog.albedo.value = c.haze;
            rim.tint = c.middle * 0.5f;
            exposure.limitMin.value = c.min;
            exposure.limitMax.value = c.max;
            exposure.compensation.value = c.lift;
            blur.amount = c.blur * Options.Blur.at * 0.5f;
            sun.color = c.sun;
            sun.intensity = c.lux;
            sun.transform.rotation = Quaternion.Euler(c.angle.x, c.angle.y, 0f);
            if (hall != null) Shaded(!inside);
        }

        public int Level { get { return level; } }

        /// Point lights are in candela, the moon is in lux.
        public static Light MakeLight(LightType type, Color c, float power, float range, Transform root)
        {
            var g = new GameObject(type + " light");
            g.transform.SetParent(root, false);
            g.AddHDLight(type);
            var l = g.GetComponent<Light>();
            l.color = c;
            l.intensity = power;
            if (range > 0f) l.range = range;
            l.shadows = LightShadows.None;
            return l;
        }

        /// 0 = off (screen-space only), 1 = ray-traced reflections, 2 = also ray-traced bounce light.
        public void SetLevel(int n)
        {
            level = canTrace ? Mathf.Clamp(n, 0, 2) : 0;
            reflections.enabled.value = true;
            reflections.tracing.value = level > 0 ? RayCastingMode.RayTracing : RayCastingMode.RayMarching;
            bounce.enable.value = level > 1;
            bounce.tracing.value = RayCastingMode.RayTracing;
        }

        /// Moves the small pool of real lights along with the craft.
        public void Follow(float s, float x, float h)
        {
            TrackFrame f = track.Sample(s);
            if (moving) // the water above never stands still
            {
                float t = Time.time;
                sun.transform.position = sun.transform.right * (t * 1.1f + 2.5f * Mathf.Sin(t * 0.43f)) + sun.transform.up * (t * 0.6f + 2f * Mathf.Sin(t * 0.31f + 1f));
            }
            underglow.transform.position = f.pos + f.right * x + f.up * Mathf.Max(0.5f, h - 0.7f);
            TrackFrame behind = track.Sample(s - 5f);
            key.transform.position = behind.pos + behind.right * (x - 2.5f) + behind.up * 5.5f;
            int first = Mathf.CeilToInt((s - 60f) / LampGap);
            for (int i = 0; i < lamps.Count; i++)
            {
                // Each light keeps the same lamp until the craft has passed it
                int lamp = first + (((i - first) % lamps.Count) + lamps.Count) % lamps.Count;
                TrackFrame q = track.Sample(lamp * LampGap + 2f);
                float side = lamp % 2 == 0 ? 1f : -1f;
                lamps[i].transform.position = q.pos + q.right * (side * scene.lampOut) + q.up * scene.lampUp;
            }
        }
    }
}
