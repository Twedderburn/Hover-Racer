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
        public string skins; // folder of the painted skins, if it is not Skins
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

        // The car selection screen has finer models of the same cars (Resources/Car/Show, in the same order)
        readonly CarBody[] fine;
        Material finePaint;
        RenderTexture fineBase, fineMask;
        string fineId;

        public int Body { get; private set; }
        public int Colour { get; private set; }
        public CarBody Now { get { return bodies[Body]; } }
        public CarColour Paint { get { return Now.colours[Colour]; } }

        public Garage(Material car)
        {
            this.car = car;
            mix = Resources.Load<Shader>("Shaders/PaintMix");
            bodies = JsonUtility.FromJson<File>(Resources.Load<TextAsset>("Car/bodies").text).bodies;
            var show = Resources.Load<TextAsset>("Car/Show/bodies");
            fine = show != null ? JsonUtility.FromJson<File>(show.text).bodies : bodies;
            for (int i = 0; i < fine.Length; i++) fine[i].colours = bodies[i].colours;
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

        /// The chosen car for the selection screen, and its paint. The paint is always the same material.
        public CarBody Fine { get { return fine[Body]; } }
        public Material FinePaint()
        {
            if (finePaint == null)
            {
                finePaint = new Material(car);
                foreach (string s in new[] { "_DetailAlbedoScale", "_DetailNormalScale", "_DetailSmoothnessScale" }) finePaint.SetFloat(s, 0f); // the grain would break up the reflections
                finePaint.SetColor("_EmissiveColor", Color.white * 130f); // the lamps are seen from close by
            }
            var zones = Resources.Load<Texture2D>("Car/" + Fine.id + "_Zones");
            int size = zones != null ? zones.width : 2048;
            if (fineBase != null && fineBase.width != size)
            {
                fineBase.Release(); fineMask.Release();
                UnityEngine.Object.Destroy(fineBase); UnityEngine.Object.Destroy(fineMask);
                fineBase = fineMask = null;
            }
            Coat(finePaint, Fine, Paint, ref fineBase, ref fineMask, size);
            if (fineId != null && fineId != Fine.id) // the big pictures of the car before this one leave the memory again
                foreach (string map in new[] { "_Rest", "_Zones", "_Base", "_Mask", "_Normal", "_Emissive", "_Coat" })
                {
                    var old = Resources.Load<Texture2D>("Car/" + fineId + map);
                    if (old != null) Resources.UnloadAsset(old);
                }
            fineId = Fine.id;
            return finePaint;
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
                if (!string.IsNullOrEmpty(c.skin)) path = "Car/" + (string.IsNullOrEmpty(body.skins) ? "Skins/" : body.skins) + c.skin + "_";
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
            car.SetTexture("_CoatMaskMap", Resources.Load<Texture2D>("Car/" + body.id + "_Coat")); // where the clear coat is: not on rubber and plastic
            HDMaterial.ValidateMaterial(car);
        }

        static RenderTexture Target(int size, RenderTextureReadWrite space)
        {
            return new RenderTexture(size, size, 0, RenderTextureFormat.ARGB32, space)
            { useMipMap = true, autoGenerateMips = true, filterMode = FilterMode.Trilinear, anisoLevel = 4, wrapMode = TextureWrapMode.Repeat };
        }
    }
}
