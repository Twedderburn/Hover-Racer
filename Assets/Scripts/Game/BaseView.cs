using System.Collections.Generic;
using UnityEngine;

namespace HoverRacer
{
    /// The military base round Warehouse Nine: everything that is built from flat faces, and the low sun with the shadow of the two halls.
    public partial class HallView
    {
        /// The way the evening sunlight travels. The sun itself stands over the horizon at SunYaw.
        public readonly Vector3 Sunlight;
        public readonly float SunYaw;
        const float SunHeight = 11f;
        /// A picture of the halls as the sun sees them: black where they stop the light. It lies across the sunlight, round ShadeAt.
        public Texture2D Shade; public Vector3 ShadeAt; public Vector2 ShadeSize;
        public static readonly Color SunColour = new Color(1f, 0.62f, 0.32f);
        public const float SunLux = 4200f;

        static float YawOf(Vector3 v) { return Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg; }

        // ---- Faces, gathered per material and per square of land

        const float Patch = 420f;
        readonly Dictionary<string, Soup> soups = new Dictionary<string, Soup>();

        Soup Of(string mat, Vector3 at)
        {
            string key = mat + "|" + Mathf.FloorToInt(at.x / Patch) + "|" + Mathf.FloorToInt(at.z / Patch);
            Soup s;
            if (!soups.TryGetValue(key, out s)) soups[key] = s = new Soup();
            return s;
        }

        void ShowBase()
        {
            foreach (KeyValuePair<string, Soup> p in soups)
            {
                string mat = p.Key.Substring(0, p.Key.IndexOf('|'));
                Show("Base " + mat, p.Value.Make("Base " + mat), mats.Named(mat), mat != "BaseParts" && mat != "HallLamp" && mat != "Strip_Coral");
            }
            soups.Clear();
        }

        static float Tile(string mat) { return mat.StartsWith("BaseRib") ? 5f : mat == "BaseEarth" ? 7f : 8f; }

        /// A place to build: origin on the ground, z to the front, x to the side, in metres.
        struct Plot
        {
            public Vector3 at, x, z;
            public Vector3 P(float a, float y, float b) { return at + x * a + Vector3.up * y + z * b; }
            public Plot Move(float a, float y, float b) { return new Plot { at = P(a, y, b), x = x, z = z }; }
        }
        Plot On(Vector3 p, Vector3 front) { front = Flat(front); return new Plot { at = OnGround(p), z = front, x = Vector3.Cross(Vector3.up, front) }; }

        /// An upright face. c is the middle of its lower edge, n the way it looks.
        void Face(Vector3 c, Vector3 n, float wide, float high, string mat)
        {
            Vector3 r = Vector3.Cross(n, Vector3.up) * (wide * 0.5f), up = Vector3.up * high;
            float t = Tile(mat);
            Of(mat, c).Quad(c - r, c - r + up, c + r + up, c + r, n, 0f, wide / t, 0f, high / t);
        }

        /// One of the sixteen pictures of doors, windows and signs.
        void Part(Vector3 c, Vector3 n, float wide, float high, int cell)
        {
            Vector3 r = Vector3.Cross(n, Vector3.up) * (wide * 0.5f), up = Vector3.up * high;
            c += n * 0.22f;
            float u = cell % 4 * 0.25f, v = 0.75f - cell / 4 * 0.25f;
            const float e = 0.003f;
            Of("BaseParts", c).Quad(c - r, c - r + up, c + r + up, c + r, n, u + e, u + 0.25f - e, v + e, v + 0.25f - e);
        }

        void Block(Plot p, float x0, float x1, float y0, float y1, float z0, float z1, string wall, string roof)
        {
            float mx = (x0 + x1) * 0.5f, mz = (z0 + z1) * 0.5f;
            Face(p.P(mx, y0, z1), p.z, x1 - x0, y1 - y0, wall); Face(p.P(mx, y0, z0), -p.z, x1 - x0, y1 - y0, wall);
            Face(p.P(x1, y0, mz), p.x, z1 - z0, y1 - y0, wall); Face(p.P(x0, y0, mz), -p.x, z1 - z0, y1 - y0, wall);
            float t = Tile(roof);
            Of(roof, p.at).Quad(p.P(x0, y1, z0), p.P(x0, y1, z1), p.P(x1, y1, z1), p.P(x1, y1, z0), Vector3.up, 0f, (x1 - x0) / t, 0f, (z1 - z0) / t);
        }

        /// A half round roof down to the ground.
        void Arch(Plot p, float half, float high, float z0, float z1, string mat)
        {
            const int N = 14;
            float t = Tile(mat), run = 0f;
            Soup s = Of(mat, p.at);
            for (int i = 0; i < N; i++)
            {
                float a = Mathf.PI * i / N, b = Mathf.PI * (i + 1) / N;
                float xa = -Mathf.Cos(a) * half, ya = Mathf.Sin(a) * high, xb = -Mathf.Cos(b) * half, yb = Mathf.Sin(b) * high;
                float step = new Vector2(xb - xa, yb - ya).magnitude;
                Vector3 na = (p.x * (-Mathf.Cos(a) * high) + Vector3.up * (Mathf.Sin(a) * half)).normalized, nb = (p.x * (-Mathf.Cos(b) * high) + Vector3.up * (Mathf.Sin(b) * half)).normalized;
                s.Quad(p.P(xa, ya, z1), p.P(xb, yb, z1), p.P(xb, yb, z0), p.P(xa, ya, z0), na, 0f, (z1 - z0) / t, run / t, (run + step) / t);
                int k = s.n.Count; s.n[k - 3] = nb; s.n[k - 2] = nb;
                run += step;
                // the two ends
                s.Quad(p.P(xb, 0f, z1), p.P(xb, yb, z1), p.P(xa, ya, z1), p.P(xa, 0f, z1), p.z, xb / t, xa / t, 0f, (ya + yb) * 0.5f / t);
                s.Quad(p.P(xa, 0f, z0), p.P(xa, ya, z0), p.P(xb, yb, z0), p.P(xb, 0f, z0), -p.z, xa / t, xb / t, 0f, (ya + yb) * 0.5f / t);
            }
        }

