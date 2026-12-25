using System.Collections.Generic;
using UnityEngine;

namespace HoverRacer
{
    /// Sunken Shrine: sand, coral, kelp, old shrines and gates, rings of a sea tunnel, fish and whale sharks.
    public partial class ReefView : Land
    {
        // Stretches with tunnel rings, in metres after the line
        static readonly Vector2[] Tunnels = { new Vector2(220f, 520f), new Vector2(1500f, 2500f), new Vector2(6790f, 7090f) };

        public ReefView(Track track, Mats mats, Transform parent) : base(track, mats, parent, "Reef", 420f)
        {
            FindPlaces();
            Shape();
            Ground();
            Rings();
            BuildPlaces();
            Gates();
            Shrines();
            Corals();
            Kelp();
            Pillars();
            Fish();
            Finish();
        }

        protected override string Cover(int j, int k) { return "Sand"; }

        static bool InTunnel(float s, float gap)
        {
            foreach (Vector2 t in Tunnels) if (s > t.x - gap && s < t.y + gap) return true;
            return false;
        }

        void Rings()
        {
            foreach (Vector2 t in Tunnels)
                for (float s = t.x; s <= t.y; s += 14f)
                {
                    TrackFrame f = track.Sample(s);
                    if (Steep(f) || Crowded(s, 85f)) continue;
                    Put("Ring", f.pos, Quaternion.LookRotation(f.forward, f.up), Vector3.one, false);
                    for (int side = -1; side <= 1; side += 2) Solid(f.pos + Flat(f.right) * (side * 41f), 1.5f);
                }
        }

        void Gates()
        {
            for (float s = 130f; s < track.Length - 60f; s += 20f)
            {
                if (gates.Count > 0 && s - gates[gates.Count - 1] < 420f) continue;
                TrackFrame f = track.Sample(s);
                if (InTunnel(s, 60f) || Steep(f) || Mathf.Abs(f.curve) > 0.0012f || Mathf.Abs(f.right.y) > 0.05f || Mathf.Abs(f.forward.y) > 0.08f || Crowded(s, 110f)) continue;
                gates.Add(s);
                Transform g = Put("Torii", f.pos, Quaternion.LookRotation(Flat(f.forward)), Vector3.one, true);
                foreach (MeshRenderer r in g.GetComponentsInChildren<MeshRenderer>())
                {
                    var m = new Material[r.sharedMaterials.Length];
                    for (int i = 0; i < m.Length; i++) m[i] = mats.Named("SunkenWood");
                    r.sharedMaterials = m;
                }
                for (int side = -1; side <= 1; side += 2) Solid(f.pos + Flat(f.right) * (side * 40f), 2f);
            }
        }

        readonly List<Vector3> shrines = new List<Vector3>();

        void Shrines()
        {
            for (float s = 180f; s < track.Length; s += Rnd(150f, 280f))
            {
                TrackFrame f = track.Sample(s);
                int side = random.Next(2) * 2 - 1;
                Vector3 p = f.pos + Flat(f.right) * (side * Rnd(62f, 84f));
                if (Steep(f) || Read(near, p) < 58f || Booked(p, 20f)) continue;
                p = OnGround(p) + Vector3.down * 1.2f;
                Put("Shrine", p, Quaternion.LookRotation(Flat(f.right) * side) * Quaternion.Euler(Rnd(-6f, 6f), Rnd(-35f, 35f), Rnd(-6f, 6f)), Vector3.one * Rnd(0.95f, 1.35f), true);
                shrines.Add(p);
                Solid(p, 17f);
            }
        }

        bool ByShrine(Vector3 p, float gap)
        {
            foreach (Vector3 h in shrines) if (new Vector2(h.x - p.x, h.z - p.z).sqrMagnitude < gap * gap) return true;
            return false;
        }

        void Corals()
        {
            string[] looks = { "Coral", "CoralB", "CoralC" };
            var cards = new Dictionary<int, Soup>();
            for (int side = -1; side <= 1; side += 2)
                for (float s = 0f; s < track.Length; s += Rnd(4f, 11f))
                {
                    TrackFrame f = track.Sample(s);
                    if (Steep(f)) continue;
                    bool close = random.NextDouble() < 0.6;
                    Vector3 p = f.pos + Flat(f.right) * (side * (close ? Rnd(41f, 50f) : Rnd(50f, 95f)));
                    float size = close ? Rnd(0.45f, 0.85f) : Rnd(0.7f, 1.7f);
                    if (Read(near, p) < 34.5f + size * 6f || ByShrine(p, 15f) || Booked(p, 3f) && !InSight(p, 3f)) continue;
                    p = OnGround(p) + Vector3.down * (0.7f * size);
                    if (random.NextDouble() < 0.4)
                    {
                        Transform g = Put("Coral", p, Quaternion.Euler(0f, Rnd(0f, 360f), 0f), Vector3.one * size, false);
                        g.GetComponentInChildren<MeshRenderer>().sharedMaterial = mats.Named(looks[random.Next(3)]);
                    }
                    else
                    {
                        int key = (int)(s / 250f);
                        Soup b;
                        if (!cards.TryGetValue(key, out b)) cards[key] = b = new Soup();
                        float a = Rnd(0f, Mathf.PI), w = size * 11f;
                        for (int c = 0; c < 2; c++) b.Stand(p, new Vector3(Mathf.Cos(a + c * 1.57f), 0f, Mathf.Sin(a + c * 1.57f)), w, w * 0.86f);
                    }
                    Solid(p, size * 5.5f);
                }
            foreach (Soup b in cards.Values) Show("Reef", b.Make("Reef"), mats.Named("Reef"), false);
        }

