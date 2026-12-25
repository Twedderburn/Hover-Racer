using System.Collections.Generic;
using UnityEngine;

namespace HoverRacer
{
    /// Satoyama Road: rice terraces, farmhouses, power lines and cedar hills, with Mount Fuji in the evening sun.
    public partial class VillageView : Land
    {
        const float Step = 2.4f;   // height of one terrace
        const int Field = 6;       // squares between two paths

        public VillageView(Track track, Mats mats, Transform parent) : base(track, mats, parent, "Village", 460f)
        {
            FindPlaces();
            Shape();
            Ground();
            BuildPlaces();
            Paths();
            Houses();
            Poles();
            Cedars();
            Bushes();
            Pillars();
            Finish();
        }

        float Fields(float road, float far, float x, float z)
        {
            float d = Mathf.Min(far, 420f);
            if (d < 46f) return road;
            float gentle = Mathf.SmoothStep(0f, 1f, (d - 46f) / 200f) * 9f * (Mathf.PerlinNoise(x / 190f + 1.3f, z / 190f + 5.2f) - 0.45f) + 0.11f * (Mathf.Min(d, 230f) - 46f); // rises away from the road, so the fields can be seen
            float hills = Mathf.SmoothStep(0f, 1f, (d - 190f) / 200f) * (8f + 80f * Mathf.PerlinNoise(x / 340f + 9.1f, z / 340f + 2.7f));
            float y = road + gentle;
            if (d > 54f && d < 230f) y = Mathf.Floor(y / Step) * Step; // terraces
            return y + hills;
        }

        bool IsField(int j, int k)
        {
            if (j < 1 || k < 1 || j >= nx - 1 || k >= nz - 1) return false;
            int a = k * nx + j;
            if (Special(j, k)) return false;
            if (near[a] < 56f || near[a] > 196f || near[a + 1] < 56f || near[a + nx] < 56f || near[a + nx + 1] < 56f) return false;
            float y = ground[a];
            return Mathf.Abs(ground[a + 1] - y) < 0.05f && Mathf.Abs(ground[a + nx] - y) < 0.05f && Mathf.Abs(ground[a + nx + 1] - y) < 0.05f;
        }

        protected override string Cover(int j, int k)
        {
            if (InSun(arc[k * nx + j]) && near[k * nx + j] < 200f) return "FieldSun";
            if (!IsField(j, k)) return "Meadow";
            // Whole fields are planted or still under water
            return Mathf.PerlinNoise(j / Field * 0.73f + 0.31f, k / Field * 0.77f + 0.17f) > 0.56f ? "PaddyWater" : "PaddyRice";
        }

        /// Low grass banks round the fields.
        void Paths()
        {
            var blocks = new Dictionary<int, Soup>();
            for (int k = 1; k < nz - 1; k++)
                for (int j = 1; j < nx - 1; j++)
                {
                    bool here = IsField(j, k);
                    if (here != IsField(j - 1, k) || (here && j % Field == 0)) Bank(blocks, j, k, 0, 1);
                    if (here != IsField(j, k - 1) || (here && k % Field == 0)) Bank(blocks, j, k, 1, 0);
                }
            foreach (Soup b in blocks.Values) Show("Paths", b.Make("Paths"), mats.Named("Meadow"), false);
        }

        void Bank(Dictionary<int, Soup> blocks, int j, int k, int dj, int dk)
        {
            int key = (k / 40) * 1000 + j / 40;
            Soup s;
            if (!blocks.TryGetValue(key, out s)) blocks[key] = s = new Soup();
            Vector3 a = new Vector3(x0 + j * Cell, ground[k * nx + j], z0 + k * Cell), b = new Vector3(x0 + (j + dj) * Cell, ground[(k + dk) * nx + j + dj], z0 + (k + dk) * Cell);
            Vector3 r = new Vector3(dk, 0f, -dj), up = Vector3.up * 0.65f;
            s.Quad(a - r * 1.3f, b - r * 1.3f, b - r * 0.6f + up, a - r * 0.6f + up, (Vector3.up - r).normalized, 0f, 0.3f, 0f, 1f);
            s.Quad(a - r * 0.6f + up, b - r * 0.6f + up, b + r * 0.6f + up, a + r * 0.6f + up, Vector3.up, 0.3f, 0.6f, 0f, 1f);
            s.Quad(a + r * 0.6f + up, b + r * 0.6f + up, b + r * 1.3f, a + r * 1.3f, (Vector3.up + r).normalized, 0.6f, 0.9f, 0f, 1f);
        }

        readonly List<Vector3> houses = new List<Vector3>();

