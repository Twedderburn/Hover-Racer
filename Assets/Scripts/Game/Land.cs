using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HoverRacer
{
    /// What the landscapes share: ground that follows the road, pieces from the Blender kits, pillars and a self-check.
    public abstract class Land
    {
        protected const float Cell = 8f;
        const float Reach = 320f;
        readonly float Margin; // ground beyond the outermost road
        readonly List<Vector4> solids = new List<Vector4>();
        readonly List<Vector3> pillarFeet = new List<Vector3>();
        protected readonly Track track;
        protected readonly Mats mats;
        protected readonly Transform root;
        protected readonly System.Random random = new System.Random(20261224);
        protected readonly List<float> gates = new List<float>();
        protected float x0, z0;
        protected int nx, nz;
        protected float[] ground, near; // height, and distance to the closest road, at every grid point

        class Piece { public Mesh mesh; public Material[] mats; public Quaternion rot; public Vector3 scale; }
        readonly Dictionary<string, Piece> pieces = new Dictionary<string, Piece>();

        /// Many flat pictures in one mesh.
        protected class Soup
        {
            public readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
            public readonly List<Vector2> uv = new List<Vector2>();
            public readonly List<int> t = new List<int>();
            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, float u0 = 0f, float u1 = 1f, float v0 = 0f, float v1 = 1f)
            {
                int i = v.Count;
                v.Add(a); v.Add(b); v.Add(c); v.Add(d);
                for (int k = 0; k < 4; k++) n.Add(normal);
                uv.Add(new Vector2(u0, v0)); uv.Add(new Vector2(u0, v1)); uv.Add(new Vector2(u1, v1)); uv.Add(new Vector2(u1, v0));
                t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i); t.Add(i + 2); t.Add(i + 3);
            }
            /// A picture that stands on the ground, seen from both sides.
            public void Stand(Vector3 foot, Vector3 across, float width, float height)
            {
                Vector3 h = across * (width * 0.5f), up = Vector3.up * height;
                Quad(foot - h, foot - h + up, foot + h + up, foot + h, Vector3.up);
            }
            public Mesh Make(string name)
            {
                var m = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
                m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(t, 0);
                m.RecalculateTangents(); m.RecalculateBounds();
                return m;
            }
        }

        protected Land(Track track, Mats mats, Transform parent, string name, float margin)
        {
            this.track = track; this.mats = mats; Margin = margin;
            root = new GameObject(name).transform;
            root.SetParent(parent, false);
            foreach (string file in new[] { "Sakura/Kit", "Scenery/Kit", "Scenery/Yard", "Scenery/Landmarks", "Scenery/LandmarksB" })
            {
                var kit = Resources.Load<GameObject>(file);
                if (kit == null) { Debug.LogError("Assets/Resources/" + file + ".fbx is missing."); continue; }
                foreach (MeshFilter f in kit.GetComponentsInChildren<MeshFilter>(true))
                {
                    Material[] m = f.GetComponent<MeshRenderer>().sharedMaterials;
                    for (int i = 0; i < m.Length; i++) m[i] = mats.Named(m[i] != null ? m[i].name : "");
                    pieces[f.name] = new Piece { mesh = f.sharedMesh, mats = m, rot = f.transform.localRotation, scale = f.transform.localScale };
                }
            }
        }

        protected float Rnd(float a, float b) { return a + (b - a) * (float)random.NextDouble(); }

        /// Works out the ground: just under the road beside it, under the lower road at the bridge, hills further out.
        protected void Shape()
        {
            float x1 = -1e9f, z1 = -1e9f; x0 = 1e9f; z0 = 1e9f;
            for (int i = 0; i < track.Count; i += 4)
            {
                Vector3 p = track.Raw(i).pos;
                x0 = Mathf.Min(x0, p.x); x1 = Mathf.Max(x1, p.x); z0 = Mathf.Min(z0, p.z); z1 = Mathf.Max(z1, p.z);
            }
            x0 -= Margin; z0 -= Margin;
            nx = Mathf.CeilToInt((x1 + Margin - x0) / Cell) + 1; nz = Mathf.CeilToInt((z1 + Margin - z0) / Cell) + 1;
            int n = nx * nz, span = Mathf.CeilToInt(Reach / Cell);
            var sum = new float[n]; var weight = new float[n]; var cap = new float[n];
            ground = new float[n]; near = new float[n]; arc = new float[n];
            for (int i = 0; i < n; i++) { cap[i] = 1e9f; near[i] = 1e9f; }
            for (int i = 0; i < track.Count; i += 3)
            {
                TrackFrame f = track.Raw(i);
                Vector2 flat = new Vector2(f.right.x, f.right.z).normalized;
                float slope = f.right.y / Mathf.Max(0.3f, new Vector2(f.right.x, f.right.z).magnitude);
                int ci = Mathf.RoundToInt((f.pos.x - x0) / Cell), ck = Mathf.RoundToInt((f.pos.z - z0) / Cell);
                for (int k = Mathf.Max(0, ck - span); k <= Mathf.Min(nz - 1, ck + span); k++)
                    for (int j = Mathf.Max(0, ci - span); j <= Mathf.Min(nx - 1, ci + span); j++)
                    {
                        float dx = x0 + j * Cell - f.pos.x, dz = z0 + k * Cell - f.pos.z, d2 = dx * dx + dz * dz;
                        if (d2 > Reach * Reach) continue;
                        float across = Mathf.Clamp(dx * flat.x + dz * flat.y, -34f, 34f), y = f.pos.y + slope * across;
                        float w = 1f / ((d2 + 60f) * (d2 + 60f));
                        int at = k * nx + j;
                        sum[at] += w * y; weight[at] += w;
                        float d = Mathf.Sqrt(d2);
                        if (d < near[at]) { near[at] = d; arc[at] = i * track.Length / track.Count; }
                        if (d < 80f) cap[at] = Mathf.Min(cap[at], y + Verge(d));
                    }
            }
            for (int i = 0; i < n; i++)
            {
                float x = (i % nx) * Cell, z = (i / nx) * Cell;
                float road = weight[i] > 0f ? sum[i] / weight[i] : 12f;
                ground[i] = Mathf.Min(Height(road - 1.2f, near[i], x, z), cap[i]);
            }
        }

        /// How high the ground may be next to the road, against the road itself, at this distance from its middle.
        protected virtual float Verge(float d) { return -1.2f + Mathf.Max(0f, d - 44f) * 0.45f; }

        /// The ground height, from the height just under the closest road.
        protected virtual float Height(float road, float far, float x, float z)
        {
            float d = Mathf.Min(far, 400f), away = Mathf.SmoothStep(0f, 1f, (d - 46f) / 260f);
            float hills = 6f + 46f * Mathf.PerlinNoise(x / 310f + 3.1f, z / 310f + 7.7f);
            float bumps = Mathf.SmoothStep(0f, 1f, (d - 40f) / 20f) * 2.4f * Mathf.PerlinNoise(x / 23f, z / 23f);
            return road + away * hills + bumps;
        }

        /// The look of one square of ground.
        protected virtual string Cover(int j, int k) { return "Floor"; }

        /// Something a car would hit, for the self-check.
        protected void Solid(Vector3 p, float radius) { solids.Add(new Vector4(p.x, p.y, p.z, radius)); }

        /// The piece of track is upside down or steep: the loop.
        protected static bool Steep(TrackFrame f) { return f.up.y < 0.8f; }

        protected void Finish() { if (SelfCheck.Wanted) Report = Measure() + "; landmarks without room: " + (string.IsNullOrEmpty(Missing) ? "none" : Missing); Missing = null; }

        protected float Read(float[] grid, Vector3 p)
        {
            float u = Mathf.Clamp((p.x - x0) / Cell, 0f, nx - 1.01f), v = Mathf.Clamp((p.z - z0) / Cell, 0f, nz - 1.01f);
            int j = (int)u, k = (int)v; u -= j; v -= k;
            int a = k * nx + j;
            return Mathf.Lerp(Mathf.Lerp(grid[a], grid[a + 1], u), Mathf.Lerp(grid[a + nx], grid[a + nx + 1], u), v);
        }

        protected Vector3 OnGround(Vector3 p) { p.y = Read(ground, p); return p; }

        protected void Ground()
        {
            const int Block = 64;
            for (int bk = 0; bk < nz - 1; bk += Block)
                for (int bj = 0; bj < nx - 1; bj += Block)
                {
                    int w = Mathf.Min(Block, nx - 1 - bj), h = Mathf.Min(Block, nz - 1 - bk);
                    var v = new List<Vector3>(); var nor = new List<Vector3>(); var uv = new List<Vector2>(); var parts = new SortedDictionary<string, List<int>>();
                    for (int k = 0; k <= h; k++)
                        for (int j = 0; j <= w; j++)
                        {
                            int a = bj + j, b = bk + k;
                            v.Add(new Vector3(x0 + a * Cell, ground[b * nx + a], z0 + b * Cell));
                            float gx = ground[b * nx + Mathf.Min(a + 1, nx - 1)] - ground[b * nx + Mathf.Max(a - 1, 0)];
                            float gz = ground[Mathf.Min(b + 1, nz - 1) * nx + a] - ground[Mathf.Max(b - 1, 0) * nx + a];
                            nor.Add(new Vector3(-gx, 2f * Cell, -gz).normalized);
                            uv.Add(new Vector2(a * Cell / 7f, b * Cell / 7f));
                        }
                    for (int k = 0; k < h; k++)
                        for (int j = 0; j < w; j++)
                        {
                            int i = k * (w + 1) + j;
                            string cover = Cover(bj + j, bk + k);
                            List<int> t;
                            if (!parts.TryGetValue(cover, out t)) parts[cover] = t = new List<int>();
                            t.Add(i); t.Add(i + w + 1); t.Add(i + w + 2); t.Add(i); t.Add(i + w + 2); t.Add(i + 1);
                        }
                    var m = new Mesh { name = "Forest floor", indexFormat = IndexFormat.UInt32 };
                    m.SetVertices(v); m.SetNormals(nor); m.SetUVs(0, uv);
                    m.subMeshCount = parts.Count;
                    var looks = new List<Material>();
                    foreach (KeyValuePair<string, List<int>> q in parts) { m.SetTriangles(q.Value, looks.Count); looks.Add(mats.Named(q.Key)); }
                    m.RecalculateTangents(); m.RecalculateBounds();
                    Show("Ground", m, looks[0], false).GetComponent<MeshRenderer>().sharedMaterials = looks.ToArray();
                }
        }

        protected GameObject Show(string name, Mesh mesh, Material mat, bool shadow)
        {
            var g = new GameObject(name);
            g.transform.SetParent(root, false);
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = g.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return g;
        }

        protected Transform Put(string piece, Vector3 pos, Quaternion turn, Vector3 scale, bool shadow)
        {
            Piece k;
            if (!pieces.TryGetValue(piece, out k)) { Debug.LogWarning("The forest kit has no piece called " + piece); return root; }
            Transform holder = new GameObject(piece).transform;
            holder.SetParent(root, false);
            holder.localPosition = pos; holder.localRotation = turn; holder.localScale = scale;
            var g = new GameObject("Mesh");
            g.transform.SetParent(holder, false);
            g.transform.localRotation = k.rot; g.transform.localScale = k.scale;
            g.AddComponent<MeshFilter>().sharedMesh = k.mesh;
            var r = g.AddComponent<MeshRenderer>();
            r.sharedMaterials = k.mats;
            r.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return holder;
        }

        protected Mesh MeshOf(string piece) { Piece k; return pieces.TryGetValue(piece, out k) ? k.mesh : null; }

        protected static Vector3 Flat(Vector3 v) { v.y = 0f; return v.normalized; }

        /// True when another part of the lap runs close to this part.
        protected bool Crowded(float s, float radius)
        {
            Vector3 p = track.Sample(s).pos;
            for (float q = 0f; q < track.Length; q += 10f)
            {
                float along = Mathf.Abs(Mathf.Repeat(q - s + track.Length * 0.5f, track.Length) - track.Length * 0.5f);
                if (along < radius * 2.2f) continue;
                Vector3 d = track.Sample(q).pos - p; d.y = 0f;
                if (d.sqrMagnitude < radius * radius) return true;
            }
            return false;
        }

        protected bool ByGate(float s, float gap)
        {
            foreach (float g in gates) if (Mathf.Abs(g - s) < gap) return true;
            return false;
        }

        // ---- Landmarks: one big thing per place, and nothing in front of it

        protected float[] arc; // for each square of ground: how far round the lap the closest road is
        readonly List<Vector4> sights = new List<Vector4>(); // from the road to a landmark, seen from above
        protected static string Missing;

        /// Keeps the view free from this part of the road to the landmark.
        protected void Sight(float from, float to, Vector3 p)
        {
            for (float s = from; s <= to; s += 15f) { Vector3 a = track.Sample(s).pos; sights.Add(new Vector4(a.x, a.z, p.x, p.z)); }
        }

        readonly List<Vector3> booked = new List<Vector3>(); // x, z and radius of the ground under a landmark
        LandmarkLife life;
        protected LandmarkLife Life { get { if (life == null) life = root.gameObject.AddComponent<LandmarkLife>(); return life; } }

        /// Puts a landmark down, keeps its ground free and tells the self-check when the road comes too close to it.
        protected Transform Landmark(string piece, Vector3 p, Vector3 facing, float size, float radius)
        {
            if (Read(near, p) < radius + 34f) Missing += " " + piece;
            Book(p, radius);
            Solid(p, radius);
            return Put(piece, p, Quaternion.LookRotation(facing), Vector3.one * size, true);
        }

        protected void Book(Vector3 p, float radius) { booked.Add(new Vector3(p.x, p.z, radius)); }

        /// A landmark stands here, or the view to one goes over this place.
        protected bool Booked(Vector3 p, float room)
        {
            foreach (Vector3 b in booked) if (new Vector2(b.x - p.x, b.y - p.z).sqrMagnitude < (b.z + room) * (b.z + room)) return true;
            return InSight(p, room);
        }

        protected bool InSight(Vector3 p, float room)
        {
            var q = new Vector2(p.x, p.z);
            foreach (Vector4 l in sights)
            {
                Vector2 a = new Vector2(l.x, l.y), d = new Vector2(l.z, l.w) - a;
                if ((a + d * Mathf.Clamp01(Vector2.Dot(q - a, d) / d.sqrMagnitude) - q).sqrMagnitude < room * room) return true;
            }
            return false;
        }

        /// The square of ground under p: how far round the lap its road is.
        protected float ArcAt(Vector3 p) { return arc[Mathf.Clamp(Mathf.RoundToInt((p.z - z0) / Cell), 0, nz - 1) * nx + Mathf.Clamp(Mathf.RoundToInt((p.x - x0) / Cell), 0, nx - 1)]; }

        /// Holds the road up where the ground is far below it.
        protected void Pillars()
        {
            for (float s = 0f; s < track.Length; s += 34f)
            {
                TrackFrame f = track.Sample(s);
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 p = f.pos + f.right * (side * 26f), foot = OnGround(p);
                    float tall = p.y - 1.2f - foot.y;
                    if (Steep(f)) continue;
                    if (tall < 5f || OverRoad(p, s)) continue;
                    GameObject g = TrackView.Box("Bridge pillar", foot + Vector3.up * (tall * 0.5f - 1f), Quaternion.LookRotation(Flat(f.forward)), new Vector3(4f, tall + 2f, 3f), mats.Named("Concrete"), root);
                    pillarFeet.Add(p);
                    g.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.On;
                }
            }
        }

        protected bool OverRoad(Vector3 p, float s)
        {
            for (float q = 0f; q < track.Length; q += 8f)
            {
                if (Mathf.Abs(Mathf.Repeat(q - s + track.Length * 0.5f, track.Length) - track.Length * 0.5f) < 130f) continue;
                Vector3 d = track.Sample(q).pos - p; d.y = 0f;
                if (d.sqrMagnitude < 39f * 39f) return true;
            }
            return false;
        }

        public static string Report = "";

        /// For the self-check: does any ground, tree or gate post stand in the road?
        string Measure()
        {
            float worst = 1e9f; int bad = 0;
            for (int i = 0; i < track.Count; i++)
                for (float x = -33f; x <= 33f; x += 3f)
                {
                    TrackFrame f = track.Raw(i);
                    if (Steep(f)) continue;
                    Vector3 p = f.pos + f.right * x;
                    float gap = p.y - Read(ground, p);
                    worst = Mathf.Min(worst, gap); if (gap < 0f) bad++;
                }
            int blocked = 0;
            string first = "";
            foreach (Vector3 p in pillarFeet) solids.Add(new Vector4(p.x, p.y, p.z, -2f)); // negative: it may hold up a road
            foreach (Vector4 q in solids)
                for (int i = 0; i < track.Count; i += 2)
                {
                    TrackFrame f = track.Raw(i);
                    if (Steep(f)) continue;
                    Vector3 d = (Vector3)q - f.pos;
                    // Measured flat: a banked bridge would otherwise count the trees far below it
                    if (Mathf.Abs(Vector3.Dot(d, Flat(f.forward))) > 2.5f + Mathf.Abs(q.w) * 0.5f || Mathf.Abs(Vector3.Dot(d, Flat(f.right))) > 33.5f + Mathf.Abs(q.w)) continue;
                    if (q.w < 0f && f.pos.y + f.right.y * Vector3.Dot(d, f.right) > q.y - 1f) continue; // the road it holds up, or one above it
                    blocked++; if (first == "") first = " (first at " + (i * track.Length / track.Count).ToString("0") + " m)"; break;
                }
            return "ground under road: smallest gap " + worst.ToString("0.00") + " m, points above the road " + bad + "; solid things checked " + solids.Count + ", in the road " + blocked + first;
        }
    }
}
