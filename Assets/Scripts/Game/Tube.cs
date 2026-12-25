using UnityEngine;

namespace HoverRacer
{
    /// The television that shows the menus and the race display. Everything flat is drawn into a texture first
    /// (Open), then goes through the CRT filter onto the screen (Menu, Race). It can also switch off (Fall) and come on again (Rise).
    public class Tube
    {
        /// Where the camera draws while a menu is open, and which of those pixels are the car.
        public static RenderTexture Scene, Mask;

        const float FallTime = 0.52f, DarkTime = 0.42f; // seconds until it is dark, and the shortest darkness
        const float FadeTime = 0.9f, FlickAt = 0.75f;   // the race fades up, then its display comes on

        /// How the race display comes on: seconds, brightness. Art/make_tape_sounds.py has the same table, so the buzz fits.
        static readonly Vector2[] Flick =
        {
            new Vector2(0f, 0f), new Vector2(.05f, .9f), new Vector2(.09f, .15f), new Vector2(.16f, .55f), new Vector2(.20f, .1f), new Vector2(.30f, 1f),
            new Vector2(.34f, .4f), new Vector2(.42f, .85f), new Vector2(.50f, .6f), new Vector2(.62f, .95f), new Vector2(.70f, .8f), new Vector2(.90f, 1f)
        };

        readonly Material crt;
        RenderTexture ui, soft, wide, spare, spareWide, before;
        float off = -1f, up = 99f, jolt;
        bool buzzed = true;

        public Tube() { crt = new Material(Resources.Load<Shader>("Shaders/Crt")); }

        /// Switched off, or on its way.
        public bool Off { get { return off >= 0f; } }
        public bool Dark { get { return off >= FallTime + DarkTime; } }
        public float DarkFor { get { return off - FallTime; } }
        /// How much of the race is still hidden by black: 1 to 0.
        public float Black { get { return Mathf.SmoothStep(1f, 0f, up / FadeTime); } }
        /// The race display is on, or flickers. The countdown waits for it.
        public bool Awake { get { return up >= FlickAt; } }

        public void Fall() { if (off < 0f) off = 0f; }
        public void Rise() { off = -1f; up = 0f; buzzed = false; jolt = 0f; }
        /// A menu comes on, or changes.
        public void Warm(float how) { off = -1f; up = 99f; buzzed = true; jolt = Mathf.Max(jolt, how); }

        /// Once per frame, also while the game stands still.
        public void Tick(Sounds sounds)
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            if (off >= 0f) off += dt;
            else if (up < 99f) up += dt;
            jolt = Mathf.MoveTowards(jolt, 0f, dt * 3.2f);
            if (!buzzed && Awake) { buzzed = true; sounds.TvOn(); }
        }

        static float Flicker(float t)
        {
            for (int i = 1; i < Flick.Length; i++)
                if (t < Flick[i].x) return Mathf.Lerp(Flick[i - 1].y, Flick[i].y, Mathf.InverseLerp(Flick[i - 1].x, Flick[i].x, t));
            return t < 0f ? 0f : 1f;
        }

        // ---- Textures ----

        static RenderTexture Make(string name, int w, int h, RenderTextureFormat f, RenderTextureReadWrite rw)
        {
            var t = new RenderTexture(Mathf.Max(1, w), Mathf.Max(1, h), 0, f, rw) { name = name, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, useMipMap = false };
            t.Create();
            return t;
        }

        static void Drop(RenderTexture t) { if (t != null) { t.Release(); Object.Destroy(t); } }

