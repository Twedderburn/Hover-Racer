using System.Collections.Generic;
using UnityEngine;

namespace HoverRacer
{
    /// Drawing helpers for the menus and dials. Everything is laid out for a 1080 pixel high screen.
    public static class Display
    {
        public static readonly Color Cyan = new Color32(0x3f, 0xe0, 0xff, 255), Pink = new Color32(0xff, 0x2e, 0x84, 255);
        public static readonly Color White = Color.white, Dim = new Color32(0xa4, 0xaf, 0xc1, 255), Soft = new Color32(0xdf, 0xe5, 0xef, 255);

        public static float Width { get; private set; }
        public static float Height { get; private set; }

        static Matrix4x4 screen, whole;
        static float scale;
        static Font heavy, light;
        static Texture2D arrow;
        static readonly Dictionary<int, GUIStyle> styles = new Dictionary<int, GUIStyle>();
        static Material ring;

        public static void Begin()
        {
            scale = Mathf.Max(Screen.height / 1080f, 0.5f);
            screen = GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            Width = Screen.width / scale; Height = Screen.height / scale;
            whole = screen;
            if (heavy != null) return;
            heavy = Resources.Load<Font>("Fonts/SairaExtraCondensed-ExtraBold"); // Unity 6.3 only draws with fonts that are in the project
            light = Resources.Load<Font>("Fonts/SairaExtraCondensed-SemiBold"); // for small text
            arrow = Resources.Load<Texture2D>("UI/Brake");
        }

        /// From here everything is drawn into a part of the screen: 0..1 from the top, and how big. Whole() ends it.
        public static void Part(float top, float share, float size)
        {
            float full = Screen.height / scale;
            screen = GUI.matrix = whole * Matrix4x4.TRS(new Vector3(0f, full * top, 0f), Quaternion.identity, new Vector3(size, size, 1f));
            Width = Screen.width / scale / size; Height = full * share / size;
        }

        public static void Whole()
        {
            screen = GUI.matrix = whole;
            Width = Screen.width / scale; Height = Screen.height / scale;
        }

        /// A point in the world, in the units of this screen. z is the distance; negative is behind the camera.
        public static Vector3 At(Camera cam, Vector3 point)
        {
            Vector3 p = cam.WorldToScreenPoint(point);
            Vector3 q = screen.inverse.MultiplyPoint3x4(new Vector3(p.x, Screen.height - p.y, 0f));
            return new Vector3(q.x, q.y, p.z);
        }

        /// y is the middle of the first line. align: 0 = left, 1 = centre, 2 = right.
        public static void Text(string s, float x, float y, float size, Color c, int align = 0, bool italic = false, float wrap = 0f)
        {
            int key = Mathf.RoundToInt(size) * 16 + align * 4 + (italic ? 2 : 0);
            GUIStyle g;
            if (!styles.TryGetValue(key, out g))
            {
                g = new GUIStyle { font = size < 32f ? light : heavy, fontSize = Mathf.RoundToInt(size * (size < 32f ? 1.2f : 1.08f)), /* a narrow font looks small */ fontStyle = italic ? FontStyle.Italic : FontStyle.Normal, clipping = TextClipping.Overflow };
                g.alignment = align == 0 ? TextAnchor.MiddleLeft : align == 1 ? TextAnchor.MiddleCenter : TextAnchor.MiddleRight;
                g.normal.textColor = Color.white;
                styles[key] = g;
            }
            g.normal.textColor = c.gamma; // text skips the step from linear light to screen colours
            if (wrap > 0f)
            {
                g.wordWrap = true; g.alignment = TextAnchor.UpperLeft;
                GUI.Label(new Rect(x, y - size * 0.6f, wrap, size * 6f), s, g);
                g.wordWrap = false; g.alignment = TextAnchor.MiddleLeft;
            }
            else GUI.Label(new Rect(align == 0 ? x : align == 1 ? x - 1000f : x - 2000f, y - size, 2000f, size * 2f), s, g);
        }

        /// A Japanese name from UI/Kanji. y is the middle.
        public static void Kanji(string name, float x, float y, float size, Color c)
        {
            var t = Resources.Load<Texture2D>("UI/Kanji/" + name);
            if (t == null) return;
            Color old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(new Rect(x, y - size * 0.6f, size * 1.2f * t.width / t.height, size * 1.2f), t);
            GUI.color = old;
        }

