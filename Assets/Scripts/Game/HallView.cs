using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HoverRacer
{
    /// Warehouse Nine, a lap of the whole site: the main hall, the container port, the loading bays, the stacks hall and the perimeter road.
    public partial class HallView : Land
    {
        const float Roof = 64f, Door = 45f, DoorTop = 36f, Square = 3f;
        /// A little larger than life, so they can be seen at 500 km/h.
        const float People = 1.3f;

        /// A building the road runs through. It starts where the road goes in and ends where it comes out, both square to the walls.
        class Hall
        {
            public Vector3 start, along, right;
            public float length, left, wide, exit, inY, outY;
            public Vector2 Local(Vector3 p) { p -= start; return new Vector2(Vector3.Dot(p, along), Vector3.Dot(p, right)); }
            public bool Has(Vector2 q, float margin) { return q.x > margin && q.x < length - margin && q.y > margin - left && q.y < wide - margin; }
            public Vector3 At(float a, float r, float y) { Vector3 p = start + along * a + right * r; p.y = y; return p; }
        }

        readonly List<Hall> halls = new List<Hall>();
        readonly HashSet<long> taken = new HashSet<long>();
        readonly YardLife life;

        public HallView(Track track, Mats mats, Transform parent) : base(track, mats, parent, "Hall", 330f)
        {
            SunYaw = YawOf(track.Sample(4300f).forward) + 24f; // low over the open part of the lap
            Sunlight = Quaternion.Euler(SunHeight, SunYaw + 180f, 0f) * Vector3.forward;
            life = root.gameObject.AddComponent<YardLife>();
            AddHall(track.Length - 190f, 1210f, 160f, 160f);
            AddHall(6480f, 8830f, 150f, 850f);
            Shape();
            Ground();
            foreach (Hall h in halls) { Building(h); Skin(h); }
            Cranes();
            Places();
            Lanes();
            Inside();
            Port(1290f, 2560f);
            Bays(2560f, 5600f);
            FenceLine(5600f, 6440f, 50f); FenceLine(8870f, track.Length - 230f, 50f);
            for (float s = 5650f; s < track.Length - 330f; s += 260f) if (s < 6350f || s > 8950f) Convoy(s, (int)(s / 260f) % 2 * 2 - 1, 64f);
            Landmarks(1500f, 6350f); Landmarks(8950f, track.Length - 300f);
            Front(5620f, 6420f, 78f, 125f); Front(8890f, track.Length - 250f, 78f, 125f);
            Front(1300f, 2560f, 118f, 150f); Front(2560f, 5600f, 82f, 135f);
            Perimeter(5600f, 6440f);
            Perimeter(8870f, track.Length - 230f);
            Crew();
            Far();
            ShowBase();
            Lamps();
            Shine();
            Finish();
        }

        /// The floor beside the road is a loading platform, so people and pallets show above the barrier.
        protected override float Height(float road, float far, float x, float z) { return road + 2f; }
        protected override float Verge(float d) { return Mathf.Lerp(-1.2f, 0.8f, (d - 34f) / 7f); }
        protected override string Cover(int j, int k) { return In(new Vector3(x0 + (j + 0.5f) * Cell, 0f, z0 + (k + 0.5f) * Cell), 0f) ? "HallFloor" : Yard(j, k); }
        /// Tarmac by the road, slabs of concrete here and there, bare earth between the far buildings.
        string Yard(int j, int k)
        {
            float d = near[k * nx + j], n = Mathf.PerlinNoise(j / 9f + 3.7f, k / 9f + 8.1f);
            if (d > 105f + 60f * n) return "BaseEarth";
            return d > 52f && n > 0.52f ? "BaseConcrete" : "Asphalt";
        }

        // ---- Where things may stand

        void AddHall(float from, float to, float left, float right)
        {
            TrackFrame a = track.Sample(from), b = track.Sample(to);
            var h = new Hall { start = a.pos, along = Flat(a.forward), right = Flat(a.right), left = left, wide = right, inY = a.pos.y, outY = b.pos.y };
            Vector2 q = h.Local(b.pos);
            h.length = q.x; h.exit = q.y;
            halls.Add(h);
        }

        /// Under a roof, and at least this far from the walls.
        bool In(Vector3 p, float margin)
        {
            foreach (Hall h in halls) if (h.Has(h.Local(p), margin)) return true;
            return false;
        }

        static long Key(Vector3 p) { return ((long)Mathf.FloorToInt(p.x / Square) << 32) ^ (uint)Mathf.FloorToInt(p.z / Square); }

        /// Books a rectangle of floor. False when it is too close to the road, in a wall, or already in use.
        bool Claim(Vector3 p, Vector3 along, float halfLong, float halfWide, bool indoors, float clear = 35.5f)
        {
            Vector3 side = new Vector3(along.z, 0f, -along.x);
            var cells = new List<long>();
            int na = Mathf.Max(1, Mathf.CeilToInt(halfLong * 2f / 2.5f)), nb = Mathf.Max(1, Mathf.CeilToInt(halfWide * 2f / 2.5f));
            for (int i = 0; i <= na; i++)
                for (int k = 0; k <= nb; k++)
                {
                    Vector3 q = p + along * (halfLong * (2f * i / na - 1f)) + side * (halfWide * (2f * k / nb - 1f));
                    if (Read(near, q) < clear) return false;
                    if (indoors ? !In(q, 2f) : In(q, -3f)) return false;
                    long key = Key(q);
                    if (taken.Contains(key)) return false;
                    cells.Add(key);
                }
            foreach (long c in cells) taken.Add(c);
            return true;
        }

        /// Puts a piece down if there is room, and tells the self-check about it.
        Transform Place(string piece, Vector3 p, Vector3 facing, float halfLong, float halfWide, bool indoors, bool shadow = false)
        {
            if (!Claim(p, facing, halfLong, halfWide, indoors)) return null;
            Transform t = Put(piece, OnGround(p), Quaternion.LookRotation(facing), Vector3.one, shadow);
            for (int e = -1; e <= 1; e++) Solid(p + facing * (halfLong * 0.8f * e), halfWide);
            return t;
        }

        // ---- People and traffic


        /// A worker who stays in one place: lifting boxes, waving a truck in, or checking a list.
        void Worker(string job, Vector3 p, Vector3 facing)
        {
            if (Read(near, p) < 35f) return;
            string first = job == "Note" ? "Note" + random.Next(2) : job + "0";
            Transform t = Put(first, OnGround(p), Quaternion.LookRotation(facing), Vector3.one * People, false);
            if (job != "Note") life.Act(t, Frames(job, 6), job == "Lift" ? 5f : 7f, true, Rnd(0f, 10f));
        }

        Mesh[] Frames(string job, int count) { var m = new Mesh[count]; for (int i = 0; i < count; i++) m[i] = MeshOf(job + i); return m; }

        /// A closed way along the road: out in one lane, back in the other.
        List<Vector3> Circuit(float from, float to, float side, float inner, float outer)
        {
            var p = new List<Vector3>();
            for (float s = from; s <= to; s += 6f) p.Add(Beside(s, side * inner));
            for (float s = to; s >= from; s -= 6f) p.Add(Beside(s, side * outer));
            return p;
        }

        Vector3 Beside(float s, float x) { TrackFrame f = track.Sample(Mathf.Repeat(s, track.Length)); return OnGround(f.pos + Flat(f.right) * x); }

        bool Clear(float from, float to, float side, float inner, float outer, bool indoors)
        {
            for (float s = from; s <= to; s += 6f)
                foreach (float x in new[] { inner - 1.5f, outer + 1.5f })
                {
                    Vector3 p = Beside(s, side * x);
                    if (Read(near, p) < 34.8f || taken.Contains(Key(p)) || (indoors ? !In(p, 3f) : In(p, -4f))) return false;
                }
            return true;
        }

        /// Vehicles that go round and round beside the road. Books the floor they need.
        bool Traffic(string piece, float from, float to, float side, float inner, float outer, int count, float speed, bool indoors)
        {
            if (!Clear(from, to, side, inner, outer, indoors)) return false;
            for (float s = from - 4f; s <= to + 4f; s += 2f)
                for (float x = inner - 2f; x <= outer + 2f; x += 2f) taken.Add(Key(Beside(s, side * x)));
            List<Vector3> way = Circuit(from, to, side, inner, outer);
            for (int i = 0; i < count; i++) life.Drive(Put(piece, way[0], Quaternion.identity, Vector3.one, false), way, speed * Rnd(0.9f, 1.1f), (i + Rnd(0f, 0.4f)) / count, true);
            return true;
        }

        /// People on foot, going back and forth on a short beat.
        void Walkers(string job, float from, float to, float x, int count)
        {
            List<Vector3> way = Circuit(from, to, Mathf.Sign(x), Mathf.Abs(x), Mathf.Abs(x) + 1.4f);
            foreach (Vector3 p in way) if (Read(near, p) < 34.8f) return;
            for (int i = 0; i < count; i++)
            {
                Transform t = Put(job + "0", way[0], Quaternion.identity, Vector3.one * People, false);
                float at = (i + Rnd(0f, 0.7f)) / count;
                life.Act(t, Frames(job, 8), job == "Push" ? 7f : 9f, false, Rnd(0f, 8f));
                life.Drive(t, way, job == "Push" ? 1.1f : 1.45f, at, true);
                if (job != "Push") continue;
                Transform load = Put("Pallet", way[0], Quaternion.identity, Vector3.one, false);
                load.SetParent(t, false); load.localPosition = new Vector3(0f, 0f, 1.75f); load.localRotation = Quaternion.identity;
            }
        }

        /// People close to the barrier along the whole lap: some work, some wave the race on.
        void Crew()
        {
            for (float s = 6f; s < track.Length - 10f; s += Rnd(9f, 22f))
            {
                float side = random.Next(2) * 2 - 1;
                if (random.NextDouble() > (In(track.Sample(s).pos, 5f) ? 0.8 : 0.5)) continue;
                Vector3 p = Beside(s, side * Rnd(36.6f, 38.2f)), road = -Flat(track.Sample(s).right) * side;
                if (In(p, -4f) != In(p, 3f) || taken.Contains(Key(p))) continue;
                double what = random.NextDouble();
                if (what < 0.35) Worker("Wave", p, road);
                else if (what < 0.65) Worker("Note", p, Quaternion.Euler(0f, Rnd(-70f, 70f), 0f) * road);
                else Worker("Lift", p, Quaternion.Euler(0f, Rnd(-110f, 110f), 0f) * -road);
            }
        }

        // ---- Over the road

        /// Gantry cranes on the straights, each with a trolley that carries a container from side to side.
        void Cranes()
        {
            for (float s = 170f; s < track.Length - 60f; s += 10f)
            {
                TrackFrame f = track.Sample(s);
                bool inside = In(f.pos, 20f), port = s > 1290f && s < 2560f;
                if (!inside && In(f.pos, -25f)) continue; // not in a doorway
                if (gates.Count > 0 && s - gates[gates.Count - 1] < (inside ? 330f : port ? 150f : 620f)) continue;
                if (Mathf.Abs(f.curve) > 0.0008f || Mathf.Abs(track.Sample(s + 12f).curve) > 0.0008f || Mathf.Abs(f.right.y) > 0.03f) continue;
                gates.Add(s);
                Vector3 across = Flat(f.right), along = Flat(f.forward);
                Put(inside ? "Gantry" : "YardCrane", f.pos, Quaternion.LookRotation(along), Vector3.one, true);
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 foot = f.pos + across * (side * (inside ? 38.5f : 40f));
                    Solid(foot, 1.5f);
                    for (float a = -12f; a <= 12f; a += 1.5f) for (float b = -2f; b <= 2f; b += 1f) taken.Add(Key(foot + along * a + across * b));
                }
                Transform trolley = Put("Trolley", f.pos, Quaternion.LookRotation(along), Vector3.one, false);
                life.Slide(trolley, f.pos + Vector3.up * (inside ? 36.4f : 30.4f), across, 27f, Rnd(3f, 5f), Rnd(0f, 60f));
            }
        }

        // ---- Under the roofs

        /// Goes along the road in blocks of five shelves. Every block gets its own arrangement, so no two in a row look alike.
        void Inside()
        {
            int[][] plans = { new[] { 1, 2, 4, 3, 1, 0, 2, 3 }, new[] { 3, 0, 1, 2, 4, 1, 3, 2 } };
            float[] behind = { 43f, 90f, 62f, 98f, 55f };
            var depth = new Dictionary<int, float>();
            int block = 0;
            for (float s = 0f; s < track.Length - 20f; s += 126f, block++)
                for (int k = 0; k < 2; k++)
                {
                    if (!In(track.Sample(s + 63f).pos, 5f)) continue;
                    float side = k * 2 - 1;
                    int plan = plans[k][block % 8];
                    depth[block * 2 + k] = behind[plan];
                    if (plan == 0) { Shelves(s, side, 43f, true); }
                    else if (plan == 1) DeepBay(s, side);
                    else if (plan == 2) Conveyors(s, side);
                    else if (plan == 3) Staging(s, side);
                    else { Low(s, side, 42f); Shelves(s, side, 52f, false); }
                }
            // The back of the halls: more shelves wherever there is still floor, each row at its own depth
            foreach (float row in new[] { 74f, 96f, 122f, 150f, 178f })
                for (float s = 13f; s < track.Length - 12f; s += 25.2f)
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float open;
                        if (depth.TryGetValue((int)(s / 126f) * 2 + (side + 1) / 2, out open) && row < open + 7f) continue;
                        if (random.NextDouble() < 0.86) Shelf(s, side * (row + 5f * Mathf.PerlinNoise(s / 170f, row)), true);
                    }
        }

        void Shelf(float s, float x, bool tall)
        {
            TrackFrame f = track.Sample(s);
            Vector3 along = Flat(f.forward) * (random.Next(2) == 0 ? 1f : -1f);
            Place(tall ? "Rack" + "ABC"[random.Next(3)] : "RackLow", f.pos + Flat(f.right) * x, along, 12.4f, tall ? 3f : 1.4f, true);
        }

        void Shelves(float s, float side, float x, bool gaps)
        {
            for (int i = 0; i < 5; i++)
            {
                float at = s + 12.6f + i * 25.2f;
                if (gaps && random.NextDouble() < 0.15) { Worker(random.Next(2) == 0 ? "Lift" : "Note", Beside(at, side * 41f), Flat(track.Sample(at).right) * side); continue; }
                Shelf(at, side * (x + 0.6f), true);
            }
        }

        void Low(float s, float side, float x) { for (int i = 0; i < 5; i++) if (random.NextDouble() < 0.8) Shelf(s + 12.6f + i * 25.2f, side * x, false); }

        /// Shelves set far back, with forklifts at work on the open floor in front.
        void DeepBay(float s, float side)
        {
            Traffic("Forklift", s + 14f, s + 112f, side, 39.5f, 46f, 3, 5.5f, true);
            Shelves(s, side, 86f, false);
            Low(s, side, 66f);
            for (int i = 0; i < 12; i++) Place("Pallet", Beside(s + Rnd(8f, 118f), side * Rnd(51f, 59f)), Flat(track.Sample(s + 60f).forward), 1.4f, 1f, true);
            Walkers("Push", s + 30f, s + 95f, side * 49f, 2);
            Worker("Note", Beside(s + 40f, side * 50.5f), -Flat(track.Sample(s + 40f).right) * side);
        }

        /// Two conveyor belts with parcels running along them and people loading.
        void Conveyors(float s, float side)
        {
            Vector3 along = Flat(track.Sample(s + 60f).forward), to = Flat(track.Sample(s + 60f).right) * side;
            for (int lane = 0; lane < 2; lane++)
            {
                float x = 40f + lane * 8f; int first = -1, last = -1;
                for (int i = 0; i < 5; i++)
                    if (Place("Belt", Beside(s + 12.6f + i * 25.2f, side * x), along, 11.8f, 1f, true) != null) { if (first < 0) first = i; last = i; }
                    else if (first >= 0) break;
                if (first < 0) continue;
                var way = new List<Vector3>();
                for (float a = first * 25.2f + 1f; a <= last * 25.2f + 24.2f; a += 6f) way.Add(Beside(s + a, side * x) + Vector3.up * 1.2f);
                if (way.Count < 2) continue;
                if (lane == 1) way.Reverse();
                int count = (last - first + 1) * 5;
                for (int i = 0; i < count; i++) life.Drive(Put("Parcel" + random.Next(4), way[0], Quaternion.identity, Vector3.one, false), way, 2.6f, (i + Rnd(0f, 0.5f)) / count, false);
                for (int i = 0; i < 4; i++) Worker("Lift", Beside(s + first * 25.2f + 8f + i * 27f, side * (x + 1.9f)), -to);
            }
            Walkers("Carry", s + 20f, s + 105f, side * 52.5f, 3);
            Shelves(s, side, 60f, false);
        }

        /// Pallets in rows on the floor, an office on legs behind them, tall shelves far back.
        void Staging(float s, float side)
        {
            Vector3 along = Flat(track.Sample(s + 60f).forward), to = Flat(track.Sample(s + 60f).right) * side;
            for (int i = 0; i < 15; i++)
                for (int k = 0; k < 3; k++)
                    if (random.NextDouble() < 0.72) Place("Pallet", Beside(s + 8f + i * 7.8f, side * (38.5f + k * 4.2f)), along, 1.4f, 1f, true);
            Walkers("Push", s + 20f, s + 110f, side * 51f, 2);
            Walkers("WalkB", s + 10f, s + 80f, side * 53.5f, 2);
            for (int i = 0; i < 2; i++)
            {
                Vector3 p = Beside(s + 32f + i * 62f, side * 64f);
                if (!Claim(p, along, 12.4f, 4f, true)) continue;
                Put("Office", p + to * 3.5f, Quaternion.LookRotation(along * side), Vector3.one, false);
                Worker("Note", p - to * 5f, -to);
            }
            Shelves(s, side, 94f, false);
        }

        // ---- Outside

        static readonly string[] Stacks = { "StackA", "StackB", "StackC", "StackD" };
        static readonly float[] StackWide = { 4.2f, 4.2f, 2.9f, 5.5f };

        void Stack(float s, float x)
        {
            TrackFrame f = track.Sample(s);
            int k = random.Next(4);
            Place(Stacks[k], f.pos + Flat(f.right) * x, Flat(f.forward), 6.4f, StackWide[k], false, true);
        }

        void Truck(Vector3 p, Vector3 facing) { Place(random.Next(4) == 0 ? "Van" : "Truck", p, facing, 8.4f, 2.2f, false, true); }

        /// Containers in rows at changing depths, cranes that reach over the road, stackers and trucks between them.
        void Port(float from, float to)
        {
            for (float s = from + 60f; s < to; s += 230f)
                foreach (float side in new[] { -1f, 1f })
                {
                    TrackFrame f = track.Sample(s);
                    Vector3 p = f.pos + Flat(f.right) * (side * 58f);
                    if (!Claim(p, Flat(f.right), 15f, 13f, false)) continue;
                    Put("PortCrane", OnGround(p), Quaternion.LookRotation(-Flat(f.right) * side), Vector3.one, true);
                    foreach (float a in new[] { -13f, 13f }) foreach (float b in new[] { -11f, 11f }) Solid(p + Flat(f.right) * a + Flat(f.forward) * b, 1.5f);
                    break;
                }
            Loops(from, to, "Stacker", 2, 5f, 41f, 52f);
            Loops(from, to, "Truck", 3, 11f, 39.5f, 47f);
            for (float s = from; s < to; s += 13.4f)
                foreach (float side in new[] { -1f, 1f })
                {
                    float wave = Mathf.PerlinNoise(s / 60f, side * 5f + 9f);
                    if (wave < 0.72f) for (int row = 0; row < 5; row++) Stack(s, side * (44f + 16f * wave + row * 13.5f));
                    else if (random.Next(2) == 0) Worker(random.Next(2) == 0 ? "Wave" : "Note", Beside(s, side * 38f), -Flat(track.Sample(s).right) * side);
                }
            Masts(from, to, 62f);
        }

        /// Traffic loops wherever a straight has room for one.
        void Loops(float from, float to, string piece, int count, float speed, float inner, float outer)
        {
            float side = random.Next(2) * 2 - 1;
            for (float s = from; s < to - 130f; s += 40f)
                if (Traffic(piece, s, s + 125f, side, inner, outer, count, speed, false)) { s += 180f; side = -side; }
        }

        /// Dock buildings with trucks backed up to the doors, vans and people between them.
        void Bays(float from, float to)
        {
            Loops(from, to, "Truck", 2, 10f, 39.5f, 45.5f);
            Loops(from, to, "Forklift", 3, 5.5f, 39f, 43f);
            for (float s = from; s < to; s += 24.2f)
                foreach (float side in new[] { -1f, 1f })
                {
                    if (Mathf.PerlinNoise(s / 210f + 3f, side * 4f + 8f) < 0.36f) { if (random.Next(2) == 0) Stack(s, side * Rnd(50f, 80f)); continue; }
                    TrackFrame f = track.Sample(s);
                    Vector3 along = Flat(f.forward), to2 = Flat(f.right) * side, front = f.pos + to2 * 72f;
                    if (!Claim(front + to2 * 13f, along, 11.9f, 11.5f, false)) continue;
                    // The dock faces its own left, so it is turned to look at the road
                    Put("Dock", OnGround(front), Quaternion.LookRotation(along * side), Vector3.one, true);
                    Plot q = On(front + to2 * 13f, -to2);
                    float high = 14f + 4f * random.Next(3);
                    Block(q, -12f, 12f, -4f, 13f, -12f, 12f, "BaseConcrete", "BaseConcrete");
                    Block(q, -12.2f, 12.2f, 13f, high + 1f, -12.2f, 12.2f, Rib(), "BaseConcrete");
                    if (high > 17f) for (int i = -1; i <= 1; i++) Part(q.P(i * 7.6f, 13.6f, 12.2f), q.z, 7f, 2.4f, 6);
                    foreach (float x in new[] { -1f, 1f }) Part(q.P(x * 12f, 5f, 0f), q.x * x, 6f, 6f, Numbers[random.Next(3)]);
                    RoofGear(q, 12f, 12f, high + 1f);
                    for (int i = -1; i <= 1; i++)
                    {
                        Vector3 bay = front - to2 * 10.5f + along * (8f * i);
                        if (random.NextDouble() < 0.6) Place(random.Next(5) == 0 ? "Van" : "Truck", bay, -to2, 8.4f, 2.1f, false, true);
                        else if (random.NextDouble() < 0.5) Worker(random.Next(2) == 0 ? "Lift" : "Wave", front - to2 * 4f + along * (8f * i), -to2);
                    }
                    if (random.Next(3) == 0) Walkers(random.Next(2) == 0 ? "Carry" : "WalkA", s - 20f, s + 25f, side * 49.5f, 1);
                    if (random.Next(3) == 0) for (int i = 0; i < 4; i++) Place("Cone", f.pos + to2 * 37.2f + along * (i * 3f - 5f), along, 0.3f, 0.3f, false);
                }
            Masts(from, to, 56f);
        }

        /// Fence on both sides, parked trucks, offices and single containers behind it.
        void Perimeter(float from, float to)
        {
            Loops(from, to, "Truck", 3, 13f, 39.5f, 45.5f);
            for (float s = from; s < to; s += 12f)
                foreach (float side in new[] { -1f, 1f })
                {
                    TrackFrame f = track.Sample(s);
                    Vector3 along = Flat(f.forward), to2 = Flat(f.right) * side;
                    Place("Fence", f.pos + to2 * 50f, along, 5.8f, 0.4f, false);
                    if (random.NextDouble() < 0.5) Truck(f.pos + to2 * Rnd(62f, 66f), Vector3.Slerp(along, to2, 0.45f).normalized);
                    if (random.NextDouble() < 0.4) Stack(s, side * Rnd(84f, 120f));
                }
            Masts(from, to, 54f);
        }

        /// Flood-light masts.
        void Masts(float from, float to, float x)
        {
            float side = 1f;
            for (float s = from + 15f; s < to; s += 55f, side = -side)
                for (float extra = 0f; extra < 13f; extra += 4f)
                    if (Place("Flood", Beside(s, side * (x + extra)), Flat(track.Sample(s).forward), 0.6f, 0.6f, false) != null) break;
        }

        // ---- The buildings and the light

        void Building(Hall h)
        {
            const float Low = -20f;
            Quaternion turn = Quaternion.LookRotation(h.along);
            Material wall = mats.Named("HallWall"), beam = mats.Named("HallBeam"), band = mats.Named("SteelTeal"), hazard = mats.Named("Hazard"), lamp = mats.Named("HallLamp");
            float wide = h.left + h.wide, mid = (h.wide - h.left) * 0.5f, half = h.length * 0.5f;
            TrackView.Box("Roof", h.At(half, mid, Roof + 1f), turn, new Vector3(wide + 4f, 2f, h.length + 4f), wall, root);
            foreach (float r in new[] { -h.left, h.wide })
            {
                TrackView.Box("Wall", h.At(half, r, (Roof + Low) * 0.5f), turn, new Vector3(2f, Roof - Low, h.length), wall, root);
                TrackView.Box("Band", h.At(half, r, Roof - 9f), turn, new Vector3(2.6f, 7f, h.length + 1f), band, root);
            }
            for (int end = 0; end < 2; end++) // the two walls with the doors
            {
                float a = end * h.length, door = end == 0 ? 0f : h.exit, y = (end == 0 ? h.inY : h.outY) + DoorTop;
                Piece(h, a, -h.left, door - Door, Low, Roof, wall, turn);
                Piece(h, a, door + Door, h.wide, Low, Roof, wall, turn);
                Piece(h, a, door - Door, door + Door, y, Roof, wall, turn);
                TrackView.Box("Band", h.At(a, mid, Roof - 9f), turn, new Vector3(wide + 1f, 7f, 2.6f), band, root);
                TrackView.Box("Door lintel", h.At(a, door, y), turn, new Vector3(Door * 2f + 3f, 2.4f, 4f), hazard, root);
                TrackView.Box("Door light", h.At(a, door, y - 1.6f), turn, new Vector3(Door * 2f - 6f, 0.7f, 1f), lamp, root);
                foreach (float r in new[] { -Door, Door }) TrackView.Box("Door post", h.At(a, door + r, y * 0.5f - 5f), turn, new Vector3(2.4f, y + 12f, 4f), hazard, root);
            }
            for (float r = 24f - h.left; r < h.wide; r += 48f) TrackView.Box("Roof beam", h.At(half, r, Roof - 2.5f), turn, new Vector3(1.4f, 5f, h.length), beam, root);
            for (float a = 24f; a < h.length; a += 48f) TrackView.Box("Roof beam", h.At(a, mid, Roof - 6f), turn, new Vector3(wide, 2f, 1f), beam, root);
        }

        void Piece(Hall h, float a, float r0, float r1, float y0, float y1, Material m, Quaternion turn)
        {
            if (r1 - r0 < 0.5f) return;
            TrackView.Box("Wall", h.At(a, (r0 + r1) * 0.5f, (y0 + y1) * 0.5f), turn, new Vector3(r1 - r0, y1 - y0, 2f), m, root);
        }

        /// Painted lines beside the road: yellow under the roofs, white outside.
        void Lanes()
        {
            for (float from = 0f; from < track.Length; from += 240f)
            {
                var yellow = new Soup(); var white = new Soup();
                for (float s = from; s < Mathf.Min(from + 240f, track.Length - 6f); s += 6f)
                    foreach (float x in new[] { -48.5f, -36.6f, 36.6f, 48.5f })
                    {
                        Vector3 a = Beside(s, x), b = Beside(s + 5.4f, x), r = Flat(track.Sample(s).right) * 0.14f, up = Vector3.up * 0.14f;
                        if (Read(near, a) < 36f || Read(near, b) < 36f) continue;
                        bool inside = In(a, 0f);
                        if (!inside && Mathf.Abs(x) > 40f && (int)(s / 6f) % 2 == 0) continue;
                        (inside ? yellow : white).Quad(a - r + up, b - r + up, b + r + up, a + r + up, Vector3.up);
                    }
                if (yellow.v.Count > 0) Show("Lines", yellow.Make("Lines"), mats.Named("CraneYellow"), false);
                if (white.v.Count > 0) Show("Lines", white.Make("Lines"), mats.Named("LineWhite"), false);
            }
        }

        /// Four rows of tubes under the roofs, following the road. The road mirrors them.
        void Lamps()
        {
            float[] rows = { -36f, -12f, 12f, 36f };
            for (int from = 0; from * NightLook.LampGap < track.Length - 1f; from += 8)
            {
                var b = new Soup();
                for (int i = from * 2; i < (from + 8) * 2; i++)
                {
                    float s = i * NightLook.LampGap * 0.5f + 2f;
                    if (s > track.Length - 10f) break;
                    TrackFrame f = track.Sample(s);
                    Vector3 r = Flat(f.right), a = Flat(f.forward) * 6.5f, c = new Vector3(f.pos.x, Roof - 9f, f.pos.z);
                    foreach (float x in rows)
                    {
                        Vector3 m = c + r * x;
                        if (!In(m, 9f)) continue;
                        b.Quad(m - a - r, m - a + r, m + a + r, m + a - r, Vector3.down);
                    }
                }
                if (b.v.Count > 0) Show("Lamps", b.Make("Lamps"), mats.Named("HallLamp"), false);
            }
        }
    }

    /// Moves the trucks, forklifts, parcels, crane trolleys and people. Only what is close to the camera moves.
    public class YardLife : MonoBehaviour
    {
        const float Far = 420f;
        class Mover { public Transform t; public Vector3[] p; public float[] at; public float length, speed, start; public bool closed; public int hint; }
        class Actor { public MeshFilter mesh; public Transform t; public Mesh[] frames; public float rate, start; public bool swing; }
        class Slider { public Transform t; public Vector3 mid, dir; public float reach, speed, start; }
        readonly List<Mover> movers = new List<Mover>();
        readonly List<Actor> actors = new List<Actor>();
        readonly List<Slider> sliders = new List<Slider>();

        /// start: 0 to 1, where on the way it begins.
        public void Drive(Transform t, List<Vector3> way, float speed, float start, bool closed)
        {
            var m = new Mover { t = t, closed = closed, speed = speed };
            if (closed) way = new List<Vector3>(way) { way[0] };
            m.p = way.ToArray(); m.at = new float[m.p.Length];
            for (int i = 1; i < m.p.Length; i++) m.at[i] = m.at[i - 1] + Vector3.Distance(m.p[i], m.p[i - 1]);
            m.length = m.at[m.at.Length - 1]; m.start = start * m.length;
            movers.Add(m);
            Move(m, 0f, true);
        }

        public void Act(Transform t, Mesh[] frames, float rate, bool swing, float start) { actors.Add(new Actor { mesh = t.GetComponentInChildren<MeshFilter>(), t = t, frames = frames, rate = rate, swing = swing, start = start }); }

        public void Slide(Transform t, Vector3 mid, Vector3 dir, float reach, float speed, float start)
        {
            t.localPosition = mid;
            sliders.Add(new Slider { t = t, mid = mid, dir = dir, reach = reach, speed = speed, start = start });
        }

        static Vector3 On(Mover m, float d)
        {
            d = m.closed ? Mathf.Repeat(d, m.length) : Mathf.Clamp(d, 0f, m.length);
            if (m.at[m.hint] > d) m.hint = 0;
            while (m.hint < m.p.Length - 2 && m.at[m.hint + 1] < d) m.hint++;
            float gap = Mathf.Max(0.001f, m.at[m.hint + 1] - m.at[m.hint]);
            return Vector3.Lerp(m.p[m.hint], m.p[m.hint + 1], (d - m.at[m.hint]) / gap);
        }

        static void Move(Mover m, float time, bool snap)
        {
            float d = Mathf.Repeat(m.start + time * m.speed, m.length);
            // Looking from a little behind to a little ahead rounds off the turns
            Vector3 a = On(m, d - 1.5f), b = On(m, d + 1.5f), way = b - a;
            m.t.localPosition = (a + b) * 0.5f;
            if (way.sqrMagnitude < 0.01f) return;
            Quaternion look = Quaternion.LookRotation(way);
            m.t.localRotation = snap ? look : Quaternion.RotateTowards(m.t.localRotation, look, 160f * Time.deltaTime);
        }

        void Update()
        {
            Camera cam = Camera.main;
            if (cam == null) return;
            Vector3 eye = transform.InverseTransformPoint(cam.transform.position);
            float now = Time.time;
            foreach (Mover m in movers) if ((m.t.localPosition - eye).sqrMagnitude < Far * Far) Move(m, now, false);
            foreach (Slider s in sliders) s.t.localPosition = s.mid + s.dir * (Mathf.PingPong(now * s.speed + s.start, s.reach * 2f) - s.reach);
            foreach (Actor a in actors)
            {
                if ((a.t.localPosition - eye).sqrMagnitude > 150f * 150f) continue;
                int i = (int)(now * a.rate + a.start), n = a.frames.Length;
                i = a.swing ? (int)Mathf.PingPong(i, n - 1) : i % n;
                a.mesh.sharedMesh = a.frames[i];
            }
        }
    }
}
