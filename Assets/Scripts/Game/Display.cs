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

        /// The matrix of the part or page that is drawn now.
        public static Matrix4x4 Layout { get { return screen; } }
        /// Where the menu page is on the screen: x, y, width and height, 0 to 1.
        public static Rect PagePart { get { float s = Mathf.Min(Screen.width / 1920f, Screen.height / 1080f), w = 1920f * s / Screen.width, h = 1080f * s / Screen.height; return new Rect(0.5f - w * 0.5f, 0.5f - h * 0.5f, w, h); } }

        /// The menus always have 1920 x 1080, in the middle of the screen.
        public static void Page()
        {
            float s = Mathf.Min(Screen.width / 1920f, Screen.height / 1080f);
            screen = GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 1920f * s) * 0.5f, (Screen.height - 1080f * s) * 0.5f, 0f), Quaternion.identity, new Vector3(s, s, 1f));
            Width = 1920f; Height = 1080f;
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
            Display.Dot(x + a.x, y + a.y, size * 0.042f, Tape.Light[0]);
            if (s < 0f) return;
            if (field != null)
                foreach (Racer r in field.cars)
                {
                    if (r == me) continue;
                    Vector2 q = At(track.Sample(r.sim.state.s).pos) * size;
                    Display.Dot(x + q.x, y + q.y, size * 0.046f, new Color(0f, 0f, 0f, 0.8f));
                    Display.Dot(x + q.x, y + q.y, size * 0.034f, r.seat >= 0 ? Tape.Light[3] : Tape.Cream);
                }
            Vector2 b = At(track.Sample(s).pos) * size;
            Display.Dot(x + b.x, y + b.y, size * 0.062f, new Color(0f, 0.05f, 0.08f, 0.7f));
            Display.Dot(x + b.x, y + b.y, size * 0.048f, Tape.Light[2]);
        }
    }

    /// The race display. Everything stays at the edges: place on the left, speed on the right with stripes that run off the screen.
    public class Dials
    {
        float shown, level, push, news;
        int last = -1;

        public void Draw(CraftState c, CraftInput input, LapRecorder laps, CourseMap map, float trackLength, RaceField field, float rate, Racer me = null)
        {
            float w = Display.Width, h = Display.Height, dt = Time.deltaTime;
            shown = Mathf.Lerp(shown, c.Speed * rate * 3.6f, 1f - Mathf.Exp(-14f * dt));
            level = Mathf.Lerp(level, c.nitro, 1f - Mathf.Exp(-14f * dt));
            push = Mathf.MoveTowards(push, c.burning ? 1f : 0f, dt * 5f);

            // Speed: the number never comes nearer to the middle than the last quarter of the screen
            float x = w - 474f, y = h - 168f;
            float at = x + Mathf.Max(Tape.Show(Mathf.RoundToInt(shown).ToString(), x, y, 84f, Tape.Cream, 0, 330f), 60f) + 26f;
            float fast = Mathf.Clamp01(shown / 700f) * 1.06f;
            for (int i = 0; i < 5; i++)
            {
                float share = Mathf.Min(1f, fast * new[] { 0.9f, 1f, 0.96f, 0.84f, 0.7f }[i]), from = at - i * 6f;
                share = Mathf.Lerp(share, 1f, push);
                float flutter = push * 0.10f * Mathf.Sin(Time.time * (31f + i * 7f));
                Tape.Trail(from, y + 1f + i * 17f, (w + 10f - from) * share, 13f, Tape.Fade(Tape.Light[i], 0.9f + flutter), 0.85f * push);
            }
            Tape.Text("KM/H", w - 256f, h - 58f, 17f, Tape.Cream);
            for (int i = 0; i < 6; i++) // nitro
            {
                float full = Mathf.Clamp01(level * 6f - i);
                Color fuel = c.burning ? Tape.Light[1] : c.nitro >= 0.1f ? Tape.Light[2] : Tape.Cream;
                Tape.Block(w - 470f + i * 34f, h - 56f, 30f, 11f, Tape.Fade(Tape.Cream, 0.24f));
                if (full > 0.02f) Tape.Block(w - 470f + i * 34f, h - 56f, 4f + 26f * full, 11f, fuel);
            }
            for (int side = 0; side < 2; side++) // airbrakes, only while they are out
            {
                float on = side == 0 ? input.brakeLeft : input.brakeRight, cx = side == 0 ? w - 450f : w - 110f;
                if (on <= 0.05f) continue;
                Tape.Chevron(cx, h - 234f, 30f, 44f, Tape.Fade(Tape.Light[2], side == 0 ? 1f : 0.5f), side == 1);
                Tape.Chevron(cx + 24f, h - 234f, 30f, 44f, Tape.Fade(Tape.Light[2], side == 0 ? 0.5f : 1f), side == 1);
            }

            map.Draw(w - 262f, 36f, 220f, 0.95f, c.s, field, me);
            if (laps != null) TopLines(c, laps, map, trackLength, field, me, dt);
            if (field == null) return;
            for (int i = 0; i < 5; i++) Tape.Box(10f, h - 168f + i * 20f, 126f, 15f, Tape.Light[i]);
            float wide = Tape.Show(me.place.ToString(), 156f, h - 172f, 100f, Tape.Cream);
            Tape.Show("/" + RaceField.Size, 156f + wide + 12f, h - 112f, 40f, Tape.Cream);
        }

        /// Time and lap in the middle of the top. The gap comes up below them for a moment when there is news.
        void TopLines(CraftState c, LapRecorder laps, CourseMap map, float trackLength, RaceField field, Racer me, float dt)
        {
            float mid = Display.Width * 0.5f;
            Tape.Show(Clock(laps.lapTime), mid, 44f, 42f, Tape.Cream, 1);
            Tape.Text(field != null ? "LAP " + (Mathf.Clamp(c.lap, 0, RaceField.Laps - 1) + 1) + "/" + RaceField.Laps : "LAP " + Mathf.Max(1, c.lap + 1), mid, 102f, 20f, Tape.Cream, 1);

            string gap = "";
            bool ahead = true;
            if (field != null)
            {
                // Seconds to the car in front, or to the one behind when leading
                Racer other = field.order[me.place == 1 ? 1 : me.place - 2];
                float seconds = Mathf.Abs(other.Progress(map.Course) - me.Progress(map.Course)) / Mathf.Max(40f, c.Speed);
                ahead = me.place == 1;
                gap = (ahead ? "+" : "-") + seconds.ToString("0.0");
            }
            else if (laps.Running && laps.best != null)
            {
                float d = laps.lapTime - laps.best.TimeAt(c.s);
                ahead = d <= 0f;
                gap = d.ToString("+0.00;-0.00");
            }
            int now = c.lap * 300 + (int)(c.s / trackLength * 3f) * 100 + (field != null ? me.place : 0);
            if (now != last) { last = now; news = laps.Running ? 3f : 0f; }
            news -= dt;
            if (news > 0f && gap != "")
            {
                float a = Mathf.Clamp01(news * 4f) * Mathf.Clamp01((3f - news) * 8f);
                Tape.Box(mid - 76f, 138f, 152f, 38f, Tape.Fade(ahead ? Tape.Light[3] : Tape.Light[0], a), 6f);
                Tape.Show(gap, mid, 146f, 22f, new Color(0.05f, 0.02f, 0.03f, a), 1, 130f);
            }
            else if (field == null && laps.best != null) Tape.Text("BEST " + Clock(laps.best.time), mid, 142f, 15f, Tape.Cream, 1);
        }

        public static string Clock(float t)
        {
            int m = (int)(t / 60f);
            return m + ":" + (t - m * 60f).ToString("00.00");
        }
    }
}