        /// A small triangle. Degrees: 0 = left, 90 = up, 180 = right, 270 = down.
        public static void Arrow(float x, float y, float size, float degrees, Color c) { Turned(arrow, x, y, size, size, degrees, c); }

        /// Text with a dark edge, for reading over the race.
        public static void Lit(string s, float x, float y, float size, Color c, int align = 1)
        {
            Text(s, x + 1.5f, y + 2f, size, new Color(0f, 0f, 0f, 0.65f * c.a), align);
            Text(s, x, y, size, c, align);
        }

        public static float WidthOf(string s, float size)
        {
            Text("", 0f, -100f, size, Color.clear);
            return styles[Mathf.RoundToInt(size) * 16].CalcSize(new GUIContent(s)).x;
        }

        public static void Box(float x, float y, float w, float h, Color c)
        {
            Color old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture);
            GUI.color = old;
        }

        /// A box that leans to the right, like the menu cards.
        public static void Slant(float x, float y, float w, float h, Color c)
        {
            Matrix4x4 skew = Matrix4x4.identity;
            skew.m01 = -0.176f;
            GUI.matrix = screen * Matrix4x4.Translate(new Vector3(x + w * 0.5f, y + h * 0.5f, 0f)) * skew;
            Box(-w * 0.5f, -h * 0.5f, w, h, c);
            GUI.matrix = screen;
        }

        public static void Picture(Texture t, float x, float y, float w, float h, float alpha = 1f)
        {
            if (t == null) return;
            Color old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.DrawTexture(new Rect(x, y, w, h), t, ScaleMode.StretchToFill, true);
            GUI.color = old;
        }

        /// Fills the screen, keeping the picture's shape.
        public static void Backdrop(Texture t)
        {
            if (t != null) GUI.DrawTexture(new Rect(0f, 0f, Width, Height), t, ScaleMode.ScaleAndCrop, false);
        }

        public static void Turned(Texture t, float cx, float cy, float w, float h, float degrees, Color c, bool flip = false)
        {
            if (t == null) return;
            Color old = GUI.color;
            GUI.color = c;
            GUI.matrix = screen * Matrix4x4.TRS(new Vector3(cx, cy, 0f), Quaternion.Euler(0f, 0f, degrees), new Vector3(flip ? -1f : 1f, 1f, 1f));
            GUI.DrawTextureWithTexCoords(new Rect(-w * 0.5f, -h * 0.5f, w, h), t, new Rect(0f, 0f, 1f, 1f));
            GUI.matrix = screen;
            GUI.color = old;
        }

        /// Part of a ring. Degrees from straight up, clockwise.
        public static void Ring(float cx, float cy, float radius, float width, float from, float to, Color c, float soft = 0f)
        {
            if (Event.current.type != EventType.Repaint || to <= from) return;
            if (ring == null) ring = new Material(Resources.Load<Shader>("Shaders/Ring"));
            float size = radius * 2f + width * 2f + soft * 4f;
            ring.SetVector("_Color", c); // as a vector, or Unity darkens it
            ring.SetFloat("_Size", size); ring.SetFloat("_Radius", radius); ring.SetFloat("_Width", width); ring.SetFloat("_Soft", soft);
            ring.SetFloat("_From", from / 360f); ring.SetFloat("_To", to / 360f);
            Graphics.DrawTexture(new Rect(cx - size * 0.5f, cy - size * 0.5f, size, size), Texture2D.whiteTexture, ring);
        }

        public static void Dot(float x, float y, float r, Color c) { Ring(x, y, r * 0.5f, r, 0f, 360f, c); }

