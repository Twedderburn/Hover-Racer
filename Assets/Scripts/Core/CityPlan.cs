using System.Collections.Generic;
using UnityEngine;

namespace HoverRacer
{
    public struct Placement
    {
        public string piece;      // object name inside Kit.fbx
        public Vector3 pos, forward, up, scale;
    }

    /// Decides where every building, sign and lamp goes. The same seed always gives the same city.
    /// Nothing may enter the space around the track.
    public class CityPlan
    {
        public const float GroundY = -1.7f;

        struct Kind
        {
            public string name; public float halfWidth, halfDepth, height; public int weight;
            public Kind(string n, float w, float d, float h, int k) { name = n; halfWidth = w; halfDepth = d; height = h; weight = k; }
        }

        struct Spot { public Vector3 pos, forward; public float hw, hd; }

        static readonly Kind[] Kinds =
        {
            new Kind("B01_Office", 14.2f, 18.5f, 87f, 3), new Kind("B02_Midrise", 10.4f, 14.6f, 48f, 4),
            new Kind("B03_Apartments", 16.4f, 10.4f, 63f, 4), new Kind("B04_GlassTower", 17f, 15f, 199f, 2),
            new Kind("B05_Pencil", 4.8f, 16f, 47f, 5), new Kind("B06_Setback", 18.6f, 16.5f, 153f, 3),
            new Kind("B07_CornerDrum", 13.7f, 16.1f, 60f, 3), new Kind("B08_ScreenMall", 22.4f, 15.4f, 71f, 3),
            new Kind("B09_TwinTower", 22f, 14f, 205f, 2), new Kind("B10_TwistTower", 20.6f, 20.6f, 239f, 1)
        };

        public readonly List<Placement> items = new List<Placement>();
        public int Buildings { get; private set; }

        readonly Track track;
        readonly List<Spot> taken = new List<Spot>();
        uint seed = 20261223;

        public CityPlan(Track track)
        {
            this.track = track;
            Landmarks();
            Row(5f, 10f, 0f);
            Row(46f, 60f, 40f);
            Row(96f, 125f, 70f);
            Street();
            Skyway();
        }

        /// One big thing per place, so that you know where you are. They take their ground before the houses do.
        /// All places are metres after the start line. The moving parts are in CityLife.
        void Landmarks()
        {
            foreach (float s in new[] { 80f, 180f, 280f, 380f })
                for (int side = -1; side <= 1; side += 2)
                {
                    TrackFrame f = track.Sample(s);
                    Add("ScreenTower", Keep(s, side * 62f, 0f, 19f, 17f), Level(f.right) * -side, Vector3.up);
                }

            TrackFrame gate = track.Sample(1340f);
            Add("NeonGate", gate.pos, gate.forward * -1f, gate.up);
            Keep(1340f, 44f, 0f, 5f, 5f); Keep(1340f, -44f, 0f, 5f, 5f);

            Add("LatticeTower", Keep(2380f, 119f, 6f, 50f, 50f), Level(track.Sample(2380f).forward), Vector3.up);

            Keep(3510f, -105f, 0f, 130f, 62f); // open ground, so that the wheel shows from far away
            Vector3 hub = Keep(3650f, -112f, 0f, 14f, 70f); hub.y += 80f;
            Vector3 back = Level(track.Sample(3650f).forward) * -1f;
            Add("Wheel", hub, back, Vector3.up); Add("WheelStand", hub, back, Vector3.up);

            for (int side = -1; side <= 1; side += 2) Keep(4880f, side * 73f, 0f, 290f, 34f); // open water, as it were, beside the bridge
            foreach (float s in new[] { 4740f, 5020f }) { TrackFrame f = track.Sample(s); Add("SpanTower", f.pos, f.forward * -1f, f.up); }

            Keep(7900f, -165f, 0f, 14f, 124f); Keep(7900f, 135f, 0f, 14f, 94f); // the overhead train
        }

        static Vector3 Level(Vector3 v) { v.y = 0f; return v.normalized; }

        /// Books ground beside the road. halfAlong runs with the road, halfAcross away from it.
        Vector3 Keep(float s, float side, float ahead, float halfAlong, float halfAcross)
        {
            TrackFrame f = track.Sample(s);
            Vector3 across = Level(f.right), p = f.pos + across * side + Level(f.forward) * ahead;
            p.y = GroundY;
            taken.Add(new Spot { pos = p, forward = across, hw = halfAlong, hd = halfAcross });
            return p;
        }

