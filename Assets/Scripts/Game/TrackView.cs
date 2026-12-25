using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HoverRacer
{
    /// Builds the road: wet asphalt, lane paint, barriers with light strips, boost pads and the crossing.
    public static class TrackView
    {
        const int ChunkSize = 100;
        const float WallHeight = 1.5f, StripHeight = 0.22f, WallLean = 0.7f, Thickness = 1.3f, Tile = 10f;

        class Shape
        {
            public readonly List<Vector3> v = new List<Vector3>();
            public readonly List<Vector2> uv = new List<Vector2>();
            public readonly List<int>[] tris;
            public Shape(int materials) { tris = new List<int>[materials]; for (int i = 0; i < materials; i++) tris[i] = new List<int>(); }

            /// Corners run clockwise when seen from the visible side.
            public void Quad(int mat, Vector3 a, Vector3 b, Vector3 c, Vector3 d, float u0, float u1, float v0, float v1)
            {
                int i = v.Count;
                v.Add(a); v.Add(b); v.Add(c); v.Add(d);
                uv.Add(new Vector2(u0, v0)); uv.Add(new Vector2(u0, v1)); uv.Add(new Vector2(u1, v1)); uv.Add(new Vector2(u1, v0));
                List<int> t = tris[mat];
                t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i); t.Add(i + 2); t.Add(i + 3);
            }

            public MeshRenderer Spawn(string name, Material[] mats, Transform root)
            {
                var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
                mesh.SetVertices(v); mesh.SetUVs(0, uv);
                mesh.subMeshCount = tris.Length;
                for (int i = 0; i < tris.Length; i++) mesh.SetTriangles(tris[i], i);
                mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
                var g = new GameObject(name);
                g.transform.SetParent(root, false);
                g.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = g.AddComponent<MeshRenderer>();
                r.sharedMaterials = mats;
                r.shadowCastingMode = ShadowCastingMode.Off;
                return r;
            }
        }

        public static void Build(Track track, Mats m, Transform root, string course)
        {
            bool plain = course != "shibuya"; // concrete barriers outside the city
            string left = "Neon_Cyan", right = "Neon_Magenta";
            if (course == "sakura") { left = "Strip_Pink"; right = "Strip_Warm"; }
            if (course == "satoyama") left = right = "Strip_Warm";
            if (course == "warehouse") { left = "Strip_Warm"; right = "Strip_White"; }
            if (course == "undersea") right = "Strip_Coral";
            Material[] mats = { m.road, m.Named(plain ? "Concrete" : "DarkMetal"), m.Named(left), m.Named(right), m.Named("Concrete"), m.paint };
            for (int i = 0; i < track.Count; i += ChunkSize)
                BuildChunk(track, i, Mathf.Min(ChunkSize, track.Count - i), mats, root);
            Material[] marks = { m.Named("RoadPatch"), m.Named("RoadWorn"), m.paint, m.Named("RoadRed"), m.Named("RoadStud"), m.Named("DarkMetal"), m.Named("RoadArrow"), m.Named("RoadAds") };
            bool ads = course == "warehouse" || course == "satoyama"; // the two courses with the emptiest roadside
            for (int i = 0; i < track.Count; i += ChunkSize)
                BuildMarks(track, i, Mathf.Min(ChunkSize, track.Count - i), marks, ads, root);
            foreach (BoostPad p in track.pads) BuildPad(track, p, m.pad, root);
            if (course == "shibuya") BuildCrossing(track, m.paint, root); else BuildLine(track, m.paint, root);
        }

        public static void BuildGround(Mats m, Transform root)
        {
            Box("Ground", new Vector3(700f, CityPlan.GroundY - 0.5f, 200f), Quaternion.identity, new Vector3(4000f, 1f, 4000f), m.ground, root);
        }

        static void BuildChunk(Track track, int start, int count, Material[] mats, Transform root)
        {
            var q = new Shape(mats.Length);
            float w = Track.HalfWidth, step = track.Length / track.Count;
            for (int i = start; i < start + count; i++)
            {
                TrackFrame a = track.Raw(i), b = track.Raw(i + 1);
                float v0 = i * step / Tile, v1 = (i + 1) * step / Tile, k = w / Tile;
                q.Quad(0, At(a, -w, 0), At(b, -w, 0), At(b, w, 0), At(a, w, 0), -k, k, v0, v1);

                float o = w + WallLean, top = WallHeight + StripHeight;
                // Barriers, with a light strip along the top: cyan on the left, magenta on the right
                q.Quad(1, At(a, -o, WallHeight), At(b, -o, WallHeight), At(b, -w, 0), At(a, -w, 0), 0, 1, v0, v1);
                q.Quad(1, At(a, w, 0), At(b, w, 0), At(b, o, WallHeight), At(a, o, WallHeight), 0, 1, v0, v1);
                q.Quad(2, At(a, -o, top), At(b, -o, top), At(b, -o, WallHeight), At(a, -o, WallHeight), 0, 1, v0, v1);
                q.Quad(3, At(a, o, WallHeight), At(b, o, WallHeight), At(b, o, top), At(a, o, top), 0, 1, v0, v1);

                // Outer faces and underside, seen from other parts of the lap
                const float t = Thickness;
                float e = o + 0.5f;
                q.Quad(1, At(a, -e, top), At(b, -e, top), At(b, -o, top), At(a, -o, top), 0, 1, v0, v1);
                q.Quad(1, At(a, o, top), At(b, o, top), At(b, e, top), At(a, e, top), 0, 1, v0, v1);
                q.Quad(4, At(a, -e, -t), At(b, -e, -t), At(b, -e, top), At(a, -e, top), 0, 0.4f, v0, v1);
                q.Quad(4, At(a, e, top), At(b, e, top), At(b, e, -t), At(a, e, -t), 0, 0.4f, v0, v1);
                q.Quad(4, At(a, e, -t), At(b, e, -t), At(b, -e, -t), At(a, -e, -t), 0, 6.8f, v0, v1);

                // Paint: solid edge lines and five dashed lane lines
                Line(q, a, b, -w + 0.9f, 0.1f); Line(q, a, b, w - 0.9f, 0.1f);
                if (i % 8 < 3) { for (int lane = -2; lane <= 2; lane++) Line(q, a, b, lane * 10.6f, 0.09f); }
            }
            q.Spawn("Road " + start, mats, root);
        }

        static void Line(Shape q, TrackFrame a, TrackFrame b, float x, float half)
        {
            q.Quad(5, At(a, x - half, 0.015f), At(b, x - half, 0.015f), At(b, x + half, 0.015f), At(a, x + half, 0.015f), 0, 1, 0, 1);
        }

        const float Bend = 0.0035f; // rad/m: from here on a corner gets kerbs and arrow boards

        /// What makes a road look used: repairs, seams, worn driving lines, studs, kerbs, and arrow boards at the corners.
        static void BuildMarks(Track track, int start, int count, Material[] mats, bool ads, Transform root)
        {
            var q = new Shape(mats.Length);
            var random = new System.Random(start + 7);
            float w = Track.HalfWidth, step = track.Length / track.Count;
            int every = Mathf.Max(1, Mathf.RoundToInt(18f / step)), apart = Mathf.Max(8, Mathf.RoundToInt(110f / step));
            for (int i = start; i < start + count; i++)
            {
                TrackFrame a = track.Raw(i), b = track.Raw(i + 1);
                float s = i * step;
                // Two worn lines where everybody drives
                float x0 = track.Line.X(s), x1 = track.Line.X((i + 1) % track.Count * step);
                for (int side = -1; side <= 1; side += 2)
                    Strip(q, 1, a, b, x0 + side * 1.2f - 0.5f, x1 + side * 1.2f - 0.5f, 1f, 0.011f, s, step);
                if (i % 8 == 5) // studs between the dashes
                    for (int lane = -2; lane <= 2; lane++)
                    {
                        Vector3 along = a.forward * 0.6f;
                        q.Quad(4, At(a, lane * 10.6f - 0.11f, 0.03f), At(a, lane * 10.6f - 0.11f, 0.03f) + along, At(a, lane * 10.6f + 0.11f, 0.03f) + along, At(a, lane * 10.6f + 0.11f, 0.03f), 0, 1, 0, 1);
                    }
                if (i % 25 == 12) // a seam across the whole road
                {
                    Vector3 along = a.forward * 0.14f;
                    q.Quad(1, At(a, -w, 0.012f), At(a, -w, 0.012f) + along, At(a, w, 0.012f) + along, At(a, w, 0.012f), 0, 6f, 0, 0.02f);
                }
                if (ads && i % apart == apart / 2)
                    for (int n = 0; n < 4; n++) Advert(q, track.Sample(s + n * 7f), i / apart % 2 == 0 ? -1f : 1f, (i / apart + n) % 4);
                if (Mathf.Abs(a.curve) < Bend) continue;
                if (Mathf.Abs(track.Raw(i - 1).curve) < Bend) // the bend starts here: arrows on the road before it
                    for (int n = 0; n < 3; n++)
                        for (int lane = -1; lane <= 1; lane++) Painted(q, track.Sample(s - 40f - n * 22f), lane * 21.2f - 5.3f * lane, a.curve > 0f ? 1f : -1f);
                int kerb = i / 2 % 2 == 0 ? 2 : 3;
                Strip(q, kerb, a, b, -w, -w, 1.4f, 0.014f, s, step);
                Strip(q, kerb, a, b, w - 1.4f, w - 1.4f, 1.4f, 0.014f, s, step);
                if (i % every == 0) Board(q, a, a.curve > 0f ? 1f : -1f);
            }
            for (int n = 0; n < 5; n++) // repairs
            {
                int at = start + random.Next(count), length = 2 + random.Next(5);
                float x = -w + 2f + (float)random.NextDouble() * (2f * w - 10f), wide = 2.5f + (float)random.NextDouble() * 4f;
                for (int i = at; i < at + length; i++)
                    Strip(q, 0, track.Raw(i), track.Raw(i + 1), x, x, wide, 0.008f, i * step, step);
            }
            q.Spawn("Marks " + start, mats, root).rayTracingMode = UnityEngine.Experimental.Rendering.RayTracingMode.Off; // flat paint needs no place in the reflections
        }

        static void Strip(Shape q, int mat, TrackFrame a, TrackFrame b, float x0, float x1, float wide, float y, float s, float step)
        {
            q.Quad(mat, At(a, x0, y), At(b, x1, y), At(b, x1 + wide, y), At(a, x0 + wide, y), x0 / Tile, (x0 + wide) / Tile, s / Tile, (s + step) / Tile);
        }

        /// An arrow board on two posts behind the outer barrier. turn: 1 = the road bends to the right.
        static void Board(Shape q, TrackFrame f, float turn)
        {
            float mid = -turn * (Track.HalfWidth + 2.6f);
            Face(q, 5, f, mid - 2.1f, mid + 2.1f, 1.9f, 4.5f, 0f);
            Face(q, 5, f, mid - 1.6f, mid - 1.4f, -1.3f, 1.9f, 0.05f);
            Face(q, 5, f, mid + 1.4f, mid + 1.6f, -1.3f, 1.9f, 0.05f);
            for (int half = -1; half <= 1; half += 2)
            {
                const float y = 3.2f, tall = 1.0f;
                Vector3 off = f.forward * -0.03f;
                Vector3 back = At(f, mid - turn * 1.2f, y + half * tall) + off, front = At(f, mid, y + half * tall) + off;
                Vector3 tip = At(f, mid + turn * 1.2f, y) + off, notch = At(f, mid, y) + off;
                if (turn * half > 0f) q.Quad(6, back, front, tip, notch, 0, 1, 0, 1); else q.Quad(6, notch, tip, front, back, 0, 1, 0, 1);
            }
        }

        /// A wide arrow painted flat on the road.
        static void Painted(Shape q, TrackFrame f, float x, float turn)
        {
            for (int half = -1; half <= 1; half += 2)
            {
                Vector3 far = f.forward * (half * 4.5f);
                Vector3 back = At(f, x - turn * 2.4f, 0.017f) + far, front = At(f, x - turn * 0.6f, 0.017f) + far, tip = At(f, x + turn * 2.4f, 0.017f), notch = At(f, x + turn * 0.6f, 0.017f);
                if (turn * half > 0f) q.Quad(2, back, front, tip, notch, 0, 1, 0, 1); else q.Quad(2, notch, tip, front, back, 0, 1, 0, 1);
            }
        }

        /// A billboard that stands on the barrier and faces the road. side: -1 = left. which: 0 to 3, the wide pictures of the sign sheet.
        static void Advert(Shape q, TrackFrame f, float side, int which)
        {
            float x = side * (Track.HalfWidth + WallLean + 0.2f), u = which % 2 * 0.5f, v = which / 2 * 0.25f;
            const float low = 1.75f, high = 5.05f;
            Vector3 along = f.forward * (-side * 3.3f); // from the reader's left to the reader's right
            Vector3 a = At(f, x, low) - along, b = At(f, x, high) - along, c = At(f, x, high) + along, d = At(f, x, low) + along, back = f.right * (side * 0.08f);
            q.Quad(7, a, b, c, d, u + 0.002f, u + 0.498f, v + 0.002f, v + 0.248f);
            q.Quad(5, d + back, c + back, b + back, a + back, 0, 1, 0, 1);
        }

        /// An upright rectangle that faces the drivers, and its back.
        static void Face(Shape q, int mat, TrackFrame f, float x0, float x1, float y0, float y1, float behind)
        {
            Vector3 off = f.forward * behind, a = At(f, x0, y0) + off, b = At(f, x0, y1) + off, c = At(f, x1, y1) + off, d = At(f, x1, y0) + off;
            q.Quad(mat, a, b, c, d, 0, 1, 0, 1); q.Quad(mat, d, c, b, a, 0, 1, 0, 1);
        }

        static void BuildPad(Track track, BoostPad p, Material m, Transform root)
        {
            var q = new Shape(1);
            for (int c = 0; c < 3; c++) // three chevrons that point down the track
            {
                float s = p.s - BoostPad.Length * 0.5f + c * BoostPad.Length / 3f;
                TrackFrame back = track.Sample(s), mid = track.Sample(s + 1.8f), tip = track.Sample(s + 3.6f);
                const float y = 0.05f, h = BoostPad.HalfWidth;
                q.Quad(0, At(back, p.x - h, y), At(mid, p.x - h, y), At(tip, p.x, y), At(mid, p.x, y), 0, 1, 0, 1);
                q.Quad(0, At(mid, p.x, y), At(tip, p.x, y), At(mid, p.x + h, y), At(back, p.x + h, y), 0, 1, 0, 1);
            }
            q.Spawn("Boost pad", new[] { m }, root);
        }

        /// A chequered start line.
        static void BuildLine(Track track, Material paint, Transform root)
        {
            var q = new Shape(1);
            for (int row = 0; row < 3; row++)
            {
                TrackFrame a = track.Sample(row * 1.6f), b = track.Sample(row * 1.6f + 1.6f);
                for (int i = row % 2; i < 40; i += 2)
                    q.Quad(0, At(a, -32f + i * 1.6f, 0.02f), At(b, -32f + i * 1.6f, 0.02f), At(b, -30.4f + i * 1.6f, 0.02f), At(a, -30.4f + i * 1.6f, 0.02f), 0, 1, 0, 1);
            }
            q.Spawn("Start line", new[] { paint }, root);
        }

        /// The scramble crossing: zebra stripes over the road on both sides of the line, and out into the plaza.
        static void BuildCrossing(Track track, Material paint, Transform root)
        {
            var q = new Shape(1);
            for (int side = -1; side <= 1; side += 2)
            {
                for (float x = -30.5f; x < 30f; x += 1.0f)
                {
                    float s0 = side > 0 ? 14f : -20f;
                    for (int k = 0; k < 3; k++)
                    {
                        TrackFrame a = track.Sample(s0 + k * 2f), b = track.Sample(s0 + k * 2f + 2f);
                        q.Quad(0, At(a, x, 0.02f), At(b, x, 0.02f), At(b, x + 0.5f, 0.02f), At(a, x + 0.5f, 0.02f), 0, 1, 0, 1);
                    }
                }
                TrackFrame f = track.Sample(0f);
                float y = CityPlan.GroundY - f.pos.y + 0.03f;
                for (float z = -20f; z < 20f; z += 1.1f)
                {
                    float x0 = side > 0 ? 38f : -46f;
                    Vector3 p = f.pos + f.forward * z, n = f.forward * 0.55f;
                    q.Quad(0, p + f.right * x0 + f.up * y, p + n + f.right * x0 + f.up * y, p + n + f.right * (x0 + 8f) + f.up * y, p + f.right * (x0 + 8f) + f.up * y, 0, 1, 0, 1);
                }
            }
            q.Spawn("Scramble crossing", new[] { paint }, root);
        }

        public static GameObject Box(string name, Vector3 pos, Quaternion rot, Vector3 size, Material m, Transform parent)
        {
            GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.Destroy(g.GetComponent<Collider>());
            g.name = name;
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos; g.transform.localRotation = rot; g.transform.localScale = size;
            var r = g.GetComponent<Renderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = ShadowCastingMode.Off;
            return g;
        }

        static Vector3 At(TrackFrame f, float x, float y) { return f.pos + f.right * x + f.up * y; }
    }
}
