using UnityEngine;

namespace HoverRacer
{
    /// The landmarks of Satoyama Road, in driving order: a railway viaduct, wind turbines, a dam, a sunflower field, a thatched village and hot air balloons.
    /// All places are metres after the start line.
    public partial class VillageView
    {
        const float Rail = 1130f, DamAt = 4850f, DamFar = 150f, DamHigh = 62f;
        Vector3 damFoot, damOut, damAlong, rail, railAlong, railAcross;

        static bool InSun(float s) { return s > 6480f && s < 7160f; }
        static bool InVillage(float s) { return s > 7930f && s < 8360f; }

        Vector3 Beside(float s, float right) { TrackFrame f = track.Sample(s); return f.pos + Flat(f.right) * right; }

        void FindPlaces()
        {
            TrackFrame f = track.Sample(DamAt);
            damOut = -Flat(f.right); damAlong = Flat(f.forward); damFoot = f.pos + damOut * DamFar; damFoot.y -= 3f;
            f = track.Sample(Rail);
            rail = f.pos; railAcross = Flat(f.right); railAlong = Flat(f.forward);
        }

        /// How far this place lies along the dam (x) and away from the road (y).
        Vector2 ByDam(float x, float z) { Vector3 d = new Vector3(x - damFoot.x, 0f, z - damFoot.z); return new Vector2(Vector3.Dot(d, damAlong), Vector3.Dot(d, damOut) + DamFar); }

        /// Ground that a landmark shapes: no rice there.
        bool Special(int j, int k)
        {
            Vector2 d = ByDam(x0 + j * Cell, z0 + k * Cell);
            float s = arc[k * nx + j];
            return Mathf.Abs(d.x) < 300f && d.y > 30f && d.y < 460f || InSun(s) || InVillage(s) && near[k * nx + j] < 130f;
        }

        protected override float Height(float road, float far, float x, float z)
        {
            float plain = Fields(road, far, x, z), d = Mathf.Min(far, 420f), px = x0 + x, pz = z0 + z;
            float s = ArcAt(new Vector3(px, 0f, pz));
            if (InSun(s)) plain = Mathf.Lerp(road + Mathf.SmoothStep(0f, 1f, (d - 40f) / 150f) * 20f, plain, Mathf.SmoothStep(0f, 1f, (d - 170f) / 70f));
            if (InVillage(s)) plain = Mathf.Lerp(road + Mathf.SmoothStep(0f, 1f, (d - 50f) / 90f) * 9f, plain, Mathf.SmoothStep(0f, 1f, (d - 130f) / 60f));

            // The dam stands between two hills, with its lake behind it
            Vector2 q = ByDam(px, pz);
            if (Mathf.Abs(q.x) < 330f && q.y > 0f && d > 40f)
            {
                float u = Mathf.Abs(q.x), wall = DamFar + 26f * (1f - Mathf.Min(1f, u / 104f) * Mathf.Min(1f, u / 104f));
                float behind = u < 104f ? (q.y > wall ? DamHigh - 6f : 0f) : (DamHigh + 6f + 14f * Mathf.PerlinNoise(px / 60f, pz / 60f)) * Mathf.SmoothStep(0f, 1f, Mathf.Max((q.y - 78f) / 62f, 0f)) * Mathf.SmoothStep(0f, 1f, (u - 92f) / 22f);
                float edge = Mathf.SmoothStep(0f, 1f, (330f - u) / 130f) * Mathf.SmoothStep(0f, 1f, (430f - q.y) / 120f) * Mathf.SmoothStep(0f, 1f, (d - 40f) / 25f);
                plain = Mathf.Lerp(plain, damFoot.y + behind, edge);
            }

            // The railway comes out of one hill and goes into another
            Vector3 r = new Vector3(px - rail.x, 0f, pz - rail.z);
            float across = Mathf.Abs(Vector3.Dot(r, railAcross)), along = Mathf.Abs(Vector3.Dot(r, railAlong));
            if (across < 330f && along < 130f)
            {
                float hill = Mathf.SmoothStep(0f, 1f, (across - 205f) / 38f) * Mathf.SmoothStep(0f, 1f, (330f - across) / 60f) * Mathf.SmoothStep(0f, 1f, (130f - along) / 90f) * Mathf.SmoothStep(0f, 1f, (d - 50f) / 60f);
                plain = Mathf.Lerp(plain, Mathf.Max(plain, rail.y + 58f), hill);
            }
            return plain;
        }

