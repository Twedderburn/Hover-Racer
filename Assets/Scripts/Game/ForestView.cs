using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HoverRacer
{
    /// Sakura Forest: ground that follows the road, cherry trees that arch over it, lanterns, torii gates and falling petals.
    public partial class ForestView : Land
    {
        static readonly float[] Gates = { 150f, 640f, 700f, 760f }; // metres after the line; the rest go on the straights

        public ForestView(Track track, Mats mats, Transform parent) : base(track, mats, parent, "Forest", 460f)
        {
            FindPlaces();
            Shape();
            Ground();
            BuildPlaces();
            PlantGates();
            PlantTrees();
            PlantFar();
            PlantBushes();
            PlaceLanterns();
            Pillars();
            Petals();
            Finish();
        }

        void PlantGates()
        {
            gates.AddRange(Gates);
            for (float s = 1500f; s < track.Length - 200f; s += 10f)
            {
                // Only on straight, level road, and not too often
                if (s - gates[gates.Count - 1] < 520f || Open(s) || InBamboo(s)) continue;
                bool straight = true;
                for (float q = -40f; q <= 40f; q += 20f) { TrackFrame f = track.Sample(s + q); if (Mathf.Abs(f.curve) > 0.0008f || Mathf.Abs(f.right.y) > 0.03f) straight = false; }
                if (straight && !Crowded(s, 110f)) gates.Add(s);
            }
            foreach (float s in gates)
            {
                TrackFrame f = track.Sample(s);
                Put("Torii", f.pos, Quaternion.LookRotation(Flat(f.forward)), Vector3.one, true);
                for (int side = -1; side <= 1; side += 2) Solid(f.pos + Flat(f.right) * (side * 40f), 2f);
            }
        }

        void PlantTrees()
        {
            for (int row = 0; row < 2; row++)
                for (int side = -1; side <= 1; side += 2)
                    for (float s = Rnd(0f, 20f); s < track.Length; s += row == 0 ? Rnd(21f, 29f) : Rnd(19f, 30f))
                    {
                        if (row == 0 && ByGate(s, 21f)) continue;
                        TrackFrame f = track.Sample(s);
                        float off = row == 0 ? Rnd(40.5f, 45f) : Rnd(68f, 92f);
                        Vector3 p = f.pos + Flat(f.right) * (side * off);
                        if (Read(near, p) < (row == 0 ? 38.5f : 62f) || NoTree(p, 9f)) continue;
                        Solid(p, 4f);
                        float size = row == 0 ? Rnd(1.0f, 1.28f) : Rnd(0.75f, 1.05f);
                        Put(random.Next(2) == 0 ? "TreeA" : "TreeB", OnGround(p) + Vector3.down * 0.5f, Quaternion.Euler(0f, Rnd(0f, 360f), 0f),
                            new Vector3(size, size * Rnd(0.94f, 1.1f), size), true);
                    }
        }

        /// The deep forest: pictures of trees, two crossed for each tree, joined into large blocks.
        void PlantFar()
        {
            var blocks = new Dictionary<int, Soup>();
            for (int k = 2; k < nz - 2; k++)
                for (int j = 2; j < nx - 2; j++)
                {
                    float d = near[k * nx + j];
                    if (d < 100f || d > 440f || random.NextDouble() > (d < 220f ? 0.40 : 0.22)) continue;
                    int key = (k / 32) * 1000 + j / 32;
                    Soup b;
                    if (!blocks.TryGetValue(key, out b)) blocks[key] = b = new Soup();
                    Vector3 p = OnGround(new Vector3(x0 + (j + Rnd(-0.5f, 0.5f)) * Cell, 0f, z0 + (k + Rnd(-0.5f, 0.5f)) * Cell)) + Vector3.down * 2.5f;
                    if (NoTree(p, 18f)) continue;
                    float size = Rnd(25f, 36f), a = Rnd(0f, Mathf.PI);
                    for (int c = 0; c < 2; c++)
                        b.Stand(p, new Vector3(Mathf.Cos(a + c * 1.57f), 0f, Mathf.Sin(a + c * 1.57f)), size, size);
                }
            foreach (Soup b in blocks.Values) Show("Far trees", b.Make("Far trees"), mats.Named("Tree"), false);
        }

        void PlantBushes()
        {
            for (int part = 0; part < 34; part++)
            {
                var b = new Soup();
                float from = track.Length * part / 34f, to = track.Length * (part + 1) / 34f;
                for (int side = -1; side <= 1; side += 2)
                    for (float s = from; s < to; s += Rnd(4.5f, 8f))
                    {
                        TrackFrame f = track.Sample(s);
                        Vector3 p = f.pos + Flat(f.right) * (side * Rnd(36f, 41f));
                        if (Read(near, p) < 34.8f || Open(s) || InBamboo(s) || InLake(p, 0f)) continue;
                        float w = Rnd(9f, 14f);
                        b.Stand(OnGround(p) + Vector3.down * 0.4f, (Flat(f.forward) + Flat(f.right) * Rnd(-0.45f, 0.45f)).normalized, w, w * Rnd(0.24f, 0.34f));
                    }
                if (b.v.Count > 0) Show("Bushes", b.Make("Bushes"), mats.Named("Bush"), false);
            }
        }

        /// Lit lanterns behind both barriers. NightLook hangs its real lights at every second one.
        void PlaceLanterns()
        {
            int n = Mathf.FloorToInt(track.Length / NightLook.LampGap);
            for (int i = 0; i < n; i++)
                for (int side = -1; side <= 1; side += 2)
                {
                    TrackFrame f = track.Sample(i * NightLook.LampGap + 2f);
                    if (ByGate(i * NightLook.LampGap + 2f, 8f)) continue;
                    Vector3 p = f.pos + Flat(f.right) * (side * 36.2f);
                    if (Read(near, p) < 34.8f) continue;
                    p = OnGround(p);
                    p.y = Mathf.Max(p.y, f.pos.y + f.right.y * side * 34f - 1.4f);
                    Put("Lantern", p, Quaternion.LookRotation(Flat(f.forward)), Vector3.one * 1.15f, true);
                }
        }

        /// Fallen petals against both barriers. They are part of the road, so they stay sharp.
        void Petals()
        {
            const float Wide = 9f, Tile = 9f, Lift = 0.025f;
            float step = track.Length / track.Count;
            for (int from = 0; from < track.Count; from += 200)
            {
                var b = new Soup();
                for (int i = from; i < Mathf.Min(from + 200, track.Count); i++)
                {
                    TrackFrame p = track.Raw(i), q = track.Raw(i + 1);
                    float v0 = i * step / Tile, v1 = (i + 1) * step / Tile, w = Track.HalfWidth;
                    Vector3 pu = p.pos + p.up * Lift, qu = q.pos + q.up * Lift;
                    b.Quad(pu - p.right * w, qu - q.right * w, qu - q.right * (w - Wide), pu - p.right * (w - Wide), p.up, 0f, 1f, v0, v1);
                    b.Quad(pu + p.right * (w - Wide), qu + q.right * (w - Wide), qu + q.right * w, pu + p.right * w, p.up, 1f, 0f, v0 + 0.4f, v1 + 0.4f);
                }
                Show("Fallen petals", b.Make("Fallen petals"), mats.Named("Petals"), false);
            }
        }
    }

    /// Petals in the air: a box of them that travels with the camera.
    public class FallingPetals : MonoBehaviour
    {
        public Vector3 drift = new Vector3(1.6f, -1.5f, 0.8f);
        public float size = 1f;
        const int Count = 1000;
        static readonly Vector3 Size = new Vector3(58f, 22f, 58f);
        public Camera cam;
        public Material material;
        Mesh petal;
        readonly Vector3[] place = new Vector3[Count], spin = new Vector3[Count];
        readonly Matrix4x4[] all = new Matrix4x4[Count];

        void Start()
        {
            petal = new Mesh { name = "Petal" };
            petal.vertices = new[] { new Vector3(0f, 0f, -0.5f), new Vector3(-0.36f, 0.08f, 0.1f), new Vector3(0f, 0f, 0.5f), new Vector3(0.36f, 0.08f, 0.1f) };
            petal.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
            petal.tangents = new[] { new Vector4(1, 0, 0, 1), new Vector4(1, 0, 0, 1), new Vector4(1, 0, 0, 1), new Vector4(1, 0, 0, 1) };
            petal.uv = new Vector2[4];
            petal.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            petal.RecalculateBounds();
            var r = new System.Random(5);
            for (int i = 0; i < Count; i++)
            {
                place[i] = new Vector3((float)r.NextDouble() * Size.x, (float)r.NextDouble() * Size.y, (float)r.NextDouble() * Size.z);
                spin[i] = new Vector3((float)r.NextDouble() * 360f, (float)r.NextDouble() * 360f, 40f + 120f * (float)r.NextDouble());
            }
        }

        void LateUpdate()
        {
            if (cam == null || cam.transform.position.y < -200f) return; // not in the showroom
            float t = Time.time;
            Vector3 mid = cam.transform.position + cam.transform.forward * 25f, low = mid - Size * 0.5f;
            for (int i = 0; i < Count; i++)
            {
                Vector3 p = place[i] + new Vector3(drift.x * t + Mathf.Sin(t * 0.9f + i) * 0.7f, drift.y * t, drift.z * t + Mathf.Cos(t * 0.7f + i * 2f) * 0.7f);
                p = new Vector3(low.x + Mathf.Repeat(p.x - low.x, Size.x), low.y + Mathf.Repeat(p.y - low.y, Size.y), low.z + Mathf.Repeat(p.z - low.z, Size.z));
                all[i] = Matrix4x4.TRS(p, Quaternion.Euler(spin[i].x + spin[i].z * t, spin[i].y + 30f * t, 0f), Vector3.one * size * (0.17f + 0.13f * (i % 5) / 4f));
            }
            var rp = new RenderParams(material) { worldBounds = new Bounds(mid, Size * 1.5f), shadowCastingMode = ShadowCastingMode.Off };
            Graphics.RenderMeshInstanced(rp, petal, 0, all, Count);
        }
    }
}