        /// Walls with a pitched roof. The ridge runs from side to side.
        void Gable(Plot p, float half, float eave, float ridge, float deep, string wall, string roof)
        {
            Face(p.P(0f, -2f, deep), p.z, half * 2f, eave + 2f, wall); Face(p.P(0f, -2f, -deep), -p.z, half * 2f, eave + 2f, wall);
            float t = Tile(wall), q = Tile(roof), slope = Mathf.Sqrt(deep * deep + (ridge - eave) * (ridge - eave));
            foreach (float x in new[] { -half, half })
            {
                Vector3 n = p.x * Mathf.Sign(x);
                Face(p.P(x, -2f, 0f), n, deep * 2f, eave + 2f, wall);
                Vector3 a = p.P(x, eave, -Mathf.Sign(x) * deep), b = p.P(x, eave, Mathf.Sign(x) * deep), top = p.P(x, ridge, 0f);
                Of(wall, p.at).Quad(a, top, top, b, n, 0f, deep * 2f / t, 0f, (ridge - eave) / t);
            }
            foreach (float z in new[] { -1f, 1f })
            {
                Vector3 n = (p.z * (z * (ridge - eave)) + Vector3.up * deep).normalized, r = Vector3.Cross(p.z * z, Vector3.up) * (half + 0.6f);
                Vector3 low = p.P(0f, eave - 0.3f, z * (deep + 0.6f)), high = p.P(0f, ridge, 0f);
                Of(roof, p.at).Quad(low - r, high - r, high + r, low + r, n, 0f, half * 2f / q, 0f, slope / q);
            }
        }