        float Rnd() { seed = seed * 1664525u + 1013904223u; return (seed >> 8) / 16777216f; }

        /// One line of buildings on both sides of the lap, set back by gapMin..gapMax metres.
        void Row(float gapMin, float gapMax, float extraHeight)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                float s = 0f;
                while (s < track.Length)
                {
                    TrackFrame f = track.Sample(s);
                    if (Mathf.Abs(f.forward.y) > 0.6f || f.up.y < -0.1f) { s += 12f; continue; }
                    Vector3 along = new Vector3(f.forward.x, 0f, f.forward.z).normalized;
                    Vector3 outward = Vector3.Cross(Vector3.up, along) * side;
                    // Keep the scramble crossing open
                    bool plaza = (s < 48f || s > track.Length - 48f) && gapMin < 40f;
                    float need = f.pos.y + 12f + extraHeight * Rnd();
                    bool placed = false;
                    for (int attempt = 0; attempt < 7 && !placed; attempt++)
                    {
                        Kind k = Pick(need);
                        float gap = gapMin + (gapMax - gapMin) * Rnd() + (plaza ? 34f : 0f);
                        Vector3 p = f.pos + along * k.halfWidth + outward * (Track.HalfWidth + 6f + gap + k.halfDepth);
                        p.y = GroundY;
                        var spot = new Spot { pos = p, forward = outward * -1f, hw = k.halfWidth, hd = k.halfDepth };
                        if (HitsBuilding(spot) || HitsTrack(spot, k.height)) continue;
                        taken.Add(spot);
                        items.Add(new Placement { piece = k.name, pos = p, forward = spot.forward, up = Vector3.up, scale = One });
                        Buildings++;
                        s += k.halfWidth * 2f + 2f + 5f * Rnd();
                        placed = true;
                    }
                    if (!placed) s += 9f;
                }
            }
        }

        static Vector3 One { get { return new Vector3(1f, 1f, 1f); } }

        Kind Pick(float need)
        {
            // Mostly tall enough to rise past the road, with a few low roofs to fly over
            bool any = Rnd() < 0.2f;
            int total = 0;
            for (int i = 0; i < Kinds.Length; i++) if (any || Kinds[i].height >= need) total += Kinds[i].weight;
            int r = Mathf.FloorToInt(Rnd() * total);
            for (int i = 0; i < Kinds.Length; i++)
            {
                if (!any && Kinds[i].height < need) continue;
                r -= Kinds[i].weight;
                if (r < 0) return Kinds[i];
            }
            return Kinds[Kinds.Length - 1];
        }

        bool HitsTrack(Spot b, float height)
        {
            Vector3 across = Vector3.Cross(Vector3.up, b.forward);
            for (int i = 0; i < track.Count; i += 3)
            {
                TrackFrame q = track.Raw(i);
                if (GroundY + height < q.pos.y - 26f) continue; // the road passes well above this roof
                Vector3 d = q.pos - b.pos; d.y = 0f;
                float dx = Mathf.Max(0f, Mathf.Abs(Vector3.Dot(d, across)) - b.hw);
                float dz = Mathf.Max(0f, Mathf.Abs(Vector3.Dot(d, b.forward)) - b.hd);
                float flat = Mathf.Sqrt(q.right.x * q.right.x + q.right.z * q.right.z);
                float lean = Mathf.Sqrt(q.up.x * q.up.x + q.up.z * q.up.z);
                float clear = Track.HalfWidth * flat + 15f * lean + 5f;
                if (dx * dx + dz * dz < clear * clear) return true;
            }
            return false;
        }

        bool HitsBuilding(Spot a)
        {
            for (int i = 0; i < taken.Count; i++)
            {
                Spot b = taken[i];
                Vector3 d = b.pos - a.pos;
                float reach = a.hw + a.hd + b.hw + b.hd;
                if (d.x * d.x + d.z * d.z > reach * reach) continue;
                if (!Apart(a, b, d) && !Apart(b, a, d)) return true;
            }
            return false;
        }

        /// Separating axis test on the two sides of a.
        static bool Apart(Spot a, Spot b, Vector3 d)
        {
            Vector3 ax = Vector3.Cross(Vector3.up, a.forward), bx = Vector3.Cross(Vector3.up, b.forward);
            float w = a.hw + b.hw * Mathf.Abs(Vector3.Dot(bx, ax)) + b.hd * Mathf.Abs(Vector3.Dot(b.forward, ax));
            float z = a.hd + b.hw * Mathf.Abs(Vector3.Dot(bx, a.forward)) + b.hd * Mathf.Abs(Vector3.Dot(b.forward, a.forward));
            return Mathf.Abs(Vector3.Dot(d, ax)) > w + 0.5f || Mathf.Abs(Vector3.Dot(d, a.forward)) > z + 0.5f;
        }

        /// Pieces that belong to the road: gates, corner arrows, lamps and signs.
        void Street()
        {
            for (float s = 0f; s < track.Length - 100f; s += 290f)
            {
                if (s > 7700f && s < 7900f) continue; // it would hide the overhead train
                TrackFrame f = track.Sample(s);
                Add("P_Gate", f.pos, f.forward * -1f, f.up, new Vector3(1.9f, 1.25f, 1.25f));
            }
            for (float s = 20f; s < track.Length; s += 34f)
            {
                TrackFrame f = track.Sample(s);
                if (Mathf.Abs(f.curve) > 0.0032f)
                {
                    // On the outside of the bend, facing the driver
                    float side = f.curve > 0f ? -1f : 1f;
                    Vector3 mirror = f.curve > 0f ? One : new Vector3(-1f, 1f, 1f);
                    Add("P_Arrow", f.pos + f.right * (side * (Track.HalfWidth + 3.2f)), f.forward * -1f, f.up, mirror);
                }
            }
            for (float s = 60f; s < track.Length; s += 58f)
            {
                TrackFrame f = track.Sample(s);
                if (f.up.y < 0.8f) continue;
                float side = Mathf.FloorToInt(s / 58f) % 2 == 0 ? 1f : -1f;
                // The lamp arm points along local +Z, so aim it across the road
                Add("P_Lamp", f.pos + f.right * (side * (Track.HalfWidth + 2.4f)), f.right * -side, f.up);
            }
            int n = 0;
            for (float s = 105f; s < track.Length; s += 145f, n++)
            {
                TrackFrame f = track.Sample(s);
                if (f.up.y < 0.8f || Mathf.Abs(f.curve) > 0.0032f) continue;
                float side = n % 2 == 0 ? -1f : 1f;
                if (n % 3 == 0) Add("P_Billboard", f.pos + f.right * (side * (Track.HalfWidth + 7.2f)), f.forward * -1f, f.up, new Vector3(0.6f, 0.75f, 0.6f));
                else Add("P_Blade", f.pos + f.right * (side * (Track.HalfWidth + 3.6f)), f.forward * -1f, f.up);
            }
        }

        /// Concrete columns that hold up the raised road.
        void Skyway()
        {
            for (float s = 30f; s < track.Length; s += 62f)
            {
                TrackFrame f = track.Sample(s);
                if (f.up.y < 0.9f || f.pos.y < 11f) continue;
                Vector3 along = new Vector3(f.forward.x, 0f, f.forward.z).normalized;
                Vector3 foot = f.pos; foot.y = GroundY;
                if (Crosses(f.pos)) continue;
                Add("P_PylonHead", f.pos, f.forward, f.up, new Vector3(2f, 1f, 1.4f));
                Add("P_Pylon", foot, along, Vector3.up, new Vector3(1.6f, (f.pos.y - 5f - GroundY) / 10f, 1.6f));
            }
        }

        bool Crosses(Vector3 p)
        {
            for (int i = 0; i < track.Count; i += 3)
            {
                Vector3 q = track.Raw(i).pos;
                float dx = q.x - p.x, dz = q.z - p.z;
                if (q.y < p.y - 8f && dx * dx + dz * dz < 44f * 44f) return true;
            }
            return false;
        }

        void Add(string piece, Vector3 pos, Vector3 forward, Vector3 up) { Add(piece, pos, forward, up, One); }

        void Add(string piece, Vector3 pos, Vector3 forward, Vector3 up, Vector3 scale)
        {
            items.Add(new Placement { piece = piece, pos = pos, forward = forward, up = up, scale = scale });
        }
    }
}
