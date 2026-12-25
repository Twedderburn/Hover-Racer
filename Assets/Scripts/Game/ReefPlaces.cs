using UnityEngine;

namespace HoverRacer
{
    /// The landmarks of Sunken Shrine, in driving order: a giant shrine gate, a wrecked ship, glowing jellyfish, a stepped pyramid, smoking vents and a sunken steam train.
    /// All places are metres after the start line.
    public partial class ReefView
    {
        Vector3 pyramid;

        Vector3 Beside(float s, float right, float ahead = 0f) { TrackFrame f = track.Sample(s); return f.pos + Flat(f.right) * right + Flat(f.forward) * ahead; }

        void FindPlaces() { pyramid = Beside(5800f, 152f); }

        protected override float Height(float road, float far, float x, float z)
        {
            float flat = Mathf.SmoothStep(0f, 1f, (190f - new Vector2(x0 + x - pyramid.x, z0 + z - pyramid.z).magnitude) / 70f);
            return Mathf.Lerp(base.Height(road, far, x, z), road, flat);
        }

        void BuildPlaces()
        {
            TrackFrame f = track.Sample(150f);
            gates.Add(150f);
            Put("GreatGate", f.pos, Quaternion.LookRotation(-Flat(f.forward)), Vector3.one, true);
            for (int side = -1; side <= 1; side += 2) { Vector3 p = f.pos + Flat(f.right) * (side * 45.5f); Solid(p, 5f); Book(p, 17f); }

            Vector3 ship = Beside(2690f, 82f);
            for (int i = -1; i <= 1; i++) { Vector3 p = ship + Flat(track.Sample(2690f).forward) * (i * 38f); Book(p, 26f); Solid(p, 17f); if (Read(near, p) < 52f) Missing += " Wreck"; }
            Put("Wreck", OnGround(ship), Quaternion.LookRotation(-Flat(track.Sample(2690f).right)), Vector3.one * 1.25f, true);
            Sight(2430f, 2760f, ship);

            for (int i = 0; i < 17; i++)
            {
                // Down both sides of the way in, then inside the hairpin and straight ahead behind it. The threads almost reach the sand
                Vector3 p = i < 6 ? Beside(3420f + 48f * i, (i % 2 == 0 ? -1f : 1f) * (60f + 7f * (i % 3))) : i < 13 ? Beside(3700f + 48f * (i - 6), -(62f + 30f * (i % 3))) : Beside(3790f + 45f * (i - 13), 66f + 16f * (i % 2));
                float size = 0.8f + 0.2f * (i * 5 % 4), high = 27f * size + 5f * (i * 7 % 3);
                if (Read(near, p) < 34f + 11f * size) { Missing += " Jelly"; continue; }
                p = OnGround(p) + Vector3.up * high;
                Life.Float(Put("Jelly", p, Quaternion.Euler(6f, i * 50f, 5f), Vector3.one * size, false), 3.5f, 5f, 0.8f, i * 1.9f, true);
                Book(p, 9f * size);
            }

            Landmark("Pyramid", OnGround(pyramid) + Vector3.up * 2f, -Flat(track.Sample(5800f).right), 1.2f, 88f);
            Sight(5380f, 5960f, pyramid);

            for (int i = 0; i < 8; i++)
            {
                Vector3 p = Beside(7240f + 40f * i, (i % 4 == 3 ? 1f : -1f) * (62f + 17f * (i % 3)));
                float size = 0.85f + 0.25f * (i * 3 % 4);
                if (Read(near, p) < 34f + 13f * size) { Missing += " Vent"; continue; }
                p = OnGround(p);
                Landmark("Vent", p, Quaternion.Euler(0f, i * 70f, 0f) * Vector3.forward, size, 10f * size);
                var puffs = new Transform[9];
                for (int k = 0; k < puffs.Length; k++) puffs[k] = Put("PuffDark", p, Quaternion.identity, Vector3.zero, false);
                Life.Smoke(puffs, null, p + Vector3.up * (29f * size), new Vector3(1.4f, 8f, 0.8f), 7f, 2.4f * size, 9f * size);
                Sight(7120f, 7560f, p);
            }

            Train(9150f, 64f);
        }

        /// The engine still stands on its wheels; the coaches behind it have fallen over.
        void Train(float s, float side)
        {
            for (int i = 0; i < 4; i++)
            {
                TrackFrame f = track.Sample(s - 52f * i);
                Vector3 p = f.pos + Flat(f.right) * (side + (i % 2) * 9f);
                Quaternion turn = Quaternion.LookRotation(Flat(f.forward)) * Quaternion.Euler(i == 0 ? 5f : -4f, new[] { -14f, 9f, -24f, 16f }[i], new[] { 9f, 32f, 78f, -20f }[i]);
                Transform t = Put(i == 0 ? "Loco" : "Coach", OnGround(p) + Vector3.up * (i == 2 ? 3f : -0.6f), turn, Vector3.one * 2.7f, true);
                foreach (MeshRenderer r in t.GetComponentsInChildren<MeshRenderer>())
                {
                    var m = r.sharedMaterials;
                    for (int k = 0; k < m.Length; k++) if (m[k] != mats.Named("LmWarm")) m[k] = mats.Named(k % 3 == 1 ? "LmRust" : m[k] == mats.Named("LmGlass") ? "LmWreckDark" : "LmWreck");
                    r.sharedMaterials = m;
                }
                if (Read(near, p) < 52f) Missing += " Loco";
                Book(p, 28f); Solid(p, 17f);
            }
            Sight(s - 330f, s + 20f, Beside(s - 50f, side));
        }
    }
}