        void Drum(Vector3 c, float r0, float r1, float high, string mat, int sides = 18)
        {
            Soup s = Of(mat, c);
            float t = Tile(mat);
            for (int i = 0; i < sides; i++)
            {
                float a = Mathf.PI * 2f * i / sides, b = Mathf.PI * 2f * (i + 1) / sides;
                Vector3 da = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)), db = new Vector3(Mathf.Sin(b), 0f, Mathf.Cos(b)), up = Vector3.up * high;
                // seen from outside, the angle runs to the left
                s.Quad(c + db * r0, c + db * r1 + up, c + da * r1 + up, c + da * r0, db, b * r0 / t, a * r0 / t, 0f, high / t);
                int k = s.n.Count; s.n[k - 2] = da; s.n[k - 1] = da;
                if (r1 > 0.6f) s.Quad(c + up, c + da * r1 + up, c + db * r1 + up, c + up, Vector3.up, 0f, r1 / t, 0f, r1 / t);
            }
        }

        void Dome(Vector3 c, float r, float from, string mat)
        {
            Soup s = Of(mat, c);
            const int Rows = 9, Sides = 22;
            for (int k = 0; k < Rows; k++)
                for (int i = 0; i < Sides; i++)
                {
                    float e0 = Mathf.Lerp(from, 90f, k / (float)Rows) * Mathf.Deg2Rad, e1 = Mathf.Lerp(from, 90f, (k + 1f) / Rows) * Mathf.Deg2Rad;
                    float a = Mathf.PI * 2f * i / Sides, b = Mathf.PI * 2f * (i + 1) / Sides;
                    Vector3 p = Ball(b, e0), q = Ball(b, e1), u = Ball(a, e1), v = Ball(a, e0);
                    s.Quad(c + p * r, c + q * r, c + u * r, c + v * r, p);
                    int n = s.n.Count; s.n[n - 3] = q; s.n[n - 2] = u; s.n[n - 1] = v;
                }
        }
        static Vector3 Ball(float a, float e) { return new Vector3(Mathf.Sin(a) * Mathf.Cos(e), Mathf.Sin(e), Mathf.Cos(a) * Mathf.Cos(e)); }

        /// A straight bar between two points: legs, masts, pipes.
        void Bar(Vector3 a, Vector3 b, float thick, string mat)
        {
            Vector3 d = (b - a).normalized, u = Vector3.Cross(d, Mathf.Abs(d.y) > 0.9f ? Vector3.right : Vector3.up).normalized, v = Vector3.Cross(d, u);
            float h = thick * 0.5f, t = Tile(mat), len = (b - a).magnitude / t;
            Soup s = Of(mat, a);
            for (int i = 0; i < 4; i++)
            {
                Vector3 n = i == 0 ? u : i == 1 ? v : i == 2 ? -u : -v, w = Vector3.Cross(n, d) * h; // looking at the bar with its far end up, w points right
                s.Quad(a + n * h - w, b + n * h - w, b + n * h + w, a + n * h + w, n, 0f, thick / t, 0f, len);
            }
        }

        void RedLamp(Vector3 p) { Block(new Plot { at = p, x = Vector3.right, z = Vector3.forward }, -0.5f, 0.5f, 0f, 1f, -0.5f, 0.5f, "Strip_Coral", "Strip_Coral"); }
        /// A lamp in a hood above a door.
        void DoorLamp(Vector3 p, Vector3 n) { Block(On2(p, n), -0.9f, 0.9f, 0f, 0.35f, 0.2f, 1.1f, "HallLamp", "HallBeam"); }
        static Plot On2(Vector3 p, Vector3 n) { return new Plot { at = p, z = n, x = Vector3.Cross(Vector3.up, n) }; }

        string Rib() { int k = random.Next(5); return k < 2 ? "BaseRibOlive" : k < 4 ? "BaseRibSand" : "BaseRibGrey"; }
        static readonly int[] Numbers = { 9, 10, 15 };

        // ---- The buildings. Each one says how much room it needs: half its width, half its depth.

        void RoofGear(Plot p, float half, float deep, float y)
        {
            for (int i = random.Next(2, 6); i > 0; i--)
            {
                Plot q = p.Move(Rnd(-half + 3f, half - 3f), y, Rnd(-deep + 3f, deep - 3f));
                float w = Rnd(1f, 2.2f), h = Rnd(1.2f, 2.6f);
                Block(q, -w, w, 0f, h, -w * 0.8f, w * 0.8f, "BaseRibGrey", "BaseConcrete");
                Part(q.P(0f, 0.1f, w * 0.8f), q.z, w * 1.7f, h * 0.85f, random.Next(2) == 0 ? 14 : 7);
            }
            if (random.Next(3) == 0) { Vector3 a = p.P(Rnd(-half, half) * 0.7f, y, 0f); Bar(a, a + Vector3.up * Rnd(6f, 13f), 0.25f, "HallBeam"); }
        }

        void Hangar(Plot p, float half, float deep)
        {
            float high = half * Rnd(0.80f, 0.95f);
            string rib = Rib();
            Arch(p.Move(0f, -1f, 0f), half, high, -deep, deep, rib);
            for (float z = -deep + 6f; z < deep; z += 12f) Block(p, -1.2f, 1.2f, high - 1.4f, high + 0.6f, z - 1.2f, z + 1.2f, "HallBeam", "HallBeam");
            // concrete round the doors, and four leaves on a rail
            float w = half * 0.72f, h = high * 0.62f;
            Block(p, -w - 1.6f, w + 1.6f, -2f, h + 2f, deep - 1f, deep + 1.4f, "BaseConcrete", "BaseConcrete");
            for (int i = 0; i < 6; i++) Part(p.P(-w + w * (i + 0.5f) / 3f, 0f, deep + 1.4f), p.z, w / 3f, h, 2);
            Part(p.P(0f, h + 0.2f, deep + 1.5f), p.z, w * 2f + 2f, 1.5f, 12);
            Part(p.P(-w - half * 0.10f, h + 2.4f, deep), p.z, 5f, 5f, 11);
            foreach (float x in new[] { -w * 0.6f, w * 0.6f }) DoorLamp(p.P(x, h + 2.2f, deep + 1.4f), p.z);
            Part(p.P(0f, 3f, -deep), -p.z, 8f, 6f, 1);
        }

        void Depot(Plot p, float half, float deep)
        {
            float eave = Rnd(9f, 14f);
            string rib = Rib();
            bool flat = random.Next(3) == 0;
            if (flat) { Block(p, -half, half, -2f, eave + 2f, -deep, deep, rib, "BaseConcrete"); Block(p, -half - 0.4f, half + 0.4f, eave + 1.2f, eave + 2.6f, -deep - 0.4f, deep + 0.4f, "HallBeam", "BaseConcrete"); RoofGear(p, half, deep, eave + 2.6f); }
            else Gable(p, half, eave, eave + deep * Rnd(0.25f, 0.4f), deep, rib, random.Next(2) == 0 ? "BaseRibGrey" : rib);
            Block(p, -half - 0.3f, half + 0.3f, -2f, 1.3f, -deep - 0.3f, deep + 0.3f, "BaseConcrete", "BaseConcrete");
            int door = random.Next(2), many = Mathf.FloorToInt((half * 2f - 6f) / 10f);
            for (int i = 0; i < many; i++)
            {
                float x = -many * 5f + 5f + i * 10f;
                foreach (float z in new[] { -1f, 1f })
                {
                    Vector3 n = p.z * z, c = p.P(x, -0.1f, z * (deep + 0.2f));
                    if ((i + (z > 0f ? 0 : 1)) % 4 == 3) { Part(c + p.x * -2f, n, 2.8f, 3.4f, 3); Part(c + p.x * 2f + Vector3.up * 1.9f, n, 3.4f, 2f, random.Next(2) == 0 ? 4 : 5); }
                    else { Part(c, n, 6.4f, 6.2f, door); if (i % 2 == 0) DoorLamp(c + Vector3.up * 6.7f, n); }
                    if (eave > 10f) Part(p.P(x, eave - 2.4f, z * deep), n, 7.4f, 1.5f, 6);
                }
            }
            foreach (float x in new[] { -1f, 1f })
            {
                Part(p.P(x * half, eave - 6.4f, 0f), p.x * x, 5.6f, 5.6f, Numbers[random.Next(3)]);
                for (float z = -deep + 6f; z < deep - 4f; z += 9f) if (Mathf.Abs(z) > 5f) Part(p.P(x * half, eave - 4f, z), p.x * x, 3f, 2.2f, 7);
            }
        }

        void Office(Plot p, float half, float deep)
        {
            int floors = random.Next(2, 6);
            float high = floors * 4.2f + 1.2f;
            Block(p, -half, half, -2f, high, -deep, deep, "BaseConcrete", "BaseConcrete");
            Block(p, -half - 0.35f, half + 0.35f, high, high + 1f, -deep - 0.35f, deep + 0.35f, random.Next(2) == 0 ? "BaseRibOlive" : "BaseConcrete", "BaseConcrete");
            for (int f = 0; f < floors; f++)
                foreach (float z in new[] { -1f, 1f })
                {
                    for (float x = -half + 3.5f; x < half - 2f; x += 5.2f)
                        if (f > 0 || Mathf.Abs(x) > 4f) Part(p.P(x, 1.3f + f * 4.2f, z * deep), p.z * z, 3.7f, 2.3f, random.NextDouble() < 0.42 ? 4 : 5);
                    for (float d = -deep + 3.5f; d < deep - 2f; d += 5.2f) Part(p.P(z * half, 1.3f + f * 4.2f, d), p.x * z, 3.7f, 2.3f, random.NextDouble() < 0.35 ? 4 : 5);
                }
            Part(p.P(0f, 0f, deep), p.z, 3.6f, 3.8f, 3); DoorLamp(p.P(0f, 4f, deep), p.z);
            Part(p.P(half - 3f, high - 5f, deep + 0.1f), p.z, 4f, 4f, Numbers[random.Next(3)]);
            RoofGear(p, half, deep, high + 1f);
        }

        void Barracks(Plot p, float half, float deep)
        {
            string rib = Rib();
            int many = Mathf.Max(1, Mathf.FloorToInt(half * 2f / 13f));
            for (int i = 0; i < many; i++)
            {
                Plot q = p.Move((i + 0.5f - many * 0.5f) * 13f, -0.5f, 0f);
                Arch(q, 4.8f, 5.2f, -deep, deep, rib);
                foreach (float z in new[] { -1f, 1f })
                {
                    Part(q.P(0f, 0.5f, z * deep), q.z * z, 2.2f, 2.9f, 3);
                    foreach (float x in new[] { -2.6f, 2.6f }) Part(q.P(x, 1.5f, z * deep), q.z * z, 1.5f, 1.3f, random.Next(2) == 0 ? 4 : 5);
                }
            }
        }

        /// A concrete front with a steel door, under a hill of earth.
        void Bunker(Plot p, float half, float deep)
        {
            const float High = 8f;
            float t = Tile("BaseEarth"), top = half * 0.55f;
            Soup s = Of("BaseEarth", p.at);
            s.Quad(p.P(-top, High, -deep * 0.5f), p.P(-top, High, deep - 2f), p.P(top, High, deep - 2f), p.P(top, High, -deep * 0.5f), Vector3.up, 0f, top * 2f / t, 0f, deep * 1.5f / t);
            foreach (float x in new[] { -1f, 1f })
            {
                Vector3 n = (p.x * x * High + Vector3.up * (half - top)).normalized;
                Vector3 a = p.P(x * half, -1f, deep - 2f), b = p.P(x * top, High, deep - 2f), c = p.P(x * top, High, -deep * 0.5f), d = p.P(x * half, -1f, -deep);
                if (x > 0f) s.Quad(d, c, b, a, n, 0f, deep * 2f / t, 0f, 2f); else s.Quad(a, b, c, d, n, 0f, deep * 2f / t, 0f, 2f);
            }
            s.Quad(p.P(half, -1f, deep - 2f), p.P(top, High, deep - 2f), p.P(top, High, deep - 2f), p.P(top, -1f, deep - 2f), p.z);
            s.Quad(p.P(-top, -1f, deep - 2f), p.P(-top, High, deep - 2f), p.P(-top, High, deep - 2f), p.P(-half, -1f, deep - 2f), p.z);
            s.Quad(p.P(-half, -1f, -deep), p.P(-top, High, -deep * 0.5f), p.P(top, High, -deep * 0.5f), p.P(half, -1f, -deep), (-p.z + Vector3.up).normalized, 0f, half * 2f / t, 0f, 2f);
            Block(p, -top - 1f, top + 1f, -2f, High + 1.2f, deep - 2.2f, deep, "BaseConcrete", "BaseConcrete");
            foreach (float x in new[] { -1f, 1f }) Block(p, x * (top + 1f) - (x > 0f ? 1.2f : 0f), x * (top + 1f) + (x > 0f ? 0f : 1.2f), -2f, High * 0.6f, deep, deep + 7f, "BaseConcrete", "BaseConcrete");
            Part(p.P(0f, 0f, deep), p.z, 6f, 6f, 13); DoorLamp(p.P(0f, 6.4f, deep), p.z);
            Part(p.P(top - 2f, 3f, deep), p.z, 2.6f, 2.6f, 8);
        }

        void Tanks(Plot p, float half, float deep)
        {
            float r = Mathf.Min(deep - 2f, 10f), high = Rnd(9f, 15f);
            string look = random.Next(3) == 0 ? "BaseDome" : "BasePaint";
            int many = Mathf.Max(1, Mathf.FloorToInt(half / (r + 1.5f)));
            for (int i = 0; i < many; i++)
            {
                Vector3 c = p.P((i + 0.5f - many * 0.5f) * 2f * (r + 1.5f), -1f, 0f);
                Drum(c, r, r, high, look, 24);
                Drum(c + Vector3.up * high, r, 0.5f, r * 0.16f, look, 24);
                foreach (float y in new[] { 0.33f, 0.66f, 0.99f }) Drum(c + Vector3.up * (high * y), r + 0.18f, r + 0.18f, 0.4f, "HallBeam", 24);
                Bar(c + p.z * (r + 0.5f), c + p.z * (r + 0.5f) + Vector3.up * (high + 1f), 0.7f, "HallBeam");
                Part(c + p.z * (r + 0.1f) + p.x * 0f + Vector3.up * (high * 0.42f), p.z, 3f, 3f, Numbers[i % 3]);
            }
            foreach (float y in new[] { 0.7f, 1.5f }) Bar(p.P(-half, y, deep), p.P(half, y, deep), 0.5f, y < 1f ? "BasePaint" : "SteelOrange");
            Block(p, -half, half, -2f, 0.4f, deep - 0.6f, deep + 0.6f, "BaseConcrete", "BaseConcrete");
        }

        /// Control tower: a concrete shaft with a glass room on top.
        void Tower(Plot p, float high)
        {
            Block(p, -4.5f, 4.5f, -2f, high, -4.5f, 4.5f, "BaseConcrete", "BaseConcrete");
            Block(p, -11f, 11f, -2f, 7f, -8f, 8f, "BaseConcrete", "BaseConcrete");
            Part(p.P(-5f, 0f, 8f), p.z, 6f, 5.4f, 0); Part(p.P(5f, 0f, 8f), p.z, 2.8f, 3.4f, 3);
            Block(p, -7.5f, 7.5f, high, high + 1.2f, -7.5f, 7.5f, "BaseRibOlive", "BaseConcrete");
            Block(p, -6.6f, 6.6f, high + 1.2f, high + 5.4f, -6.6f, 6.6f, "HallBeam", "HallBeam");
            foreach (Vector3 n in new[] { p.x, -p.x, p.z, -p.z })
            {
                Part(p.at + Vector3.up * (high + 1.4f) + n * 6.6f, n, 13f, 3.8f, 6);
                for (float y = 9f; y < high - 5f; y += 7f) Part(p.at + Vector3.up * y + n * 4.5f, n, 2.4f, 2f, random.Next(2) == 0 ? 4 : 5);
            }
            Block(p, -7.8f, 7.8f, high + 5.4f, high + 6.3f, -7.8f, 7.8f, "BaseConcrete", "BaseConcrete");
            Vector3 top = p.P(3f, high + 6.3f, 3f);
            Bar(top, top + Vector3.up * 11f, 0.35f, "SteelRed"); RedLamp(top + Vector3.up * 11f);
            Dome(p.P(-3f, high + 7.4f, -3f), 2.2f, -30f, "BaseDome");
        }

        void Radome(Plot p)
        {
            float r = Rnd(9f, 14f);
            Block(p, -r - 2f, r + 2f, -2f, 8f, -r - 2f, r + 2f, "BaseConcrete", "BaseConcrete");
            foreach (Vector3 n in new[] { p.x, -p.x, p.z, -p.z })
                for (int i = -1; i <= 1; i++) Part(p.at + n * (r + 2f) + Vector3.Cross(n, Vector3.up) * (i * r * 0.62f) + Vector3.up * (i == 0 ? 0f : 2.6f), n, 4f, i == 0 ? 4.4f : 2.4f, i == 0 ? 3 : random.Next(2) == 0 ? 4 : 5);
            Drum(p.P(0f, 8f, 0f), r * 0.86f, r * 0.86f, 2f, "HallBeam", 22);
            Dome(p.P(0f, 9f + r * 0.5f, 0f), r, -30f, "BaseDome");
            RedLamp(p.P(0f, 9f + r * 1.5f, 0f));
        }

        void WaterTower(Plot p)
        {
            const float High = 24f, R = 7f;
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f, b = a + Mathf.PI / 3f;
                Vector3 da = Ball(a, 0f), db = Ball(b, 0f);
                Bar(p.at + da * 8f - Vector3.up, p.at + da * 6f + Vector3.up * High, 0.7f, "HallBeam");
                Bar(p.at + da * 8f, p.at + db * 7f + Vector3.up * High * 0.5f, 0.25f, "HallBeam");
                Bar(p.at + da * 7f + Vector3.up * High * 0.5f, p.at + db * 7f + Vector3.up * High * 0.5f, 0.4f, "HallBeam");
            }
            Drum(p.at + Vector3.up * High, R, R, 8f, "BasePaint", 22);
            Drum(p.at + Vector3.up * (High + 8f), R + 0.3f, 0.7f, 3f, "BasePaint", 22);
            Drum(p.at, 1f, 1f, High, "BasePaint", 10);
            RedLamp(p.at + Vector3.up * (High + 11f));
        }

        void Chimneys(Plot p)
        {
            Block(p, -20f, 20f, -2f, 15f, -11f, 11f, "BaseRibGrey", "BaseConcrete");
            for (int i = -1; i <= 1; i++) { Part(p.P(i * 12f, 0f, 11f), p.z, 6.4f, 6.2f, 1); Part(p.P(i * 12f, 9.5f, 11f), p.z, 9f, 2.4f, 6); }
            for (int i = 0; i < 3; i++)
            {
                float high = 58f - i * 7f;
                Vector3 c = p.P(-12f + i * 12f, 0f, -16f);
                Drum(c - Vector3.up, 2.7f, 1.8f, high, "BaseConcrete", 16);
                foreach (float y in new[] { 0.80f, 0.90f }) Drum(c + Vector3.up * (high * y), 2.7f - 0.9f * y + 0.12f, 2.6f - 0.9f * y + 0.12f, high * 0.05f, "SteelRed", 16);
                RedLamp(c + Vector3.up * (high - 1f));
            }
        }

        void GuardTower(Plot p)
        {
            const float High = 9.5f;
            foreach (float x in new[] { -1f, 1f }) foreach (float z in new[] { -1f, 1f }) Bar(p.P(x * 2.4f, -1f, z * 2.4f), p.P(x * 1.7f, High, z * 1.7f), 0.4f, "HallBeam");
            foreach (float x in new[] { -1f, 1f }) { Bar(p.P(x * 2.3f, 0.5f, -2.3f), p.P(x * 1.8f, High - 1f, 1.8f), 0.2f, "HallBeam"); Bar(p.P(-2.3f, 0.5f, x * 2.3f), p.P(1.8f, High - 1f, x * 1.8f), 0.2f, "HallBeam"); }
            Block(p, -2.6f, 2.6f, High, High + 1.3f, -2.6f, 2.6f, "BaseRibOlive", "BaseConcrete");
            Block(p, -2.3f, 2.3f, High + 1.3f, High + 3f, -2.3f, 2.3f, "HallBeam", "HallBeam");
            foreach (Vector3 n in new[] { p.x, -p.x, p.z, -p.z }) Part(p.at + Vector3.up * (High + 1.35f) + n * 2.3f, n, 4.4f, 1.6f, 6);
            Block(p, -3.1f, 3.1f, High + 3f, High + 3.4f, -3.1f, 3.1f, "BaseRibOlive", "BaseRibOlive");
            Block(p, -0.6f, 0.6f, High + 3.4f, High + 4.4f, 2f, 2.8f, "HallLamp", "HallBeam");
        }

        /// Concrete barriers in a row, some with stripes.
        void Barriers(Plot p, int count)
        {
            for (int i = 0; i < count; i++)
            {
                Plot q = p.Move((i - (count - 1) * 0.5f) * 3.3f, 0f, 0f);
                Block(q, -1.5f, 1.5f, -0.5f, 0.45f, -0.55f, 0.55f, "BaseConcrete", "BaseConcrete");
                Block(q, -1.5f, 1.5f, 0.45f, 1.25f, -0.28f, 0.28f, "BaseConcrete", "BaseConcrete");
                if (i % 3 == 0) Part(q.P(0f, 0.55f, 0.10f), q.z, 2.8f, 0.6f, 12);
            }
        }

        // ---- Where they stand

        bool Try(int kind, Vector3 p, Vector3 front, float clear)
        {
            front = Flat(front);
            Vector3 along = Vector3.Cross(Vector3.up, front);
            float half, deep;
            switch (kind)
            {
                case 0: half = Rnd(17f, 25f); deep = Rnd(22f, 32f); break; // hangar
                case 1: half = Rnd(24f, 46f); deep = Rnd(11f, 17f); break; // depot
                case 2: half = Rnd(14f, 26f); deep = Rnd(7f, 10f); break; // office
                case 3: half = Rnd(20f, 40f); deep = Rnd(9f, 14f); break; // barracks
                case 4: half = Rnd(13f, 17f); deep = Rnd(12f, 16f); break; // bunker
                case 5: half = Rnd(12f, 36f); deep = Rnd(9f, 12f); break; // tanks
                case 6: half = 12f; deep = 9f; break; // tower
                case 7: half = 17f; deep = 17f; break; // radar dome
                case 8: half = 10f; deep = 10f; break; // water tower
                default: half = 21f; deep = 20f; break; // chimneys
            }
            p += front * -deep;
            if (!Claim(p, along, half + 3f, deep + 3f, false, clear)) return false;
            Plot at = On(p, front);
            switch (kind)
            {
                case 0: Hangar(at, half, deep); break;
                case 1: Depot(at, half, deep); break;
                case 2: Office(at, half, deep); break;
                case 3: Barracks(at, half, deep); break;
                case 4: Bunker(at, half, deep); break;
                case 5: Tanks(at, half, deep); break;
                case 6: Tower(at, Rnd(26f, 40f)); break;
                case 7: Radome(at); break;
                case 8: WaterTower(at); break;
                default: Chimneys(at); break;
            }
            for (int x = -1; x <= 1; x++) Solid(at.P(x * half * 0.7f, 0f, 0f), deep);
            return true;
        }

        static readonly int[] RoadKinds = { 0, 1, 3, 2, 0, 2, 1, 3, 6, 0, 2, 1, 8, 1, 3, 1, 8 };
        static readonly int[] FarKinds = { 1, 1, 1, 0, 0, 2, 3, 3, 1, 9, 2, 6, 0, 1, 8, 2, 1 };

        /// Buildings that look at the road, as close as there is room.
        void Front(float from, float to, float nearest, float furthest)
        {
            int turn = random.Next(RoadKinds.Length);
            for (float s = from; s < to; s += 17f)
                foreach (float side in new[] { -1f, 1f })
                {
                    TrackFrame f = track.Sample(s);
                    Vector3 out2 = Flat(f.right) * side;
                    for (float x = nearest; x <= furthest; x += 9f)
                        if (Try(RoadKinds[turn % RoadKinds.Length], f.pos + out2 * x, -out2, nearest - 6f)) { turn++; break; }
                }
        }

        /// Tall things near the road, one every few hundred metres, so that the eye always has something to drive towards.
        void Landmarks(float from, float to)
        {
            int[] kinds = { 6, 9, 8 }; // bunkers, fuel tanks and radar domes have places of their own, see BasePlaces
            int n = 0;
            for (float s = from; s < to; s += 20f)
            {
                TrackFrame f = track.Sample(s);
                Vector3 out2 = Flat(f.right) * (n % 2 == 0 ? 1f : -1f);
                for (float x = 76f; x < 150f; x += 8f)
                    if (Try(kinds[n % kinds.Length], f.pos + out2 * x, -out2, 72f)) { n++; s += 210f; break; }
            }
        }

        /// The fence line: watch towers, barriers, army trucks, signs.
        void FenceLine(float from, float to, float x)
        {
            int n = 0;
            for (float s = from + 20f; s < to; s += 45f, n++)
            {
                float side = n % 2 == 0 ? 1f : -1f;
                TrackFrame f = track.Sample(s);
                Vector3 out2 = Flat(f.right) * side, p = f.pos + out2 * (x + 6f);
                if (n % 4 < 2) { if (Claim(p, Flat(f.forward), 3f, 3f, false)) { GuardTower(On(p, -out2)); Solid(OnGround(p), 3f); } }
                p = f.pos - out2 * 44f;
                if (Claim(p, Flat(f.forward), 9f, 1f, false)) { Barriers(On(p, out2), 5); Solid(OnGround(p), 1.5f); }
                p = f.pos - out2 * (x + 1.5f);
                if (n % 3 == 0 && Claim(p, Flat(f.forward), 1.6f, 0.5f, false))
                {
                    Plot q = On(p, out2);
                    Bar(q.P(-1.1f, -0.5f, 0f), q.P(-1.1f, 4.4f, 0f), 0.16f, "HallBeam"); Bar(q.P(1.1f, -0.5f, 0f), q.P(1.1f, 4.4f, 0f), 0.16f, "HallBeam");
                    Part(q.P(0f, 1.7f, 0f), q.z, 2.8f, 2.8f, 8); Face(q.P(0f, 1.7f, -0.1f), -q.z, 2.8f, 2.8f, "HallBeam");
                }
            }
        }

        /// The rest of the site, in streets: everything keeps to the same two directions.
        void Far()
        {
            Vector3 north = Flat(track.Sample(4300f).forward), east = Vector3.Cross(Vector3.up, north);
            for (int i = 0; i < 620; i++)
            {
                Vector3 p = new Vector3(x0 + Rnd(50f, (nx - 7) * Cell), 0f, z0 + Rnd(50f, (nz - 7) * Cell));
                if (Read(near, p) < 120f) continue;
                int d = random.Next(4);
                Try(FarKinds[i % FarKinds.Length], p, d == 0 ? north : d == 1 ? -north : d == 2 ? east : -east, 112f);
            }
        }

        /// A row of trucks in army green.
        void Convoy(float s, float side, float x)
        {
            TrackFrame f = track.Sample(s);
            Vector3 to2 = Flat(f.right) * side;
            for (int i = 0; i < 5; i++)
            {
                Transform t = Place("Truck", f.pos + to2 * x + Flat(f.forward) * (i * 6f - 12f), -to2, 8.4f, 2.2f, false, true);
                if (t != null) foreach (MeshRenderer r in t.GetComponentsInChildren<MeshRenderer>()) { Material[] m = r.sharedMaterials; for (int k = 0; k < m.Length; k++) if (m[k] == mats.Named("Truck")) m[k] = mats.Named("ArmyTruck"); r.sharedMaterials = m; }
            }
        }

        /// The outside of a hall: steel cladding on a concrete foot. No sunlight reaches it (see Shine), so the material brings its own.
        void Skin(Hall h)
        {
            Cladding(h, h.At(h.length * 0.5f, -h.left - 1.02f, 0f), -h.right, h.length + 2f, Roof - 12.5f);
            Cladding(h, h.At(h.length * 0.5f, h.wide + 1.02f, 0f), h.right, h.length + 2f, Roof - 12.5f);
            for (int end = 0; end < 2; end++)
            {
                float a = end == 0 ? -1.02f : h.length + 1.02f, door = end == 0 ? 0f : h.exit, y = (end == 0 ? h.inY : h.outY) + DoorTop;
                Vector3 n = end == 0 ? -h.along : h.along;
                float l0 = -h.left, l1 = door - Door - 1.2f, r0 = door + Door + 1.2f, r1 = h.wide;
                if (l1 - l0 > 1f) Cladding(h, h.At(a, (l0 + l1) * 0.5f, 0f), n, l1 - l0, Roof - 12.5f);
                if (r1 - r0 > 1f) Cladding(h, h.At(a, (r0 + r1) * 0.5f, 0f), n, r1 - r0, Roof - 12.5f);
                Panel(h.At(a, door, y + 1.2f), n, Door * 2f + 2.4f, Roof - 12.5f - y - 1.2f);
                foreach (float r in new[] { door - Door - 13f, door + Door + 13f }) if (r > l0 + 8f && r < r1 - 8f) Part(h.At(a, r, y - 22f), n, 15f, 15f, 9);
            }
        }

        void Cladding(Hall h, Vector3 c, Vector3 n, float wide, float top)
        {
            const float Low = -20f;
            c.y = Low;
            Panel(c, n, wide, top - Low);
            Vector3 r = Vector3.Cross(n, Vector3.up);
            for (float x = -wide * 0.5f + 12f; x < wide * 0.5f - 8f; x += 24f)
            {
                Vector3 p = c + r * x; p.y = OnGround(p + n * 3f).y;
                if (Read(near, p) < 46f) continue;
                Part(p + Vector3.up * 26f, n, 16f, 4f, 6);
                int k = random.Next(4);
                if (k < 2) { Part(p, n, 7f, 7f, k); DoorLamp(p + Vector3.up * 7.6f + n * 0.2f, n); } else Part(p + Vector3.up * 5f, n, 6f, 5f, 7);
            }
        }

        readonly Dictionary<int, Material> skins = new Dictionary<int, Material>();
        void Panel(Vector3 c, Vector3 n, float wide, float high)
        {
            if (high < 0.5f) return;
            int key = Mathf.RoundToInt(YawOf(n));
            Material m;
            if (!skins.TryGetValue(key, out m))
            {
                skins[key] = m = new Material(mats.Named("BaseSkin"));
                Color c0 = m.GetColor("_BaseColor").linear * SunColour.linear * (SunLux * Mathf.Max(0f, -Vector3.Dot(Sunlight, n)) / Mathf.PI);
                m.SetColor("_EmissiveColor", c0);
            }
            var s = new Soup();
            Vector3 r = Vector3.Cross(n, Vector3.up) * (wide * 0.5f), up = Vector3.up * high;
            s.Quad(c - r, c - r + up, c + r + up, c + r, n, 0f, wide / 9f, 0f, high / 9f);
            Show("Cladding", s.Make("Cladding"), m, false);
        }

        /// Draws the halls as the sun sees them. Light that meets a doorway goes in and falls on the floor.
        void Shine()
        {
            const int Size = 1024;
            Quaternion q = Quaternion.LookRotation(Sunlight);
            Vector3 right = q * Vector3.right, up = q * Vector3.up, mid = new Vector3(x0 + nx * Cell * 0.5f, 20f, z0 + nz * Cell * 0.5f);
            float w = 0f, h = 0f;
            foreach (float x in new[] { -1f, 1f }) foreach (float z in new[] { -1f, 1f }) foreach (float y in new[] { -60f, 90f })
            {
                Vector3 d = new Vector3(x * nx * Cell * 0.5f, y, z * nz * Cell * 0.5f);
                w = Mathf.Max(w, Mathf.Abs(Vector3.Dot(d, right))); h = Mathf.Max(h, Mathf.Abs(Vector3.Dot(d, up)));
            }
            ShadeAt = mid; ShadeSize = new Vector2(w * 2f, h * 2f);
            var px = new Color32[Size * Size];
            for (int j = 0; j < Size; j++)
                for (int i = 0; i < Size; i++)
                {
                    Vector3 o = mid + right * (((i + 0.5f) / Size * 2f - 1f) * w) + up * (((j + 0.5f) / Size * 2f - 1f) * h) - Sunlight * 9000f;
                    bool dark = false;
                    foreach (Hall k in halls) if (Stops(k, o)) { dark = true; break; }
                    px[j * Size + i] = dark ? new Color32(0, 0, 0, 255) : new Color32(255, 255, 255, 255);
                }
            Shade = new Texture2D(Size, Size, TextureFormat.RGBA32, false, true) { name = "Hall shade", wrapMode = TextureWrapMode.Repeat };
            Shade.SetPixels32(px); Shade.Apply(false);
        }

        bool Stops(Hall h, Vector3 o)
        {
            Vector2 p = h.Local(o), d = new Vector2(Vector3.Dot(Sunlight, h.along), Vector3.Dot(Sunlight, h.right));
            float t0 = 0f, t1 = 1e9f; int face = 0;
            Clip(p.x, d.x, 0f, h.length, 1, ref t0, ref t1, ref face); Clip(p.y, d.y, -h.left, h.wide, 2, ref t0, ref t1, ref face);
            Clip(o.y, Sunlight.y, Mathf.Min(h.inY, h.outY) + 0.5f, Roof, 3, ref t0, ref t1, ref face);
            if (t0 >= t1) return false;
            if (face != 1) return true;
            bool first = d.x > 0f; // through the end wall where the road goes in, or the other one
            float r = p.y + d.y * t0, y = o.y + Sunlight.y * t0;
            return Mathf.Abs(r - (first ? 0f : h.exit)) > Door - 1f || y > (first ? h.inY : h.outY) + DoorTop - 2f;
        }

        static void Clip(float p, float d, float lo, float hi, int id, ref float t0, ref float t1, ref int face)
        {
            if (Mathf.Abs(d) < 1e-6f) { if (p < lo || p > hi) t1 = -1f; return; }
            float a = (lo - p) / d, b = (hi - p) / d;
            if (a > b) { float c = a; a = b; b = c; }
            if (a > t0) { t0 = a; face = id; }
            t1 = Mathf.Min(t1, b);
        }
    }
}