        void Kelp()
        {
            var blocks = new Dictionary<int, Soup>();
            for (int k = 2; k < nz - 2; k++)
                for (int j = 2; j < nx - 2; j++)
                {
                    float d = near[k * nx + j], patch = Mathf.PerlinNoise(j / 9f + 2.2f, k / 9f + 6.6f);
                    if (d < 50f || d > 260f || patch < 0.54f || random.NextDouble() > 0.34) continue;
                    Vector3 p = OnGround(new Vector3(x0 + (j + Rnd(-0.4f, 0.4f)) * Cell, 0f, z0 + (k + Rnd(-0.4f, 0.4f)) * Cell)) + Vector3.down * 0.6f;
                    if (ByShrine(p, 22f) || Booked(p, 11f)) continue;
                    if (d < 90f) Solid(p, 8f);
                    int key = (k / 32) * 1000 + j / 32;
                    Soup b;
                    if (!blocks.TryGetValue(key, out b)) blocks[key] = b = new Soup();
                    float tall = Rnd(16f, 34f), a = Rnd(0f, Mathf.PI);
                    for (int c = 0; c < 2; c++) b.Stand(p, new Vector3(Mathf.Cos(a + c * 1.57f), 0f, Mathf.Sin(a + c * 1.57f)), Rnd(13f, 19f), tall);
                }
            foreach (Soup b in blocks.Values) Show("Kelp", b.Make("Kelp"), mats.Named("Kelp"), true);
        }

        void Fish()
        {
            var swim = root.gameObject.AddComponent<Swimmers>();
            for (float s = 420f; s < track.Length; s += 520f) // whale sharks, slowly circling over the road
            {
                TrackFrame f = track.Sample(s);
                if (Steep(f) || InTunnel(s, 170f)) continue; // or they would swim through the rings
                Vector3 c = f.pos + Flat(f.right) * Rnd(-50f, 50f) + Vector3.up * Rnd(30f, 42f);
                swim.Add(Put("Whale", c, Quaternion.identity, Vector3.one * Rnd(1.1f, 1.6f), false), c, Rnd(70f, 120f), Rnd(0.05f, 0.08f), Rnd(0f, 6f), true);
            }
            var one = new Soup();
            one.Quad(new Vector3(0f, -8f, -14f), new Vector3(0f, 8f, -14f), new Vector3(0f, 8f, 14f), new Vector3(0f, -8f, 14f), Vector3.up, 1f, 0f);
            Mesh school = one.Make("Fish");
            for (float s = 60f; s < track.Length; s += Rnd(70f, 130f))
            {
                TrackFrame f = track.Sample(s);
                if (Steep(f)) continue;
                int side = random.Next(2) * 2 - 1;
                Vector3 c = f.pos + Flat(f.right) * (side * Rnd(56f, 80f)) + Vector3.up * Rnd(12f, 34f);
                if (Read(near, c) < 52f) continue;
                swim.Add(Show("Fish", school, mats.Named("Fish"), false).transform, c, Rnd(10f, 16f), Rnd(0.1f, 0.25f), Rnd(0f, 6f), false);
            }
        }
    }

    /// Moves the fish round in slow circles.
    public class Swimmers : MonoBehaviour
    {
        struct One { public Transform t; public Vector3 mid; public float radius, speed, start; public bool whale; }
        readonly List<One> all = new List<One>();

        public void Add(Transform t, Vector3 mid, float radius, float speed, float start, bool whale)
        {
            all.Add(new One { t = t, mid = mid, radius = radius, speed = speed, start = start, whale = whale });
        }

        void Update()
        {
            foreach (One o in all)
            {
                float a = o.start + o.speed * Time.time;
                o.t.localPosition = o.mid + new Vector3(Mathf.Cos(a) * o.radius, Mathf.Sin(a * 2.3f) * 2.5f, Mathf.Sin(a) * o.radius);
                Vector3 ahead = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a));
                o.t.localRotation = Quaternion.LookRotation(ahead) * Quaternion.Euler(0f, o.whale ? 4f * Mathf.Sin(Time.time * 1.6f + o.start) : 0f, o.whale ? -8f : 0f);
            }
        }
    }
}
