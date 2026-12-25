using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace HoverRacer
{
    /// Every material in the game, built from the textures in Resources/City.
    /// Brightness values are real light units (nits), so the exposure in NightLook matters.
    public class Mats
    {
        public readonly Material road, ground, paint, car, engine, nitro, ghost, pad, studio, softbox, flap;
        readonly Dictionary<string, Material> byName = new Dictionary<string, Material>();
        readonly Shader lit;

        public Mats()
        {
            lit = Shader.Find("HDRP/Lit");
            if (lit == null) { Debug.LogError("HDRP is not active. Use the menu Hover Racer > Set Up Ray Tracing."); lit = Shader.Find("Standard"); }

            foreach (string f in new[] { "Facade_A", "Facade_B", "Facade_C", "Facade_D" })
                byName[f] = Finish(Glow(Textured(f, 1f), Resources.Load<Texture2D>("City/" + f + "_Emissive"), Color.white, 170f));
            byName["Concrete"] = Finish(Textured("Concrete", 1f));
            byName["Metal"] = Finish(Plain(new Color(0.60f, 0.61f, 0.63f), 1f, 0.66f));
            byName["DarkMetal"] = Finish(Plain(new Color(0.19f, 0.20f, 0.22f), 0.5f, 0.62f));
            byName["Signs"] = Finish(Glow(Plain(Color.black, 0f, 0.85f), Resources.Load<Texture2D>("City/Signs"), Color.white, 230f));
            byName["Neon_Cyan"] = Neon(new Color(0.05f, 0.75f, 1f), 900f);
            byName["Neon_Magenta"] = Neon(new Color(1f, 0.06f, 0.45f), 900f);
            byName["Neon_Amber"] = Neon(new Color(1f, 0.42f, 0.04f), 800f);
            byName["Neon_White"] = Neon(new Color(0.85f, 0.92f, 1f), 800f);
            byName["Neon_Red"] = Neon(new Color(1f, 0.03f, 0.02f), 700f);

            // Sakura Forest. The longer name first: Named() takes the first match.
            byName["ToriiBlack"] = Finish(Plain(new Color(0.03f, 0.03f, 0.035f), 0f, 0.45f));
            byName["Torii"] = Finish(Plain(new Color(0.62f, 0.09f, 0.035f), 0f, 0.42f));
            byName["Bark"] = Finish(Picture("Bark", false, 0f));
            byName["Lantern"] = Finish(Glow(Picture("Lantern", false, 0f), Resources.Load<Texture2D>("Sakura/Lantern_Emissive"), Color.white, 3500f));
            byName["Blossom"] = Finish(Picture("Blossom", true, 30f)); // a little glow stands in for sun shining through the petals
            byName["Tree"] = Finish(Picture("Tree", true, 24f));
            byName["Bush"] = Finish(Picture("Bush", true, 9f));
            byName["Petals"] = Finish(Picture("Petals", true, 0f));
            Material floor = Picture("Floor_Base", false, 0f);
            floor.SetTexture("_NormalMap", Resources.Load<Texture2D>("Sakura/Floor_Normal"));
            byName["Floor"] = Finish(floor);
            Material petal = Plain(new Color(0.95f, 0.66f, 0.74f), 0f, 0.3f);
            BothSides(petal);
            petal.SetColor("_EmissiveColor", new Color(1f, 0.6f, 0.7f) * 90f);
            byName["FallingPetal"] = Finish(petal);
            byName["Strip_Pink"] = Neon(new Color(1f, 0.30f, 0.52f), 2200f);
            byName["Strip_Warm"] = Neon(new Color(1f, 0.62f, 0.26f), 2000f);

            byName["Strip_White"] = Neon(new Color(0.85f, 0.93f, 1f), 2000f);
            byName["Strip_Coral"] = Neon(new Color(1f, 0.16f, 0.09f), 1500f);

            // Warehouse Nine
            const string Kit = "Scenery/";
            byName["Boxes"] = Finish(Picture("Boxes", false, 0f, Kit));
            byName["RackBeam"] = Finish(Plain(new Color(0.75f, 0.20f, 0.02f), 0f, 0.5f));
            byName["RackPost"] = Finish(Plain(new Color(0.05f, 0.11f, 0.24f), 0f, 0.5f));
            byName["CraneYellow"] = Finish(Plain(new Color(0.80f, 0.43f, 0.02f), 0f, 0.55f));
            byName["Hazard"] = Finish(Picture("Hazard", false, 0f, Kit));
            byName["Forklift"] = Finish(Picture("Forklift", false, 0f, Kit));
            Material slab = Textured("Concrete", 0.6f);
            slab.SetColor("_BaseColor", new Color(0.98f, 0.86f, 0.72f));
            byName["HallFloor"] = Finish(slab);
            byName["HallWall"] = Finish(Plain(new Color(0.36f, 0.36f, 0.35f), 0f, 0.3f));
            byName["HallBeam"] = Finish(Plain(new Color(0.22f, 0.23f, 0.24f), 0f, 0.4f));
            byName["HallLamp"] = Neon(new Color(1f, 0.90f, 0.76f), 5200f);
            foreach (string s in new[] { "Truck", "Van", "Stacker", "Pallet", "WorkerA", "WorkerB", "Shutter" }) byName[s] = Finish(Picture(s, false, 0f, Kit));
            foreach (var c in new[] { new KeyValuePair<string, Color>("SteelRed", new Color(0.50f, 0.09f, 0.06f)), new KeyValuePair<string, Color>("SteelBlue", new Color(0.06f, 0.20f, 0.44f)), new KeyValuePair<string, Color>("SteelGreen", new Color(0.07f, 0.30f, 0.20f)),
                new KeyValuePair<string, Color>("SteelWhite", new Color(0.78f, 0.77f, 0.73f)), new KeyValuePair<string, Color>("SteelOrange", new Color(0.80f, 0.32f, 0.06f)), new KeyValuePair<string, Color>("SteelTeal", new Color(0.05f, 0.38f, 0.40f)) })
            {
                Material steel = Picture("Steel", false, 0f, Kit);
                steel.SetColor("_BaseColor", c.Value);
                byName[c.Key] = Finish(steel);
            }
            Material yard = Picture("Asphalt", false, 0f, Kit);
            yard.SetFloat("_Smoothness", 0.55f);
            byName["Asphalt"] = Finish(yard);
            byName["LineWhite"] = Finish(Plain(new Color(0.75f, 0.75f, 0.72f), 0f, 0.4f));
            byName["Window"] = Neon(new Color(1f, 0.82f, 0.55f), 900f);
            byName["Wand"] = Neon(new Color(1f, 0.35f, 0.12f), 2600f);

            // The military base round it
            foreach (var c in new[] { new KeyValuePair<string, Color>("BaseRibOlive", new Color(0.36f, 0.38f, 0.26f)), new KeyValuePair<string, Color>("BaseRibSand", new Color(0.72f, 0.63f, 0.48f)),
                new KeyValuePair<string, Color>("BaseRibGrey", new Color(0.60f, 0.62f, 0.62f)), new KeyValuePair<string, Color>("BaseSkin", new Color(0.66f, 0.62f, 0.54f)) })
            {
                Material rib = Picture("BaseRib", false, 0f, Kit);
                rib.SetColor("_BaseColor", c.Value);
                rib.SetFloat("_MetallicRemapMax", 0.25f);
                if (c.Key == "BaseSkin") Glow(rib, Resources.Load<Texture2D>("Scenery/BaseRib"), Color.white, 1f); // HallView works out how much
                byName[c.Key] = Finish(rib);
            }
            foreach (string s in new[] { "BaseConcrete", "BaseEarth", "BasePaint" }) byName[s] = Finish(Picture(s, false, 0f, Kit));
            byName["BaseParts"] = Finish(Glow(Picture("BaseParts", false, 0f, Kit), Resources.Load<Texture2D>("Scenery/BaseParts_Emissive"), Color.white, 1500f));
            byName["BaseDome"] = Finish(Plain(new Color(0.80f, 0.80f, 0.77f), 0f, 0.45f));
            Material army = Picture("Truck", false, 0f, Kit);
            army.SetColor("_BaseColor", new Color(0.42f, 0.44f, 0.29f));
            byName["ArmyTruck"] = Finish(army);
            byName["SkySunset"] = Backdrop("Sunset", 1000f);

            // Landmarks
            byName["LmBambooWall"] = Finish(Picture("Bamboo", true, 14f, Kit)); // before LmBamboo, see above
            byName["LmLeaf"] = Finish(Picture("BambooLeaf", true, 16f, Kit));
            byName["TuftBlue"] = Finish(Picture("TuftBlue", true, 22f, Kit));
            byName["TuftYellow"] = Finish(Picture("TuftYellow", true, 22f, Kit));
            byName["FieldBlue"] = Finish(Picture("FieldBlue", false, 30f, Kit));
            byName["FieldYellow"] = Finish(Picture("FieldYellow", false, 60f, Kit));
            byName["LmStone"] = Finish(Picture("LmStone", false, 0f, Kit));
            Material tiles = Picture("BaseRib", false, 0f, Kit); // the ribs stand for rows of roof tiles
            tiles.SetColor("_BaseColor", new Color(0.30f, 0.33f, 0.36f)); tiles.SetFloat("_MetallicRemapMax", 0f);
            byName["LmRoof"] = Finish(tiles);
            foreach (var c in new[] { new KeyValuePair<string, Color>("LmBamboo", new Color(0.36f, 0.42f, 0.17f)), new KeyValuePair<string, Color>("LmGreen", new Color(0.06f, 0.22f, 0.12f)), new KeyValuePair<string, Color>("LmPlaster", new Color(0.86f, 0.84f, 0.79f)),
                new KeyValuePair<string, Color>("LmHull", new Color(0.035f, 0.037f, 0.042f)), new KeyValuePair<string, Color>("LmRust", new Color(0.36f, 0.07f, 0.05f)), new KeyValuePair<string, Color>("LmArmy", new Color(0.40f, 0.42f, 0.22f)),
                new KeyValuePair<string, Color>("LmTrack", new Color(0.05f, 0.05f, 0.05f)), new KeyValuePair<string, Color>("LmJet", new Color(0.42f, 0.45f, 0.48f)), new KeyValuePair<string, Color>("LmCargo", new Color(0.62f, 0.65f, 0.66f)) })
                byName[c.Key] = Finish(Plain(c.Value, 0f, 0.42f));
            byName["LmGold"] = Finish(Plain(new Color(0.85f, 0.56f, 0.16f), 1f, 0.65f));
            byName["LmGlass"] = Finish(Plain(new Color(0.02f, 0.025f, 0.035f), 0f, 0.9f));
            Material dome = Plain(new Color(0.85f, 0.80f, 0.70f), 0f, 0.45f); // lit from inside
            dome.SetColor("_EmissiveColor", new Color(1f, 0.62f, 0.28f) * 420f);
            byName["LmDome"] = Finish(dome);

            // Landmarks of Shibuya Crossing, Sunken Shrine and Satoyama Road
            byName["LmScreen"] = Finish(Picture("LmScreen", false, 420f, Kit));
            byName["Sunflower"] = Finish(Picture("Sunflower", true, 20f, Kit));
            byName["FieldSun"] = Finish(Picture("FieldSun", false, 40f, Kit));
            Lit("LmTowerRed", new Color(0.75f, 0.10f, 0.03f), new Color(1f, 0.07f, 0.01f), 130f);
            Lit("LmTowerWhite", new Color(0.85f, 0.80f, 0.74f), new Color(1f, 0.80f, 0.60f), 70f);
            Lit("LmWarm", new Color(0.9f, 0.6f, 0.3f), new Color(1f, 0.55f, 0.20f), 900f);
            Lit("LmJellyArm", new Color(0.95f, 0.7f, 0.5f), new Color(1f, 0.52f, 0.30f), 420f); // before LmJelly
            Lit("LmJelly", new Color(0.95f, 0.45f, 0.1f), new Color(1f, 0.30f, 0.05f), 620f);
            Lit("LmLava", new Color(0.9f, 0.25f, 0.03f), new Color(1f, 0.16f, 0.01f), 2600f);
            Lit("LmFoam", new Color(0.86f, 0.91f, 0.94f), new Color(0.8f, 0.9f, 1f), 60f);
            Lit("LmSteam", new Color(0.88f, 0.88f, 0.88f), new Color(1f, 0.9f, 0.8f), 40f);
            Lit("LmWreckDark", new Color(0.12f, 0.15f, 0.11f), new Color(0.05f, 0.12f, 0.10f), 60f); // before LmWreck
            Lit("LmWreck", new Color(0.40f, 0.45f, 0.30f), new Color(0.12f, 0.24f, 0.18f), 95f);
            Material old = Picture("LmStone", false, 0f, Kit);
            old.SetColor("_BaseColor", new Color(0.62f, 0.78f, 0.62f));
            Glow(old, Resources.Load<Texture2D>(Kit + "LmStone"), new Color(0.45f, 0.85f, 0.75f), 260f); // the sea lets little light through, so what lies in it shines a little
            byName["LmReefStone"] = Finish(old);
            foreach (var c in new[] { new KeyValuePair<string, Color>("LmVent", new Color(0.10f, 0.085f, 0.075f)),
                new KeyValuePair<string, Color>("LmSmoke", new Color(0.05f, 0.05f, 0.055f)), new KeyValuePair<string, Color>("LmCoach", new Color(0.34f, 0.045f, 0.045f)), new KeyValuePair<string, Color>("LmThatch", new Color(0.42f, 0.32f, 0.17f)),
                new KeyValuePair<string, Color>("LmBalRed", new Color(0.75f, 0.05f, 0.04f)), new KeyValuePair<string, Color>("LmBalBlue", new Color(0.03f, 0.15f, 0.58f)), new KeyValuePair<string, Color>("LmBalYellow", new Color(0.92f, 0.58f, 0.04f)),
                new KeyValuePair<string, Color>("LmBalWhite", new Color(0.86f, 0.84f, 0.79f)), new KeyValuePair<string, Color>("LmBalGreen", new Color(0.04f, 0.38f, 0.15f)) })
                byName[c.Key] = Finish(Plain(c.Value, 0f, c.Key == "LmThatch" || c.Key == "LmSmoke" ? 0.12f : 0.35f));

            // Satoyama Road
            Material meadow = Picture("Grass", false, 0f, Kit);
            meadow.SetTexture("_NormalMap", Resources.Load<Texture2D>("Scenery/Grass_Normal"));
            byName["Meadow"] = Finish(meadow);
            Material flood = Plain(new Color(0.035f, 0.045f, 0.04f), 0f, 0.97f);
            flood.SetTexture("_NormalMap", Resources.Load<Texture2D>("Noise/Water_Normal"));
            flood.SetFloat("_NormalScale", 0.10f);
            byName["PaddyWater"] = Finish(flood);
            Material rice = Picture("Rice", false, 0f, Kit);
            rice.SetFloat("_SmoothnessRemapMin", 0f); // its mask was painted by hand: use it as it is
            rice.SetColor("_BaseColor", new Color(0.72f, 1f, 0.55f)); // keeps the young rice green in the golden light
            byName["PaddyRice"] = Finish(rice);
            byName["Minka"] = Finish(Glow(Picture("Minka", false, 0f, Kit), Resources.Load<Texture2D>("Scenery/Minka_Emissive"), Color.white, 1600f));
            byName["PoleWood"] = Finish(Plain(new Color(0.12f, 0.08f, 0.05f), 0f, 0.3f));
            byName["Wire"] = Finish(Plain(new Color(0.02f, 0.02f, 0.02f), 0f, 0.2f));
            Material cedar = Picture("Cedar", true, 12f, Kit);
            cedar.SetColor("_BaseColor", new Color(0.50f, 0.62f, 0.48f)); // the low sun makes them too light
            byName["Cedar"] = Finish(cedar);
            byName["SkyClouds"] = Backdrop("Sky", 1250f);
            byName["SkyFuji"] = Backdrop("Fuji", 1050f);

            // Sunken Shrine. CoralB and CoralC come before Coral, see above.
            foreach (string f in new[] { "CoralB", "CoralC", "Coral" }) byName[f] = Finish(Picture(f, false, 10f, Kit));
            byName["Reef"] = Finish(Picture("Reef", true, 16f, Kit));
            byName["Kelp"] = Finish(Picture("Kelp", true, 10f, Kit));
            byName["Fish"] = Finish(Picture("Fish", true, 45f, Kit));
            byName["Whale"] = Finish(Picture("Whale", false, 14f, Kit));
            byName["Shrine"] = Finish(Picture("Shrine", false, 4f, Kit));
            byName["SunkenWood"] = Finish(Plain(new Color(0.16f, 0.13f, 0.09f), 0f, 0.25f));
            byName["Ring"] = Finish(Plain(new Color(0.42f, 0.47f, 0.50f), 0.6f, 0.6f));
            Material sand = Picture("Sand", false, 0f, Kit);
            sand.SetTexture("_NormalMap", Resources.Load<Texture2D>("Scenery/Sand_Normal"));
            byName["Sand"] = Finish(sand);
            Material bubble = Plain(new Color(0.6f, 0.8f, 0.9f), 0f, 0.8f);
            BothSides(bubble);
            bubble.SetColor("_EmissiveColor", new Color(0.35f, 0.8f, 1f) * 110f);
            byName["Bubble"] = Finish(bubble);

            road = Finish(Textured("Road", 0.8f));
            // Repairs, worn driving lines, seams and markings on the road
            byName["RoadPatch"] = Tinted(new Color(1.35f, 1.33f, 1.3f), 0.4f);
            byName["RoadWorn"] = Tinted(new Color(0.42f, 0.42f, 0.43f), 0.68f);
            byName["RoadRed"] = Finish(Plain(new Color(0.55f, 0.045f, 0.03f), 0f, 0.5f));
            byName["RoadStud"] = Neon(new Color(1f, 0.80f, 0.45f), 1500f);
            Material ads = Plain(Color.white, 0f, 0.45f);
            ads.SetTexture("_BaseColorMap", Resources.Load<Texture2D>("City/Signs"));
            byName["RoadAds"] = Finish(Glow(ads, Resources.Load<Texture2D>("City/Signs"), Color.white, 160f));
            byName["RoadArrow"] = Neon(new Color(1f, 0.50f, 0.06f), 700f);
            byName["Spark"] = Neon(new Color(1f, 0.50f, 0.14f), 22000f);
            ground = Textured("Road", 0.8f);
            ground.SetTextureScale("_BaseColorMap", new Vector2(400f, 400f));
            Finish(ground);
            paint = Finish(Plain(new Color(0.78f, 0.78f, 0.76f), 0f, 0.6f));
            car = Textured("Car", 1f, "Car/");
            // A clear coat over the paint gives the wet, polished look
            car.SetFloat("_MaterialID", 1f);
            car.SetFloat("_CoatMask", 0.6f);
            var carLights = Resources.Load<Texture2D>("Car/Car_Emissive");
            if (carLights != null) Glow(car, carLights, Color.white, 420f);
            Finish(car);
            flap = Plain(new Color(0.025f, 0.026f, 0.03f), 0f, 0.55f); HDMaterial.ValidateMaterial(flap); // the airbrakes: smooth satin black
            engine = Neon(new Color(0.15f, 0.75f, 1f), 1600f);
            nitro = Neon(new Color(1f, 0.16f, 0.55f), 2400f);
            ghost = Neon(new Color(0.42f, 0.2f, 1f), 160f);
            studio = Plain(new Color(0.02f, 0.022f, 0.03f), 0f, 0.90f);
            studio.SetFloat("_ReceivesSSR", 0f); // the floor has a planar mirror of its own, see Showroom
            studio.SetFloat("_NormalScale", 0f);
            Grain(studio, 5f, 0f);
            Finish(studio);
            studio.SetFloat("_AORemapMin", 1f);
            studio.SetFloat("_SmoothnessRemapMin", 0.9f); studio.SetFloat("_SmoothnessRemapMax", 0.9f); // even, or the mirror shows waves
            softbox = Finish(Glow(Plain(Color.black, 0f, 0.3f), SoftEdges(), new Color(0.98f, 0.985f, 1f), 1900f));
            pad = Neon(new Color(1f, 0.6f, 0.08f), 700f);

            // Light passes through petals, leaves and coral, and goes a little way into skin
            foreach (string f in new[] { "Blossom", "Tree", "Petals", "FallingPetal" }) Soft(f, Leaf, 0.7f, 0.25f);
            foreach (string f in new[] { "LmBambooWall", "LmLeaf", "TuftBlue", "TuftYellow", "Sunflower", "Bush", "Cedar", "Kelp", "Fish", "PaddyRice", "Meadow" }) Soft(f, Leaf, 0.5f, 0.45f);
            foreach (string f in new[] { "CoralB", "CoralC", "Coral", "Reef" }) Soft(f, Skin, 1f, 0.6f);
            foreach (string f in new[] { "WorkerA", "WorkerB", "Whale" }) Soft(f, Skin, 0.5f, 1f);
        }

        // The two scattering profiles that come with HDRP. They are in the default volume, and a material finds them by number.
        const int Leaf = 1081692787, Skin = 1075477546;

        void Soft(string name, int profile, float amount, float thickness)
        {
            Material m = byName[name];
            m.SetFloat("_MaterialID", 0f);
            m.SetFloat("_DiffusionProfileHash", System.BitConverter.ToSingle(System.BitConverter.GetBytes(profile), 0));
            m.SetFloat("_SubsurfaceMask", amount);
            m.SetFloat("_TransmissionEnable", thickness < 1f ? 1f : 0f);
            m.SetFloat("_Thickness", thickness);
            if (thickness < 0.3f) m.SetColor("_BaseColor", new Color(1f, 0.87f, 0.93f)); // light through a petal keeps its pink
            Finish(m);
        }

        /// Gives a material the small faults of a real surface: noise in its colour, relief and shine.
        static void Real(Material m)
        {
            if (m.shader.name != "HDRP/Lit") return;
            bool bare = m.GetTexture("_BaseColorMap") == null;
            if (bare && m.GetColor("_EmissiveColor").maxColorComponent > 0f) return; // lamps
            float s = m.GetFloat("_Smoothness");
            if (bare)
            {
                // No picture: lay the noise on from three sides, 4 m a tile
                m.SetFloat("_UVBase", 5f);
                m.SetFloat("_TexWorldScale", 0.25f);
                if (m.GetTexture("_NormalMap") == null) m.SetTexture("_NormalMap", Resources.Load<Texture2D>("Noise/Noise_Normal"));
                if (m.GetFloat("_NormalScale") == 1f) m.SetFloat("_NormalScale", 0.5f);
                m.SetTexture("_MaskMap", Resources.Load<Texture2D>("Noise/Noise_Mask"));
                m.SetFloat("_MetallicRemapMin", m.GetFloat("_Metallic"));
                m.SetFloat("_MetallicRemapMax", m.GetFloat("_Metallic"));
            }
            if (bare || m.GetFloat("_SmoothnessRemapMin") < 0f)
            {
                float room = s > 0.85f ? 0.05f : 0.18f; // water and mirrors stay smooth
                m.SetFloat("_SmoothnessRemapMin", Mathf.Max(0f, s - room));
                m.SetFloat("_SmoothnessRemapMax", Mathf.Min(0.98f, s + room));
            }
            if (m.GetTexture("_DetailMap") == null) Grain(m, bare ? 5f : 9f, s > 0.85f ? 0.15f : 0.7f);
        }

        static void Grain(Material m, float tiles, float amount)
        {
            m.SetTexture("_DetailMap", Resources.Load<Texture2D>("Noise/Noise_Detail"));
            m.SetTextureScale("_DetailMap", new Vector2(tiles, tiles));
            m.SetFloat("_DetailAlbedoScale", amount);
            m.SetFloat("_DetailNormalScale", amount);
            m.SetFloat("_DetailSmoothnessScale", amount);
        }

        /// Every material, for the demo build: Unity only packs shader versions that a saved material uses.
        public IEnumerable<KeyValuePair<string, Material>> All()
        {
            foreach (KeyValuePair<string, Material> p in byName) yield return p;
            yield return new KeyValuePair<string, Material>("Road", road);
            yield return new KeyValuePair<string, Material>("Ground", ground);
            yield return new KeyValuePair<string, Material>("Paint", paint);
            yield return new KeyValuePair<string, Material>("Car", car);
            // Matt paint has no clear coat, which is a different version of the shader
            var matt = new Material(car);
            matt.SetFloat("_CoatMask", 0f);
            HDMaterial.ValidateMaterial(matt);
            yield return new KeyValuePair<string, Material>("CarMatt", matt);
            yield return new KeyValuePair<string, Material>("Engine", engine);
            yield return new KeyValuePair<string, Material>("Nitro", nitro);
            yield return new KeyValuePair<string, Material>("GhostCar", ghost);
            yield return new KeyValuePair<string, Material>("Pad", pad);
            yield return new KeyValuePair<string, Material>("Studio", studio);
            yield return new KeyValuePair<string, Material>("Softbox", softbox);
        }

        /// Swaps the plain materials that came with the Blender file for the real ones.
        public Material Named(string name)
        {
            Material m;
            foreach (KeyValuePair<string, Material> p in byName)
                if (name.StartsWith(p.Key)) return p.Value;
            return byName.TryGetValue("DarkMetal", out m) ? m : null;
        }

        /// Paint that shines a little by itself.
        void Lit(string name, Color paint, Color light, float nits)
        {
            Material m = Plain(paint, 0f, 0.4f);
            m.SetColor("_EmissiveColor", light * nits);
            byName[name] = Finish(m);
        }

        Material Plain(Color c, float metallic, float smoothness)
        {
            var m = new Material(lit) { enableInstancing = true };
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_Smoothness", smoothness);
            return m;
        }

        Material Textured(string name, float bump, string folder = "City/")
        {
            Material m = Plain(Color.white, 0f, 0.5f);
            if (name == "Car") Grain(m, 16f, 0.16f); else Grain(m, name == "Road" ? 5f : 12f, name == "Road" ? 0.3f : 0.6f); // paint only gets a trace
            m.SetTexture("_BaseColorMap", Resources.Load<Texture2D>(folder + name + "_Base"));
            m.SetTexture("_MaskMap", Resources.Load<Texture2D>(folder + name + "_Mask"));
            m.SetTexture("_NormalMap", Resources.Load<Texture2D>(folder + name + "_Normal"));
            m.SetFloat("_NormalScale", bump);
            return m;
        }

        /// A material from one picture. Cut-outs are see-through and show from both sides.
        Material Picture(string name, bool cutout, float nits, string folder = "Sakura/")
        {
            Material m = Plain(Color.white, 0f, 0.18f);
            var map = Resources.Load<Texture2D>(folder + name);
            m.SetTexture("_BaseColorMap", map);
            string own = folder + name.Replace("_Base", "");
            m.SetTexture("_NormalMap", Resources.Load<Texture2D>(own + "_Normal"));
            var mask = Resources.Load<Texture2D>(own + "_Mask");
            if (mask != null)
            {
                m.SetTexture("_MaskMap", mask);
                m.SetFloat("_SmoothnessRemapMin", -1f); // Real() works out the range
            }
            if (cutout)
            {
                BothSides(m);
                m.SetFloat("_AlphaCutoffEnable", 1f);
                m.SetFloat("_AlphaCutoff", 0.42f);
            }
            if (nits > 0f) Glow(m, map, Color.white, nits);
            return m;
        }

        /// A picture in the sky: it shines by itself, and fog and light do not touch it.
        static Material Backdrop(string name, float nits)
        {
            var m = new Material(Shader.Find("HDRP/Unlit"));
            var map = Resources.Load<Texture2D>("Scenery/" + name);
            m.SetFloat("_SurfaceType", 1f);
            m.SetFloat("_BlendMode", 0f);
            m.SetFloat("_EnableFogOnTransparent", 0f);
            m.SetFloat("_TransparentSortPriority", name == "Sky" ? -20f : -10f); // the mountain in front of the clouds
            m.SetFloat("_DoubleSidedEnable", 1f);
            m.SetTexture("_UnlitColorMap", map);
            m.SetColor("_UnlitColor", new Color(0f, 0f, 0f, 1f));
            return Finish(Glow(m, map, Color.white, nits));
        }

        static void BothSides(Material m)
        {
            m.SetFloat("_DoubleSidedEnable", 1f);
            m.SetFloat("_DoubleSidedNormalMode", 2f); // same light on both sides
        }

        static Material Glow(Material m, Texture2D map, Color c, float nits)
        {
            if (map != null) m.SetTexture("_EmissiveColorMap", map);
            m.SetColor("_EmissiveColor", c.linear * nits);
            return m;
        }

        Material Tinted(Color c, float smoothness)
        {
            Material m = Textured("Road", 0.8f);
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", smoothness);
            return Finish(m);
        }

        /// Bright in the middle and fading to nothing at the rim, like a photographer's lamp.
        /// A lamp with a sharp rim draws a ragged outline in paint that is not perfectly flat.
        static Texture2D SoftEdges()
        {
            const int n = 128;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, true, true) { name = "Soft lamp", wrapMode = TextureWrapMode.Clamp };
            var c = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float u = Mathf.Abs((x + 0.5f) / n * 2f - 1f), v = Mathf.Abs((y + 0.5f) / n * 2f - 1f);
                    float a = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(0.15f, 1f, u)) * Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(0.35f, 1f, v));
                    c[y * n + x] = new Color(a, a, a, 1f);
                }
            t.SetPixels(c); t.Apply(true);
            return t;
        }

        Material Neon(Color c, float nits)
        {
            Material m = Plain(Color.black, 0f, 0.3f);
            m.SetColor("_EmissiveColor", c * nits); // colour is already linear
            return Finish(m);
        }

        static Material Finish(Material m)
        {
            Real(m);
            HDMaterial.ValidateMaterial(m);
            return m;
        }
    }
}