        void Houses()
        {
            for (float s = 90f; s < track.Length - 60f; s += Rnd(60f, 170f))
                for (int side = -1; side <= 1; side += 2)
                {
                    if (random.NextDouble() < 0.35) continue;
                    TrackFrame f = track.Sample(s + Rnd(0f, 40f));
                    Vector3 p = f.pos + Flat(f.right) * (side * Rnd(66f, 128f));
                    if (Read(near, p) < 62f || Booked(p, 16f) || InSun(ArcAt(p)) || InVillage(ArcAt(p))) continue;
                    // The house stands on the lowest corner of its plot, on a stone base
                    float low = 1e9f, high = -1e9f;
                    for (int i = 0; i < 9; i++) { float y = Read(ground, p + new Vector3(i % 3 - 1, 0f, i / 3 - 1) * 11f); low = Mathf.Min(low, y); high = Mathf.Max(high, y); }
                    if (high - low > 3.5f) continue;
                    p.y = high + 0.5f;
                    Quaternion turn = Quaternion.LookRotation(Flat(f.right) * side) * Quaternion.Euler(0f, Rnd(-30f, 30f), 0f);
                    float size = Rnd(0.85f, 1.15f);
                    Put("Minka", p, turn, Vector3.one * size, true);
                    TrackView.Box("House base", new Vector3(p.x, (low - 1f + p.y) * 0.5f, p.z), turn, new Vector3(25f, p.y - low + 1f, 24f) * 1f, mats.Named("Concrete"), root);
                    houses.Add(p);
                    Solid(p, 15f);
                }
        }

        bool ByHouse(Vector3 p, float gap)
        {
            foreach (Vector3 h in houses) if (new Vector2(h.x - p.x, h.z - p.z).sqrMagnitude < gap * gap) return true;
            return false;
        }

        /// Poles on the left of the road, with three sagging wires.
        void Poles()
        {
            const float Gap = 46f;
            Vector3 last = Vector3.zero, lastAcross = Vector3.right;
            bool joined = false;
            var wires = new Soup();
            for (float s = 20f; s < track.Length - 20f; s += Gap)
            {
                TrackFrame f = track.Sample(s);
                Vector3 across = Flat(f.right), p = f.pos - across * 39.5f;
                if (Read(near, p) < 37.5f || Read(ground, p) < f.pos.y - 12f) { joined = false; continue; }
                p = OnGround(p);
                Put("Pole", p, Quaternion.LookRotation(Flat(f.forward)), Vector3.one, true);
                Solid(p, 1.5f);
                if (joined)
                    for (int w = -1; w <= 1; w++)
                    {
                        Vector3 a = last + lastAcross * (w * 2.2f) + Vector3.up * 16.2f, b = p + across * (w * 2.2f) + Vector3.up * 16.2f;
                        for (int i = 0; i < 6; i++)
                        {
                            float t0 = i / 6f, t1 = (i + 1) / 6f;
                            Vector3 q0 = Vector3.Lerp(a, b, t0) + Vector3.down * (6.4f * t0 * (1f - t0)), q1 = Vector3.Lerp(a, b, t1) + Vector3.down * (6.4f * t1 * (1f - t1)), h = Vector3.up * 0.09f;
                            wires.Quad(q0 - h, q0 + h, q1 + h, q1 - h, Vector3.up);
                            wires.Quad(q1 - h, q1 + h, q0 + h, q0 - h, Vector3.up);
                        }
                    }
                last = p; lastAcross = across; joined = true;
            }
            Show("Wires", wires.Make("Wires"), mats.Named("Wire"), false);
        }

        /// Groves between the fields, and thick forest on the hills.
        void Cedars()
        {
            var blocks = new Dictionary<int, Soup>();
            for (int k = 2; k < nz - 2; k++)
                for (int j = 2; j < nx - 2; j++)
                {
                    float d = near[k * nx + j];
                    if (d < 52f || d > 440f) continue;
                    float grove = Mathf.PerlinNoise(j / 11f + 4.4f, k / 11f + 8.8f);
                    double chance = d > 215f ? 0.36 : d > 185f ? 0.2 : grove > 0.70f ? 0.42 : 0.0;
                    if (random.NextDouble() > chance) continue;
                    Vector3 p = OnGround(new Vector3(x0 + (j + Rnd(-0.4f, 0.4f)) * Cell, 0f, z0 + (k + Rnd(-0.4f, 0.4f)) * Cell)) + Vector3.down * 0.8f;
                    if (ByHouse(p, 20f) || Booked(p, 9f) || InSun(ArcAt(p)) && d < 215f || InVillage(ArcAt(p)) && d < 150f) continue;
                    if (d < 80f) Solid(p, 4f);
                    int key = (k / 32) * 1000 + j / 32;
                    Soup b;
                    if (!blocks.TryGetValue(key, out b)) blocks[key] = b = new Soup();
                    float tall = Rnd(17f, 29f), a = Rnd(0f, Mathf.PI);
                    for (int c = 0; c < 2; c++) b.Stand(p, new Vector3(Mathf.Cos(a + c * 1.57f), 0f, Mathf.Sin(a + c * 1.57f)), tall * 0.72f, tall);
                }
            foreach (Soup b in blocks.Values) Show("Cedars", b.Make("Cedars"), mats.Named("Cedar"), true);
        }