        /// A slanted picture card. The picked one has a bright edge.
        public static void Card(Texture t, float x, float y, float w, float h, bool on)
        {
            const float lean = 0.176f;
            Matrix4x4 skew = Matrix4x4.identity;
            skew.m01 = -lean;
            GUI.matrix = screen * Matrix4x4.Translate(new Vector3(x + w * 0.5f, y + h * 0.5f, 0f)) * skew;
            if (on) { Box(-w * 0.5f - 12f, -h * 0.5f - 12f, w + 24f, h + 24f, new Color(0.25f, 0.88f, 1f, 0.18f)); Box(-w * 0.5f - 5f, -h * 0.5f - 5f, w + 10f, h + 10f, Cyan); }
            if (t != null)
            {
                // The picture itself stays upright: each thin strip is moved back
                Color old = GUI.color;
                GUI.color = on ? Color.white : new Color(0.72f, 0.72f, 0.72f);
                int n = Mathf.CeilToInt(h / 4f);
                float shape = w / h * t.height / t.width; // share of the picture that fits
                float uw = Mathf.Min(1f, shape), vh = Mathf.Min(1f, 1f / shape), zoom = 0.88f;
                uw *= zoom; vh *= zoom;
                for (int i = 0; i < n; i++)
                {
                    float a = (float)i / n, mid = (a + 0.5f / n - 0.5f) * h;
                    GUI.DrawTextureWithTexCoords(new Rect(-w * 0.5f, (a - 0.5f) * h, w, h / n + 0.4f), t, new Rect(0.5f - uw * 0.5f - lean * mid * uw / w, 0.5f + vh * (0.5f - a - 1f / n), uw, vh / n));
                }
                GUI.color = old;
            }
            GUI.matrix = screen;
        }

        /// One key cap. x is its left edge.
        public static void Cap(string s, float x, float y, float size)
        {
            float w = CapWidth(s, size), h = size * 1.6f;
            Box(x, y - h * 0.5f, w, h, new Color(1f, 1f, 1f, 0.8f));
            Box(x + 2f, y - h * 0.5f + 2f, w - 4f, h - 4f, new Color(0.03f, 0.04f, 0.06f, 0.96f));
            Text(s, x + w * 0.5f, y, size, White, 1);
        }

        public static float CapWidth(string s, float size) { return Mathf.Max(size * 1.6f, WidthOf(s, size) + size); }