        void BuildPlaces()
        {
            Railway();

            for (int i = 0; i < 8; i++)
            {
                float side = i % 2 == 0 ? 1f : -1f, s = 2380f + 125f * i, size = 1f + 0.12f * (i % 3);
                Vector3 p = Beside(s, side * 92f);
                p = OnGround(p);
                Vector3 front = -Flat(track.Sample(s).forward);
                Landmark("Turbine", p, front, size, 9f);
                Life.Spin(Put("Rotor", p + (Vector3.up * 85f + front * 5.6f) * size, Quaternion.LookRotation(front), Vector3.one * size, true), Vector3.forward, 62f + 7f * (i % 3), i * 37f);
            }

            // The model's own zero is the foot of the wall
            Put("Dam", damFoot, Quaternion.LookRotation(-damOut), Vector3.one, true);
            for (int i = -2; i <= 2; i++) { Vector3 p = damFoot + damAlong * (i * 44f) - damOut * 10f; Book(p, 38f); Solid(p, 24f); if (Read(near, p) < 60f) Missing += " Dam"; }
            Sight(4560f, 5060f, damFoot);
            var pool = new Soup();
            Vector3 c = damFoot - damOut * 46f + Vector3.up * 1.2f;
            pool.Quad(c - damAlong * 70f - damOut * 24f, c - damAlong * 70f + damOut * 40f, c + damAlong * 70f + damOut * 40f, c + damAlong * 70f - damOut * 24f, Vector3.up, 0f, 10f, 0f, 5f);
            pool.Quad(c + damAlong * 70f - damOut * 24f, c + damAlong * 70f + damOut * 40f, c - damAlong * 70f + damOut * 40f, c - damAlong * 70f - damOut * 24f, Vector3.up, 0f, 10f, 0f, 5f);
            Show("Pool", pool.Make("Pool"), mats.Named("PaddyWater"), false);
            for (int i = -1; i <= 1; i++) Life.Smoke(Puffs("PuffWhite", 8), null, damFoot + damAlong * (i * 34f) - damOut * 38f + Vector3.up * 2f, new Vector3(0f, 3.2f, 0f) - damOut * 3.5f, 2.6f, 2f, 7.5f);

            Sunflowers();
            Thatched();

            string[] looks = { "BalloonA", "BalloonB", "BalloonC" };
            for (int i = 0; i < 16; i++)
            {
                float s = 9130f + 46f * i, side = new[] { -70f, 58f, 8f, -135f, 105f, -24f }[i % 6], size = 0.95f + 0.2f * (i * 3 % 4);
                float high = Mathf.Abs(side) < 45f ? 52f + 8f * (i % 4) : 24f + 17f * (i * 5 % 6);
                Vector3 p = Beside(s, side);
                p.y = Mathf.Max(track.Sample(s).pos.y, Read(ground, p)) + high;
                Life.Float(Put(looks[i % 3], p, Quaternion.Euler(0f, i * 47f, 0f), Vector3.one * size, true), 2.6f, 4f, 0.45f, i * 1.3f);
            }
        }

        Transform[] Puffs(string piece, int count)
        {
            var t = new Transform[count];
            for (int i = 0; i < count; i++) t[i] = Put(piece, Vector3.zero, Quaternion.identity, Vector3.zero, false);
            return t;
        }