        void Bushes()
        {
            for (int part = 0; part < 34; part++)
            {
                var b = new Soup();
                float from = track.Length * part / 34f, to = track.Length * (part + 1) / 34f;
                for (int side = -1; side <= 1; side += 2)
                    for (float s = from; s < to; s += Rnd(8f, 26f))
                    {
                        TrackFrame f = track.Sample(s);
                        Vector3 p = f.pos + Flat(f.right) * (side * Rnd(37f, 46f));
                        if (Read(near, p) < 35.5f || InSun(ArcAt(p))) continue;
                        float w = Rnd(7f, 12f);
                        b.Stand(OnGround(p) + Vector3.down * 0.4f, (Flat(f.forward) + Flat(f.right) * Rnd(-0.45f, 0.45f)).normalized, w, w * Rnd(0.22f, 0.32f));
                    }
                if (b.v.Count > 0) Show("Bushes", b.Make("Bushes"), mats.Named("Bush"), false);
            }
        }
    }

    /// The painted sky: clouds all round and Mount Fuji. It travels with the camera, so it always looks far away.
    public class Backdrop : MonoBehaviour
    {
        public Camera cam;
        Transform holder;

        public void Build(Mats mats)
        {
            holder = new GameObject("Backdrop").transform;
            holder.SetParent(transform, false);
            const int Sides = 48;
            const float Radius = 2600f, Low = -160f, High = 1500f;
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int i = 0; i <= Sides; i++)
            {
                float a = i * Mathf.PI * 2f / Sides, u = Mathf.PingPong(i * 4f / Sides, 1f); // four pictures, every second one mirrored
                Vector3 d = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * Radius;
                v.Add(d + Vector3.up * Low); v.Add(d + Vector3.up * High); uv.Add(new Vector2(u, 0f)); uv.Add(new Vector2(u, 1f));
                if (i == Sides) break;
                int q = i * 2;
                t.Add(q); t.Add(q + 1); t.Add(q + 3); t.Add(q); t.Add(q + 3); t.Add(q + 2);
            }
            Add("Clouds", v, uv, t, mats.Named("SkyClouds"));
            Vector3 mid = Quaternion.Euler(0f, 14f, 0f) * Vector3.forward * 2450f, side = Quaternion.Euler(0f, 14f, 0f) * Vector3.right * 1250f;
            Add("Mount Fuji", new List<Vector3> { mid - side + Vector3.down * 130f, mid - side + Vector3.up * 780f, mid + side + Vector3.up * 780f, mid + side + Vector3.down * 130f },
                new List<Vector2> { Vector2.zero, Vector2.up, Vector2.one, Vector2.right }, new List<int> { 0, 1, 2, 0, 2, 3 }, mats.Named("SkyFuji"));
        }

        /// The evening sky of Warehouse Nine: one picture all round, from just under the horizon to straight overhead, with the sun in its middle.
        public void Sunset(Mats mats, float sunYaw)
        {
            holder = new GameObject("Backdrop").transform;
            holder.SetParent(transform, false);
            const int Sides = 72, Rows = 24;
            const float Radius = 2600f, Low = -8f;
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int k = 0; k <= Rows; k++)
                for (int i = 0; i <= Sides; i++)
                {
                    float up = Mathf.Lerp(Low, 90f, k / (float)Rows), round = sunYaw - 180f + 360f * i / Sides;
                    v.Add(Quaternion.Euler(-up, round, 0f) * Vector3.forward * Radius);
                    uv.Add(new Vector2(i / (float)Sides, k / (float)Rows));
                    if (k == Rows || i == Sides) continue;
                    int q = k * (Sides + 1) + i, r = q + Sides + 1;
                    t.Add(q); t.Add(r); t.Add(r + 1); t.Add(q); t.Add(r + 1); t.Add(q + 1);
                }
            Add("Sunset", v, uv, t, mats.Named("SkySunset"));
        }

        void Add(string name, List<Vector3> v, List<Vector2> uv, List<int> t, Material m)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(t, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
            var g = new GameObject(name);
            g.transform.SetParent(holder, false);
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = g.AddComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        void LateUpdate()
        {
            if (cam == null || holder == null) return;
            bool inside = cam.transform.position.y < -200f; // the showroom
            if (holder.gameObject.activeSelf == inside) holder.gameObject.SetActive(!inside);
            holder.position = cam.transform.position;
        }
    }
}
