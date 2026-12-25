using System;
using System.Collections.Generic;
using UnityEngine;

namespace HoverRacer
{
    /// One line on a settings page: a name and a row of values to step through.
    public class Option
    {
        public readonly string name;
        public string[] values;
        public int at, normal;

        public Option(string name, int normal, params string[] values) { this.name = name; this.values = values; this.normal = at = normal; }
        public string Text { get { return values[at]; } }
        public void Step(int by) { at = Mathf.Clamp(at + by, 0, values.Length - 1); }
    }

    /// Everything the player can choose on the Video and Graphics pages. The normal values are the look the game was tuned for.
    public static class Options
    {
        // Video
        public static readonly Option Screens = new Option("Display", 0, "Full screen", "Window");
        public static readonly Option Size = new Option("Resolution", 0, "1920 x 1080");
        public static readonly Option Sync = new Option("V-sync", 1, "Off", "On");
        public static readonly Option Limit = new Option("Frame rate limit", 0, "None", "30", "60", "90", "120", "144");
        public static readonly Option Brightness = new Option("Brightness", 5, "0", "1", "2", "3", "4", "5", "6", "7", "8", "9", "10");
        public static readonly Option View = new Option("Field of view", 1, "Narrow", "Normal", "Wide", "Very wide");
        public static readonly Option Crt = new Option("CRT filter", 1, "Off", "On");
        public static readonly Option Counter = new Option("Frame rate counter", 0, "Off", "On");

        // Graphics
        public static readonly Option Rays = new Option("Ray tracing", 1, "Off", "Reflections", "Full");
        public static readonly Option Shadows = new Option("Shadows", 3, "Off", "Low", "Medium", "High");
        public static readonly Option Corners = new Option("Ambient occlusion", 1, "Off", "Medium", "High");
        public static readonly Option Fog = new Option("Volumetric fog", 1, "Off", "Medium", "High");
        public static readonly Option Bloom = new Option("Bloom", 2, "Off", "Soft", "Full");
        public static readonly Option Blur = new Option("Speed blur", 2, "Off", "Half", "Full");
        public static readonly Option Edges = new Option("Anti-aliasing", 2, "Off", "SMAA", "TAA");
        public static readonly Option Scatter = new Option("Subsurface scattering", 1, "Off", "On");
        public static readonly Option Rim = new Option("Rim light", 1, "Off", "On");
        public static readonly Option Textures = new Option("Textures", 2, "Low", "Medium", "High");

        public static readonly Option[] Video = { Screens, Size, Sync, Limit, Brightness, View, Crt, Counter };
        public static readonly Option[] Graphics = { Rays, Shadows, Corners, Fog, Bloom, Blur, Edges, Scatter, Rim, Textures };

        // The values of Graphics, in the same order. High is the normal look.
        static readonly string[] presetNames = { "Low", "Medium", "High", "Ultra", "Custom" };
        static readonly int[][] presets =
        {
            new[] { 0, 1, 0, 0, 1, 1, 1, 0, 0, 1 },
            new[] { 0, 2, 1, 1, 2, 2, 2, 0, 1, 2 },
            new[] { 1, 3, 1, 1, 2, 2, 2, 1, 1, 2 },
            new[] { 2, 3, 2, 2, 2, 2, 2, 1, 1, 2 }
        };

        /// The checks save under another name, so they never touch the choices of the player.
        static string Key { get { return SelfCheck.Wanted ? "HoverRacer.Check.Option." : "HoverRacer.Option."; } }
        static int shownSize, shownScreens;

        public static float ViewScale { get { return new[] { 0.88f, 1f, 1.1f, 1.2f }[View.at]; } }
        /// In stops.
        public static float Lift { get { return (Brightness.at - 5) * 0.2f; } }
        /// The display mode and size only change when the player confirms, not at each step.
        public static bool Waiting { get { return Size.at != shownSize || Screens.at != shownScreens; } }

        public static Option Find(string name)
        {
            foreach (Option o in Video) if (o.name == name) return o;
            foreach (Option o in Graphics) if (o.name == name) return o;
            return null;
        }

        public static int Preset
        {
            get
            {
                for (int p = 0; p < presets.Length; p++)
                {
                    bool same = true;
                    for (int i = 0; i < Graphics.Length; i++) same &= Graphics[i].at == presets[p][i];
                    if (same) return p;
                }
                return presets.Length;
            }
        }

        public static string PresetName { get { return presetNames[Preset]; } }

        public static void StepPreset(int by)
        {
            int p = Preset == presets.Length ? (by > 0 ? 3 : 2) : Mathf.Clamp(Preset + by, 0, presets.Length - 1);
            for (int i = 0; i < Graphics.Length; i++) Graphics[i].at = presets[p][i];
        }

        public static void Load(bool saved)
        {
            FindSizes();
            if (saved)
            {
                foreach (Option[] page in new[] { Video, Graphics })
                    foreach (Option o in page)
                    {
                        int n = Array.IndexOf(o.values, PlayerPrefs.GetString(Key + o.name, o.values[o.normal]));
                        o.at = n < 0 ? o.normal : n;
                    }
            }
            shownSize = Size.at; shownScreens = Screens.at;
        }

        static void FindSizes()
        {
            var found = new List<string>();
            Resolution own = Screen.currentResolution;
            foreach (Resolution r in Screen.resolutions)
            {
                string s = r.width + " x " + r.height;
                if (r.height >= 720 && r.width >= r.height && !found.Contains(s)) found.Add(s);
            }
            string native = own.width + " x " + own.height;
            if (!found.Contains(native)) found.Add(native);
            Size.values = found.ToArray();
            Size.at = Size.normal = found.IndexOf(native);
        }

        public static void Save()
        {
            foreach (Option o in Video) if (o != Size && o != Screens || !Waiting) PlayerPrefs.SetString(Key + o.name, o.Text);
            foreach (Option o in Graphics) PlayerPrefs.SetString(Key + o.name, o.Text);
            PlayerPrefs.Save();
        }

        public static void ApplyScreen()
        {
            string[] s = Size.Text.Split('x');
            Screen.SetResolution(int.Parse(s[0]), int.Parse(s[1]), Screens.at == 0 ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
            shownSize = Size.at; shownScreens = Screens.at;
        }

        /// Leaves the page without confirming: back to what is on the screen.
        public static void ForgetScreen() { Size.at = shownSize; Screens.at = shownScreens; }

        /// The parts that do not belong to one course. NightLook.Apply does the rest.
        public static void ApplyFrames()
        {
            QualitySettings.globalTextureMipmapLimit = 2 - Textures.at;
            if (SelfCheck.Wanted || Application.isEditor) return;
            QualitySettings.vSyncCount = Sync.at;
            Application.targetFrameRate = Limit.at == 0 ? -1 : int.Parse(Limit.Text); // Unity only uses this with V-sync off
        }
    }
}