        /// Makes the textures fit the screen.
        public void Fit()
        {
            int w = Screen.width, h = Screen.height;
            if (ui != null && ui.width == w && ui.height == h) return;
            foreach (RenderTexture t in new[] { ui, soft, wide, spare, spareWide, Scene, Mask }) Drop(t);
            ui = Make("Flat picture", w, h, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear); // holds screen colours as they are
            Scene = Make("Menu camera", w, h, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Mask = Make("Menu car", w, h, RenderTextureFormat.R8, RenderTextureReadWrite.Linear);
            soft = Make("Glow", w / 4, h / 4, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear); spare = Make("Glow 2", w / 4, h / 4, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear);
            wide = Make("Wide glow", w / 16, h / 16, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear); spareWide = Make("Wide glow 2", w / 16, h / 16, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear);
        }

        // ---- Drawing, only in Repaint ----

        /// From here everything flat goes into the texture.
        public void Open()
        {
            before = RenderTexture.active;
            RenderTexture.active = ui;
            GL.sRGBWrite = false;
            GL.Clear(true, true, Color.clear);
        }

        void Close(bool page)
        {
            GL.PushMatrix();
            crt.SetFloat("_First", 1f); Blur(ui, soft, spare);
            crt.SetFloat("_First", 0f); Blur(soft, wide, spareWide);
            GL.PopMatrix();
            RenderTexture.active = before;
            GL.sRGBWrite = false;
            GUI.matrix = Matrix4x4.identity;
            Rect r = page ? Display.PagePart : new Rect(0f, 0f, 1f, 1f);
            crt.SetVector("_Region", new Vector4(r.x, r.y, r.width, r.height));
            crt.SetVector("_Screen", new Vector4(Screen.width * r.width, Screen.height * r.height, 0f, 0f));
            crt.SetTexture("_Soft", soft); crt.SetTexture("_Wide", wide);
            crt.SetFloat("_On", Options.Crt.at);
            crt.SetFloat("_Clock", Time.unscaledTime % 600f);
        }

        void Blur(RenderTexture from, RenderTexture to, RenderTexture between)
        {
            crt.SetVector("_Step", new Vector4(1f / to.width, 0f, 0f, 0f)); Graphics.Blit(from, between, crt, 2);
            crt.SetFloat("_First", 0f);
            crt.SetVector("_Step", new Vector4(0f, 1f / to.height, 0f, 0f)); Graphics.Blit(between, to, crt, 2);
        }

        void Put(int pass) { Graphics.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), ui, crt, pass); }

        /// Ends Open: shows it as a menu.
        public void Menu(float level)
        {
            Close(true);
            bool on = Options.Crt.at == 1;
            crt.SetFloat("_Jolt", on ? jolt * jolt : 0f);
            crt.SetFloat("_Level", level * (on ? 1f - jolt * (0.30f + 0.25f * Mathf.Sin(Time.unscaledTime * 95f)) : 1f));
            Put(0);
        }

        /// Ends Open: shows it on top of the race.
        public void Race()
        {
            Close(false);
            float t = up - FlickAt;
            crt.SetFloat("_Haze", Mathf.Clamp01(1f - t / 1.0f));
            crt.SetFloat("_Level", Flicker(t));
            Put(1);
        }

        /// The last menu picture falls together, then black.
        public void Falling()
        {
            crt.SetFloat("_Off", Mathf.Clamp01(off / FallTime));
            crt.SetFloat("_Jolt", 0f);
            GUI.matrix = Matrix4x4.identity;
            Put(4);
        }

        /// The showroom car in the middle of cx, cy. high: height of the whole camera picture in layout units.
        public void Car(float cx, float cy, float high)
        {
            float w = high * Screen.width / Screen.height;
            crt.SetTexture("_Mask", Mask);
            Graphics.DrawTexture(new Rect(cx - w * 0.5f, cy - high * 0.5f, w, high), Scene, crt, 3);
        }
    }

    /// The parts of the tape box look: lettering by the height of its capitals, boxes, labels, stripes.
    public static class Tape
    {
        public static readonly Color Paper = Hex(0xF4EAD3), Cream = Hex(0xF7EEDA), Ink = Hex(0x111111), Card = Color.white, Red = Hex(0xE4261B), Yellow = Hex(0xF9B61A), Grey = Hex(0x4a4436), Pale = Hex(0xcfc3a6);
        /// The five stripes on paper, and as light on the tube.
        public static readonly Color[] Stripes = { Red, Hex(0xF26A1B), Yellow, Hex(0x12A08A), Hex(0x1C4FA0) };
        public static readonly Color[] Light = { Hex(0xFF3A2A), Hex(0xFF8420), Hex(0xFFD02E), Hex(0x1FE3BE), Hex(0x3E8CFF) };

        static Material shape;
        static Font show, plain;
        static readonly System.Collections.Generic.Dictionary<int, GUIStyle> styles = new System.Collections.Generic.Dictionary<int, GUIStyle>();

        static Color Hex(int n) { return new Color32((byte)(n >> 16), (byte)(n >> 8), (byte)n, 255); }
        public static Color Fade(Color c, float a) { c.a *= a; return c; }

        // ---- Lettering. y is the top of the capitals, size their height. It returns the width. max squeezes long texts. ----

        /// The wide leaning display letters.
        public static float Show(string s, float x, float y, float size, Color c, int align = 0, float max = 0f) { return Write(true, s, x, y, size, c, align, max); }
        /// The plain wide letters.
        public static float Text(string s, float x, float y, float size, Color c, int align = 0, float max = 0f) { return Write(false, s, x, y, size, c, align, max); }

        static GUIStyle Style(bool big, float size, out int px)
        {
            if (show == null) { show = Resources.Load<Font>("Fonts/SairaExpanded-BlackItalic"); plain = Resources.Load<Font>("Fonts/SairaExpanded-SemiBold"); }
            px = Mathf.Max(4, Mathf.RoundToInt(size * 1000f / 688f));
            GUIStyle g;
            if (!styles.TryGetValue(big ? px : -px, out g))
                styles[big ? px : -px] = g = new GUIStyle { font = big ? show : plain, fontSize = px, alignment = TextAnchor.UpperLeft, clipping = TextClipping.Overflow };
            return g;
        }

        public static float Width(bool big, string s, float size) { int px; return Style(big, size, out px).CalcSize(new GUIContent(s)).x; }

        static float Write(bool big, string s, float x, float y, float size, Color c, int align, float max)
        {
            if (string.IsNullOrEmpty(s)) return 0f;
            int px;
            GUIStyle g = Style(big, size, out px);
            var text = new GUIContent(s);
            float w = g.CalcSize(text).x, thin = max > 0f && w > max ? max / w : 1f, real = w * thin;
            g.normal.textColor = c.gamma; // see Display.Text
            float top = y + size - px * 1.135f; // from the baseline up to the top of the line
            GUI.matrix = Display.Layout * Matrix4x4.TRS(new Vector3(align == 0 ? x : align == 1 ? x - real * 0.5f : x - real, top, 0f), Quaternion.identity, new Vector3(thin, 1f, 1f));
            GUI.Label(new Rect(0f, 0f, w + 20f, px * 1.6f), text, g);
            GUI.matrix = Display.Layout;
            return real;
        }

        /// Several lines, broken between words.
        public static void Lines(string s, float x, float y, float size, float line, float wide, Color c)
        {
            string now = "";
            foreach (string word in s.Split(' '))
            {
                string more = now == "" ? word : now + " " + word;
                if (now != "" && Width(false, more, size) > wide) { Text(now, x, y, size, c); y += line; now = word; }
                else now = more;
            }
            Text(now, x, y, size, c);
        }

        // ---- Shapes ----

        static void Draw(float x, float y, float w, float h, Color c, float round, float lean = 0f, float chevron = 0f, float fade = 1f, Texture picture = null, Vector4 crop = default(Vector4))
        {
            if (w <= 0f || h <= 0f) return;
            if (shape == null) shape = new Material(Resources.Load<Shader>("Shaders/Tape"));
            shape.SetVector("_Tint", c); shape.SetVector("_Size", new Vector4(w, h, 0f, 0f)); shape.SetVector("_Crop", crop);
            shape.SetFloat("_Round", Mathf.Min(round, Mathf.Min(w, h) * 0.5f)); shape.SetFloat("_Lean", lean); shape.SetFloat("_Chevron", chevron); shape.SetFloat("_Fade", fade);
            shape.SetFloat("_Picture", picture != null ? 1f : 0f);
            Graphics.DrawTexture(new Rect(x, y, w, h), picture != null ? picture : Texture2D.whiteTexture, shape, 0);
        }

        public static void Box(float x, float y, float w, float h, Color c, float round = 0f) { Draw(x, y, w, h, c, round); }
        /// A block that leans like the letters.
        public static void Block(float x, float y, float w, float h, Color c) { Draw(x, y, w, h, c, 0f, 0.3f); }
        /// An arrow head without a stem. It points to the left; right = true turns it round.
        public static void Chevron(float x, float y, float w, float h, Color c, bool right) { Draw(x, y, w, h, c, 0f, (right ? 1f : -1f) * w * 0.5f / h, 1f); }
        /// A stripe that fades away to the right. end: how much is left there.
        public static void Trail(float x, float y, float w, float h, Color c, float end) { Draw(x, y, w, h, c, 0f, 0f, 0f, end); }

        /// A picture that fills the box, with round corners.
        public static void Picture(Texture t, float x, float y, float w, float h, float round, float light = 1f)
        {
            if (t == null) return;
            float shapeOf = w / h * t.height / t.width, u = Mathf.Min(1f, shapeOf), v = Mathf.Min(1f, 1f / shapeOf);
            Draw(x, y, w, h, new Color(light, light, light, 1f), round, 0f, 0f, 1f, t, new Vector4(0.5f - u * 0.5f, 0.5f - v * 0.5f, u, v));
        }

        /// The five stripes across the page.
        public static void Bands(float y, float each) { for (int i = 0; i < 5; i++) Box(0f, y + i * each, Display.Width, each + 0.5f, Stripes[i]); }

        /// A cassette label: black frame, white card, red top. Returns the y of its first line.
        public static float Label(float x, float y, float w, float inside, string head = "", string side = "")
        {
            const float pad = 62f;
            float top = head != "" ? 84f : 18f;
            Box(x, y, w, inside + top + 28f, Ink, 18f);
            Box(x + 14f, y + 14f, w - 28f, inside + top, Red, 10f);
            Box(x + 14f, y + 14f + top, w - 28f, inside, Card, 10f);
            Box(x + 14f, y + 14f + top, w - 28f, 20f, Card);
            if (head != "") Show(head, x + pad, y + 42f, 28f, Color.white, 0, w - pad * 2f - (side != "" ? Width(false, side, 19f) + 30f : 0f));
            if (side != "") Text(side, x + w - pad, y + 46f, 19f, Color.white, 2);
            return y + 14f + top;
        }

        /// The picked line of a list: a black bar.
        public static void Bar(float x, float y, float w, float h) { Box(x, y, w, h, Ink, 8f); }

        /// A label with a menu on it. values may be null. on = -1: nothing is picked.
        public static void Menu(float x, float y, float w, string[] names, System.Func<string, string> value, int on, string head = "", string side = "", float row = 76f, float size = 25f)
        {
            const float pad = 62f, gap = 26f;
            y = Label(x, y, w, names.Length * row + gap * 2f, head, side) + gap;
            for (int i = 0; i < names.Length; i++, y += row)
            {
                bool here = i == on;
                float m = y + row * 0.5f;
                string v = value != null ? value(names[i]) : null;
                if (here) Bar(x + pad - 28f, y + 7f, w - pad * 2f + 56f, row - 14f);
                float used = Show(names[i].ToUpperInvariant(), x + pad, m - size * 0.5f, size, here ? Yellow : Ink, 0, v != null ? (w - pad * 2f) * 0.58f : w - pad * 2f);
                if (v == null) continue;
                Text(v.ToUpperInvariant(), x + w - pad - (here ? 26f : 0f), m - size * 0.36f, size * 0.72f, here ? Cream : Grey, 2, w - pad * 2f - used - 60f);
                if (here) Display.Arrow(x + w - pad - 2f, m, 22f, 180f, Yellow);
            }
        }

        /// Key, meaning, key, meaning ... in the bottom right corner.
        public static void Help(Color c, params string[] p)
        {
            const float size = 18f;
            string all = "";
            for (int i = 0; i + 1 < p.Length; i += 2) all += (i > 0 ? "      " : "") + (p[i] == "UpDown" ? "UP/DOWN" : p[i] == "LeftRight" ? "LEFT/RIGHT" : p[i].ToUpperInvariant()) + "  " + p[i + 1].ToUpperInvariant();
            Text(all, 1826f, 1010f, size, c, 2, 1650f);
        }

        /// A key to press. x is its left edge, y its middle.
        public static float Key(string s, float x, float y, float size, bool dark)
        {
            float w = KeyWidth(s, size), h = size * 2.3f;
            Box(x, y - h * 0.5f, w, h, dark ? Cream : Ink, 8f);
            Box(x + 3f, y - h * 0.5f + 3f, w - 6f, h - 6f, dark ? Ink : Card, 6f);
            Text(s.ToUpperInvariant(), x + w * 0.5f, y - size * 0.5f, size, dark ? Cream : Ink, 1);
            return w;
        }

        public static float KeyWidth(string s, float size) { return Mathf.Max(size * 2.3f, Width(false, s.ToUpperInvariant(), size) + size * 1.5f); }

        /// A cassette, 590 wide and 374 high.
        public static void Cassette(float x, float y)
        {
            Display.Picture(Resources.Load<Texture2D>("UI/Tape/tape"), x, y, 590f, 374f);
            var reel = Resources.Load<Texture2D>("UI/Tape/reel");
            for (int i = 0; i < 2; i++) Display.Turned(reel, x + 200f + i * 190f, y + 172f, 72f, 72f, Time.unscaledTime * 40f, Color.white);
        }
    }
}