        /// The row of key hints at the bottom of every menu: key, meaning, key, meaning ...
        public static void Keys(params string[] p)
        {
            float x = 110f, y = Height - 53f;
            for (int i = 0; i + 1 < p.Length; i += 2)
            {
                bool upDown = p[i] == "UpDown", sides = p[i] == "LeftRight";
                float w = upDown || sides ? 70f : WidthOf(p[i], 22f) + 24f;
                Box(x, y - 18f, w, 36f, new Color(1f, 1f, 1f, 0.7f));
                Box(x + 2f, y - 16f, w - 4f, 32f, new Color(0.03f, 0.04f, 0.06f, 0.94f));
                if (upDown || sides) { Arrow(x + 22f, y, 24f, upDown ? 90f : 0f, White); Arrow(x + 48f, y, 24f, upDown ? 270f : 180f, White); }
                else Text(p[i], x + w * 0.5f, y, 22f, White, 1);
                Text(p[i + 1], x + w + 12f, y, 24f, White);
                x += w + 12f + WidthOf(p[i + 1], 24f) + 34f;
            }
        }
    }

    /// The shape of a lap, drawn once: used on the course screen and as the map in the race.
    public class CourseMap
    {
        const int Size = 512;
        public readonly Texture2D picture;
        public readonly float length;
        readonly Track track;
        public Track Course { get { return track; } }
        readonly Vector2 middle;
        readonly float zoom;

        public CourseMap(Track track)
        {
            this.track = track;
            length = track.Length;
            Vector2 lo = new Vector2(1e9f, 1e9f), hi = -lo;
            for (int i = 0; i < track.Count; i++) { Vector3 p = track.Raw(i).pos; var q = new Vector2(p.x, p.z); lo = Vector2.Min(lo, q); hi = Vector2.Max(hi, q); }
            middle = (lo + hi) * 0.5f;
            zoom = 0.86f / Mathf.Max(hi.x - lo.x, hi.y - lo.y);

            var near = new float[Size * Size];
            for (int i = 0; i < near.Length; i++) near[i] = 99f;
            const int reach = 16;
            for (int i = 0; i < track.Count; i++)
            {
                Vector2 q = At(track.Raw(i).pos) * Size;
                q.y = Size - q.y;
                for (int y = Mathf.Max(0, (int)q.y - reach); y <= Mathf.Min(Size - 1, (int)q.y + reach); y++)
                    for (int x = Mathf.Max(0, (int)q.x - reach); x <= Mathf.Min(Size - 1, (int)q.x + reach); x++)
                    {
                        float dx = x + 0.5f - q.x, dy = y + 0.5f - q.y, d = Mathf.Sqrt(dx * dx + dy * dy);
                        if (d < near[y * Size + x]) near[y * Size + x] = d;
                    }
            }
            var c = new Color32[Size * Size];
            for (int i = 0; i < c.Length; i++)
            {
                float line = Mathf.Clamp01(7.7f - near[i]), dark = Mathf.Clamp01((16f - near[i]) / 9f) * 0.55f;
                float a = line + dark * (1f - line);
                byte v = (byte)(a > 0f ? 255f * line / a : 0f);
                c[i] = new Color32(v, v, v, (byte)(255f * a));
            }
            picture = new Texture2D(Size, Size, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
            picture.SetPixels32(c);
            picture.Apply(true, true);
        }

        /// 0..1 across the picture, y down.
        Vector2 At(Vector3 p) { return new Vector2(0.5f + (p.x - middle.x) * zoom, 0.5f - (p.z - middle.y) * zoom); }

        public void Draw(float x, float y, float size, float alpha, float s = -1f, RaceField field = null, Racer me = null)
        {
            Display.Picture(picture, x, y, size, size, alpha);
            Vector2 a = At(track.Sample(0f).pos) * size;
            Display.Dot(x + a.x, y + a.y, size * 0.042f, Display.Pink);
            if (s < 0f) return;
            if (field != null)
                foreach (Racer r in field.cars)
                {
                    if (r == me) continue;
                    Vector2 q = At(track.Sample(r.sim.state.s).pos) * size;
                    Display.Dot(x + q.x, y + q.y, size * 0.046f, new Color(0f, 0f, 0f, 0.8f));
                    Display.Dot(x + q.x, y + q.y, size * 0.034f, r.seat >= 0 ? Display.Pink : (Color)new Color32(0xff, 0xb0, 0x2e, 255));
                }
            Vector2 b = At(track.Sample(s).pos) * size;
            Display.Dot(x + b.x, y + b.y, size * 0.062f, new Color(0f, 0.05f, 0.08f, 0.7f));
            Display.Dot(x + b.x, y + b.y, size * 0.048f, Display.Cyan);
        }
    }

    /// The race display: dials at the bottom right, map and place at the bottom left.
    public class Dials
    {
        readonly Texture2D faces, fast, tank, brake;
        float shown, level;

        public Dials()
        {
            faces = Resources.Load<Texture2D>("UI/Dials");
            fast = Resources.Load<Texture2D>("UI/NeedleSpeed");
            tank = Resources.Load<Texture2D>("UI/NeedleNitro");
            brake = Resources.Load<Texture2D>("UI/Brake");
        }

        public void Draw(CraftState c, CraftInput input, LapRecorder laps, CourseMap map, float trackLength, RaceField field, CraftTuning tuning, float rate, Racer me = null)
        {
            float X = Display.Width - 596f, Y = Display.Height - 468f;
            if (Event.current.type == EventType.Repaint)
            {
                shown = Mathf.Lerp(shown, c.Speed * rate * 3.6f, 1f - Mathf.Exp(-14f * Time.deltaTime));
                level = Mathf.Lerp(level, c.nitro, 1f - Mathf.Exp(-14f * Time.deltaTime));
            }
            Display.Picture(faces, X, Y, 560f, 440f);

            // speed
            float cx = X + 396f, cy = Y + 276f;
            Display.Turned(fast, cx, cy, 20f, 320f, -120f + 240f * Mathf.Clamp(shown, 0f, 710f) / 700f, Color.white);
            Display.Lit(Mathf.RoundToInt(c.Speed * rate * 3.6f).ToString(), cx, cy - 6f, 72f, Display.White);
            for (int side = -1; side <= 1; side += 2)
            {
                float on = side < 0 ? input.brakeLeft : input.brakeRight;
                Color amber = new Color(1f, 0.69f, 0.18f, 1f);
                if (on > 0.05f) Display.Dot(cx + side * 54f, cy + 114f, 26f, new Color(amber.r, amber.g, amber.b, 0.22f * on));
                Display.Turned(brake, cx + side * 54f, cy + 114f, 40f, 40f, 0f, on > 0.05f ? amber : new Color(1f, 1f, 1f, 0.3f), side > 0);
            }

            // nitro
            cx = X + 122f; cy = Y + 336f;
            float end = -120f + 240f * level;
            Color fuel = c.burning ? Display.Pink : c.nitro >= 0.1f ? Display.Cyan : new Color32(0xaa, 0xb3, 0xc2, 255);
            Display.Ring(cx, cy, 80f, 9f, -120f, 120f, new Color(1f, 1f, 1f, 0.22f));
            if (c.burning) Display.Ring(cx, cy, 80f, 10f, -120f, end, new Color(fuel.r, fuel.g, fuel.b, 0.5f), 9f);
            Display.Ring(cx, cy, 80f, 9f, -120f, end, fuel);
            Display.Turned(tank, cx, cy, 40f, 188f, end, Color.white);

            if (laps != null) TopBar(c, laps, map, trackLength, field, me);

            map.Draw(52f, Display.Height - 298f, 250f, 0.9f, c.s, field, me);
            if (field == null) return;
            string place = me.place.ToString();
            float left = 60f, line = Display.Height - 372f;
            Display.Text(place, left + 3f, line + 4f, 150f, new Color(0f, 0f, 0f, 0.6f), 0, true);
            Display.Text(place, left, line, 150f, Display.White, 0, true);
            left += Display.WidthOf(place, 150f) + 18f;
            Display.Text("/ " + RaceField.Size, left + 2f, line + 29f, 54f, new Color(0f, 0f, 0f, 0.6f), 0, true);
            Display.Text("/ " + RaceField.Size, left, line + 27f, 54f, Display.Soft, 0, true);
        }

        /// Lap, time and gap in one slanted bar at the top, with a line below that fills up as the lap goes by.
        static void TopBar(CraftState c, LapRecorder laps, CourseMap map, float trackLength, RaceField field, Racer me)
        {
            const float wide = 660f, high = 84f, top = 26f;
            float mid = Display.Width * 0.5f, line = top + high * 0.5f;
            Display.Slant(mid - wide * 0.5f, top, wide, high, new Color(0.016f, 0.02f, 0.05f, 0.5f));
            Display.Slant(mid - 142f, top, 284f, high, new Color(0.016f, 0.02f, 0.05f, 0.35f));

            int all = field != null ? RaceField.Laps : 1, now = field != null ? Mathf.Clamp(c.lap, 0, all - 1) : 0;
            Display.Text("Lap", mid - 296f, line, 28f, Display.Dim, 0, true);
            string lap = field != null ? (now + 1).ToString() : Mathf.Max(1, c.lap + 1).ToString();
            Display.Text(lap, mid - 244f, line - 2f, 60f, Display.White, 0, true);
            if (field != null) Display.Text("/ " + all, mid - 240f + Display.WidthOf(lap, 60f) + 8f, line + 6f, 32f, Display.Dim, 0, true);
            Display.Text(Clock(laps.lapTime), mid, line - 2f, 72f, Display.White, 1, true);

            Color good = new Color32(0x66, 0xff, 0xa0, 255), bad = new Color32(0xff, 0x9a, 0x90, 255);
            string gapText = "";
            bool ahead = true;
            if (field != null)
            {
                // Seconds to the car in front, or to the one behind when leading
                Racer other = field.order[me.place == 1 ? 1 : me.place - 2];
                float seconds = Mathf.Abs(other.Progress(map.Course) - me.Progress(map.Course)) / Mathf.Max(40f, c.Speed);
                ahead = me.place == 1;
                gapText = (ahead ? "+" : "-") + seconds.ToString("0.0") + " s";
            }
            else if (laps.Running && laps.best != null)
            {
                float gap = laps.lapTime - laps.best.TimeAt(c.s);
                ahead = gap <= 0f;
                gapText = gap.ToString("+0.00;-0.00");
            }
            bool best = laps.best != null;
            Display.Text(gapText, mid + 300f, best ? line - 15f : line, 42f, ahead ? good : bad, 2, true);
            if (best) Display.Text("Best " + Clock(laps.best.time), mid + 292f, line + 24f, 24f, Display.Dim, 2, true);

            const float gapWide = 8f;
            float part = (wide - gapWide * (all - 1)) / all, y = top + high + 7f, left = mid - wide * 0.5f - 8f;
            for (int i = 0; i < all; i++)
            {
                float x = left + i * (part + gapWide), done = i < now ? 1f : i > now || !laps.Running ? 0f : Mathf.Clamp01(c.s / trackLength);
                Display.Slant(x, y, part, 8f, new Color(1f, 1f, 1f, 0.28f));
                if (done > 0f) Display.Slant(x, y, part * done, 8f, i == now ? Display.Cyan : Display.White);
            }
        }

        public static string Clock(float t)
        {
            int m = (int)(t / 60f);
            return m + ":" + (t - m * 60f).ToString("00.00");
        }
    }
}
