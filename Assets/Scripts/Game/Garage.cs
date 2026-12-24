using System;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace HoverRacer
{
    [Serializable]
    public class CarColour
    {
        public string name, about, skin, main, accent, finish;
        public float coat;
    }

    [Serializable]
    public class CarBody
    {
        public string id, name, kanji, about;
        public float jetX, jetY, jetZ, jetSize, flapX, flapY, flapZ;
        public CarColour[] colours;
    }

    /// The cars from Resources/Car/bodies.json, the player's choice, and the paint on it.
    /// The first car has painted skins (one texture set each). The others mix two colours into one texture set.
    public class Garage
    {
        [Serializable] class File { public CarBody[] bodies; }

        const string BodyKey = "HoverRacer.Body", ColourKey = "HoverRacer.Colour.";

        public readonly CarBody[] bodies;
        readonly Material car;
        readonly Shader mix;
        RenderTexture baseMap, maskMap;

        public int Body { get; private set; }
        public int Colour { get; private set; }
        public CarBody Now { get { return bodies[Body]; } }
        public CarColour Paint { get { return Now.colours[Colour]; } }

        public Garage(Material car)
        {
            this.car = car;
            mix = Resources.Load<Shader>("Shaders/PaintMix");
            bodies = JsonUtility.FromJson<File>(Resources.Load<TextAsset>("Car/bodies").text).bodies;
            PickBody(PlayerPrefs.GetInt(BodyKey, 0));
        }

        /// Each body remembers its last colour.
        public void PickBody(int n)
        {
            Body = (n + bodies.Length) % bodies.Length;
            if (!SelfCheck.Wanted) PlayerPrefs.SetInt(BodyKey, Body);
            PickColour(PlayerPrefs.GetInt(ColourKey + Now.id, 0));
        }

        public void PickColour(int n)
        {
            int count = Now.colours.Length;
            Colour = (n % count + count) % count;
            if (!SelfCheck.Wanted) PlayerPrefs.SetInt(ColourKey + Now.id, Colour);
            Coat(car, Now, Paint, ref baseMap, ref maskMap, 2048);
        }

        /// A material of its own for a rival. Give it back with Scrap.
        public Material Copy(CarBody body, CarColour colour)
        {
            var m = new Material(car);
            RenderTexture a = null, b = null;
            Coat(m, body, colour, ref a, ref b, 1024);
            return m;
        }

        public void Scrap(Material m)
        {
            foreach (string map in new[] { "_BaseColorMap", "_MaskMap" })
            {
                var t = m.GetTexture(map) as RenderTexture;
                if (t != null && t != baseMap && t != maskMap) { t.Release(); UnityEngine.Object.Destroy(t); }
            }
            UnityEngine.Object.Destroy(m);
        }

        public Texture2D Picture(int colour) { return Resources.Load<Texture2D>("UI/Cars/" + Now.id + "_" + colour); }

        void Coat(Material car, CarBody body, CarColour c, ref RenderTexture baseMap, ref RenderTexture maskMap, int size)
        {
            string path = "Car/" + body.id + "_";
            if (string.IsNullOrEmpty(c.main))
            {
                if (!string.IsNullOrEmpty(c.skin)) path = "Car/Skins/" + c.skin + "_";
                car.SetTexture("_BaseColorMap", Resources.Load<Texture2D>(path + "Base"));
                car.SetTexture("_MaskMap", Resources.Load<Texture2D>(path + "Mask"));
                car.SetFloat("_CoatMask", c.coat);
            }
            else
            {
                bool metal = c.finish == "metal", matte = c.finish == "matte";
                if (baseMap == null)
                {
                    baseMap = Target(size, RenderTextureReadWrite.sRGB);
                    maskMap = Target(size, RenderTextureReadWrite.Linear);
                }
                var m = new Material(mix);
                Color main, accent;
                ColorUtility.TryParseHtmlString(c.main, out main);
                ColorUtility.TryParseHtmlString(c.accent, out accent);
                m.SetColor("_Main", main);
                m.SetColor("_Accent", accent);
                m.SetFloat("_Metal", metal ? 0.75f : matte ? 0.1f : 0f);
                m.SetFloat("_Smooth", metal ? 0.80f : matte ? 0.42f : 0.86f);
                m.SetTexture("_Zones", Resources.Load<Texture2D>(path + "Zones"));
                RenderTexture old = RenderTexture.active;
                Graphics.Blit(Resources.Load<Texture2D>(path + "Rest"), baseMap, m, 0);
                Graphics.Blit(Resources.Load<Texture2D>(path + "Mask"), maskMap, m, 1);
                RenderTexture.active = old;
                UnityEngine.Object.Destroy(m);
                car.SetTexture("_BaseColorMap", baseMap);
                car.SetTexture("_MaskMap", maskMap);
                car.SetFloat("_CoatMask", matte ? 0f : metal ? 0.8f : 0.7f);
            }
            car.SetTexture("_NormalMap", Resources.Load<Texture2D>("Car/" + body.id + "_Normal")); // each body has its own
            car.SetTexture("_EmissiveColorMap", Resources.Load<Texture2D>(path + "Emissive"));
            HDMaterial.ValidateMaterial(car);
        }

        static RenderTexture Target(int size, RenderTextureReadWrite space)
        {
            return new RenderTexture(size, size, 0, RenderTextureFormat.ARGB32, space)
            { useMipMap = true, autoGenerateMips = true, filterMode = FilterMode.Trilinear, anisoLevel = 4, wrapMode = TextureWrapMode.Repeat };
        }
    }
}