        void Railway()
        {
            // One wide arch over the road, and a row of narrow ones on each side
            Quaternion turn = Quaternion.LookRotation(-railAlong);
            Put("ArchBig", rail, turn, Vector3.one, true);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 foot = rail + railAcross * (side * 46f);
                Solid(foot, 4.5f);
                if (Read(near, foot) < 42f) Missing += " ArchBig";
                for (int i = 0; i < 9; i++) { Vector3 p = rail + railAcross * (side * (60f + 24f * i)); Put("ArchSmall", p, turn, Vector3.one, true); Book(p, 16f); }
            }
            Sight(860f, 1130f, rail + railAcross * 90f); Sight(860f, 1130f, rail - railAcross * 90f);
            const float Size = 1.55f;
            Vector3 a = rail - railAcross * 262f + Vector3.up * 36.3f, b = rail + railAcross * 262f + Vector3.up * 36.3f;
            Transform engine = null;
            for (int i = 0; i < 6; i++)
            {
                Transform t = Put(i == 0 ? "Loco" : "Coach", a, Quaternion.LookRotation(railAcross), Vector3.one * Size, true);
                if (i == 0) engine = t;
                Life.Ride(t, a, b, 21f, i == 0 ? 0f : (22.5f + 18.2f * (i - 1)) * Size);
            }
            Life.Smoke(Puffs("PuffWhite", 14), engine, new Vector3(0f, 6.2f, 5.1f), new Vector3(0f, 4.5f, 0f), 4.5f, 0.9f, 5.5f);
        }

        void Sunflowers()
        {
            for (float start = 6480f; start < 7160f; start += 136f)
            {
                var b = new Soup();
                foreach (float side in new[] { -1f, 1f })
                    for (float x = 38f; x < 105f; x *= 1.06f)
                        for (float s = start; s < start + 136f; s += Rnd(3f, 5.2f) * x / 42f)
                        {
                            TrackFrame f = track.Sample(s);
                            Vector3 p = f.pos + Flat(f.right) * (side * (x + Rnd(-1.2f, 1.2f)));
                            if (Read(near, p) < 37f || !InSun(ArcAt(p))) continue;
                            float w = Rnd(6.4f, 8.6f);
                            b.Stand(OnGround(p) + Vector3.down * 0.2f, (Flat(f.forward) + Flat(f.right) * Rnd(-0.6f, 0.6f)).normalized, w, w * 0.6667f);
                        }
                Show("Sunflowers", b.Make("Sunflowers"), mats.Named("Sunflower"), false);
            }
        }

        void Thatched()
        {
            int n = 0;
            foreach (float x in new[] { 70f, -70f, 112f, -112f })
                for (float s = 7950f; s < 8350f; s += 14f)
                {
                    TrackFrame f = track.Sample(s);
                    Vector3 p = f.pos + Flat(f.right) * x;
                    const float Size = 1.75f;
                    if (Read(near, p) < 62f || ByHouse(p, 45f)) continue;
                    float low = 1e9f, high = -1e9f;
                    for (int i = 0; i < 9; i++) { float y = Read(ground, p + new Vector3(i % 3 - 1, 0f, i / 3 - 1) * 14f); low = Mathf.Min(low, y); high = Mathf.Max(high, y); }
                    p.y = high + 0.3f;
                    Quaternion turn = Quaternion.LookRotation(-Flat(f.right) * Mathf.Sign(x)) * Quaternion.Euler(0f, Rnd(-24f, 24f), 0f);
                    Put("Gassho", p, turn, Vector3.one * Size, true);
                    TrackView.Box("House base", new Vector3(p.x, (low - 1f + p.y) * 0.5f, p.z), turn, new Vector3(27f, p.y - low + 1f, 39f), mats.Named("LmStone"), root);
                    houses.Add(p); Solid(p, 21f); n++;
                }
            if (n < 10) Missing += " Gassho(" + n + ")";
        }
    }
}
