using System.Collections.Generic;
using UnityEngine;

namespace HoverRacer
{
    /// The landmarks of Sakura Forest, in driving order: a bamboo wood, a pagoda, a lake with a red bridge, a yellow field, blue flower hills and a castle.
    /// All places are metres after the start line.
    public partial class ForestView
    {
        const float LakeSize = 215f, CastleHill = 9f;
        Vector3 lake, castle;
        float water;

        static bool InBamboo(float s) { return s > 1480f && s < 2230f; }
        static bool InYellow(float s) { return s > 4600f && s < 5470f; }
        static bool InBlue(float s) { return s > 6560f && s < 7800f; }
        static bool Open(float s) { return InYellow(s) || InBlue(s); }
        bool InLake(Vector3 p, float margin) { return new Vector2(p.x - lake.x, p.z - lake.z).magnitude < LakeSize + margin; }

        void FindPlaces()
        {
            // The lake lies round the hairpin and beyond it, so that it opens up at the end of the straight
            TrackFrame into = track.Sample(3690f);
            lake = into.pos - Flat(into.right) * 80f + Flat(into.forward) * 95f;
            water = 1e9f;
            for (float s = 3690f; s < 3930f; s += 20f) water = Mathf.Min(water, track.Sample(s).pos.y - 3f);
            TrackFrame f = track.Sample(8540f);
            castle = f.pos - Flat(f.right) * 155f;
        }

        protected override float Height(float road, float far, float x, float z)
        {
            float plain = base.Height(road, far, x, z);
            Vector3 p = new Vector3(x0 + x, 0f, z0 + z);
            float s = ArcAt(p), d = Mathf.Min(far, 400f);
            if (Open(s))
            {
                // Rises slowly away from the road, so that the whole field shows over the barrier
                float waves = Mathf.PerlinNoise(x / 120f + 1.7f, z / 120f + 5.3f), field = road + Mathf.SmoothStep(0f, 1f, (d - 40f) / 170f) * (InBlue(s) ? 8f + 30f * waves : 20f + 10f * waves);
                plain = Mathf.Lerp(field, plain, Mathf.SmoothStep(0f, 1f, (d - 190f) / 70f));
            }
            float hill = Mathf.SmoothStep(0f, 1f, (175f - new Vector2(p.x - castle.x, p.z - castle.z).magnitude) / 60f) * Mathf.SmoothStep(0f, 1f, (d - 45f) / 40f);
            plain = Mathf.Lerp(plain, castle.y + CastleHill, hill);
            float shore = Mathf.SmoothStep(0f, 1f, (LakeSize - new Vector2(p.x - lake.x, p.z - lake.z).magnitude) / 45f) * Mathf.SmoothStep(0f, 1f, (d - 36f) / 9f);
            return Mathf.Lerp(plain, Mathf.Min(plain, water - 5f), shore);
        }

        protected override string Cover(int j, int k)
        {
            float s = arc[k * nx + j], d = near[k * nx + j];
            if (Open(s) && d < 236f) return InBlue(s) ? "FieldBlue" : "FieldYellow";
            var c = new Vector2(x0 + j * Cell - castle.x, z0 + k * Cell - castle.z);
            return InBamboo(s) && d < 130f || c.magnitude < 180f ? "Meadow" : "Floor";
        }

        /// No cherry tree here: in the fields, the bamboo and the lake, and in front of a landmark.
        bool NoTree(Vector3 p, float room)
        {
            float s = ArcAt(p), d = Read(near, p);
            return Open(s) && d < 232f || InBamboo(s) && d < 125f || InLake(p, -12f) || InSight(p, room);
        }

        void BuildPlaces()
        {
            Bamboo();

            // Straight ahead when the road leaves the bridge
            TrackFrame crest = track.Sample(2900f);
            Vector3 tower = crest.pos + Flat(crest.forward) * 355f;
            Put("Pagoda", OnGround(tower) + Vector3.up, Quaternion.LookRotation(-Flat(crest.forward)), Vector3.one * 1.6f, true);
            Solid(tower, 18f);
            if (Read(near, tower) < 62f) Missing += " Pagoda";
            Sight(2600f, 3140f, tower);

            // The lake: one round sheet of water; the ground rises out of it
            var sheet = new Soup();
            for (int i = 0; i < 48; i++)
            {
                float a = Mathf.PI * 2f * i / 48f, b = Mathf.PI * 2f * (i + 1) / 48f;
                Vector3 c = new Vector3(lake.x, water, lake.z), pa = c + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * LakeSize, pb = c + new Vector3(Mathf.Sin(b), 0f, Mathf.Cos(b)) * LakeSize;
                sheet.Quad(c, pa, pb, c, Vector3.up);
            }
            for (int i = 0; i < sheet.v.Count; i++) sheet.uv[i] = new Vector2(sheet.v[i].x, sheet.v[i].z) / 14f;
            Show("Lake", sheet.Make("Lake"), mats.Named("PaddyWater"), false);
            TrackFrame into = track.Sample(3690f);
            Vector3 ahead = Flat(into.forward), middle = into.pos - Flat(into.right) * 80f;
            foreach (bool large in new[] { true, false })
            {
                Vector3 p = middle + ahead * (large ? 180f : 0f); p.y = water;
                Put("RedBridge", p, Quaternion.LookRotation(large ? -ahead : (Flat(into.right) - ahead).normalized), Vector3.one * (large ? 2.3f : 0.8f), true);
                if (Read(near, p) < (large ? 60f : 70f)) Missing += " RedBridge";
                Sight(3400f, 3930f, p);
            }

            Flowers(4600f, 5470f, "TuftYellow");
            Flowers(6560f, 7800f, "TuftBlue");

            Put("Castle", OnGround(castle), Quaternion.LookRotation(Flat(track.Sample(8480f).pos - castle)), Vector3.one * 1.3f, true);
            if (Read(near, castle) < 120f) Missing += " Castle";
            Sight(8180f, 8880f, castle);
        }

        /// Real stalks along the barrier that lean over the road, and walls of painted ones behind them.
        void Bamboo()
        {
            for (int part = 0; part < 5; part++)
            {
                var walls = new Soup();
                float from = 1480f + part * 150f, to = from + 150f;
                foreach (float side in new[] { -1f, 1f })
                {
                    for (float s = from; s < to; s += Rnd(7f, 10f))
                    {
                        TrackFrame f = track.Sample(s);
                        Vector3 p = f.pos + Flat(f.right) * (side * Rnd(39.5f, 42.5f));
                        if (Read(near, p) < 38.5f) continue;
                        float size = Rnd(1.45f, 1.9f);
                        Put(random.Next(2) == 0 ? "BambooA" : "BambooB", OnGround(p), Quaternion.LookRotation(-Flat(f.right) * side) * Quaternion.Euler(0f, Rnd(-25f, 25f), 0f), Vector3.one * size, true);
                        Solid(p, 3f);
                    }
                    foreach (float x in new[] { 47f, 53f, 61f, 71f, 84f, 100f })
                        for (float s = from; s < to; s += Rnd(9f, 14f))
                        {
                            TrackFrame f = track.Sample(s);
                            Vector3 p = f.pos + Flat(f.right) * (side * (x + Rnd(-3f, 3f)));
                            if (Read(near, p) < 44f) continue;
                            walls.Stand(OnGround(p) + Vector3.down * 0.6f, (Flat(f.forward) + Flat(f.right) * Rnd(-0.5f, 0.5f)).normalized, 26f, Rnd(28f, 37f));
                        }
                }
                Show("Bamboo walls", walls.Make("Bamboo walls"), mats.Named("LmBambooWall"), false);
            }
        }

        /// Flowers that stand up near the road. Further out the painted ground is enough.
        void Flowers(float from, float to, string look)
        {
            for (float start = from; start < to; start += 160f)
            {
                var b = new Soup();
                foreach (float side in new[] { -1f, 1f })
                    for (float x = 37f; x < 92f; x *= 1.055f)
                        for (float s = start; s < Mathf.Min(to, start + 160f); s += Rnd(1.6f, 3.2f) * x / 40f)
                        {
                            TrackFrame f = track.Sample(s);
                            Vector3 p = f.pos + Flat(f.right) * (side * (x + Rnd(-1f, 1f)));
                            if (Read(near, p) < 36f || !Open(ArcAt(p))) continue;
                            float w = Rnd(2.8f, 4.2f);
                            b.Stand(OnGround(p) + Vector3.down * 0.1f, (Flat(f.forward) + Flat(f.right) * Rnd(-0.6f, 0.6f)).normalized, w, w * 0.5f);
                        }
                Show("Flowers", b.Make("Flowers"), mats.Named(look), false);
            }
        }
    }
}
