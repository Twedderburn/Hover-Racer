using System.Collections.Generic;
using UnityEngine;

namespace HoverRacer
{
    /// One of the twelve cars in a race.
    public class Racer
    {
        public string name;
        public HoverSim sim;
        /// Somebody is at the wheel, here or on another computer.
        public bool player;
        /// Which person, 0 is the first. -1 = a computer driver.
        public int seat = -1;
        /// Driven on another computer. Its place on the road comes over the network.
        public bool remote;
        /// What the person at the wheel is doing.
        public CraftInput input;
        /// Hardest knock in the last step, m/s.
        public float knock;
        public int body, colour;
        /// 1 = first.
        public int place, grid;
        /// Seconds from GO to the flag. 0 while still racing.
        public float finish;
        public float bestLap;

        internal float skill, nerve, lane, aside, wait, lapStart;
        internal int lap = -1;
        // The last news from the network, and the race clock when it was sent
        CraftState news;
        float newsAt = -1f;

        /// News that is older than what we have is thrown away: packets can arrive in the wrong order.
        public void Hear(CraftState state, float sent, float finish, float bestLap)
        {
            if (!remote || sent < newsAt) return;
            news = state; newsAt = sent;
            this.finish = finish; this.bestLap = bestLap;
        }

        /// Moves a car from another computer: it drives on by itself between two pieces of news, and is pulled gently to where it should be.
        internal void Glide(Track track, float clock, float dt, float pace)
        {
            if (newsAt < 0f) return;
            float late = Mathf.Clamp(clock - newsAt, 0f, 0.5f) * pace;
            CraftState old = sim.state, c = news;
            float hereAt = old.lap * track.Length + old.s + old.vForward / Mathf.Max(0.3f, 1f - track.Sample(old.s).curve * old.x) * dt;
            float there = news.lap * track.Length + news.s + news.vForward / Mathf.Max(0.3f, 1f - track.Sample(news.s).curve * news.x) * late;
            float thereX = Mathf.Clamp(news.x + news.vSide * late, -Track.HalfWidth + HoverSim.CraftHalfWidth, Track.HalfWidth - HoverSim.CraftHalfWidth);
            float pull = Mathf.Abs(there - hereAt) > 40f ? 1f : 1f - Mathf.Exp(-9f * dt);
            float at = Mathf.Lerp(hereAt, there, pull);
            c.lap = Mathf.FloorToInt(at / track.Length);
            c.s = Mathf.Clamp(at - c.lap * track.Length, 0f, track.Length - 0.001f);
            c.x = Mathf.Lerp(old.x + old.vSide * dt, thereX, pull);
            c.h = Mathf.Lerp(old.h, news.h, pull); c.yaw = Mathf.Lerp(old.yaw, news.yaw, pull); c.steer = Mathf.Lerp(old.steer, news.steer, pull);
            sim.state = c;
        }

        /// The person left. A computer driver takes over from here.
        public void Release() { player = remote = false; }
        public CraftState before;

        public float Progress(Track t) { return sim.state.lap * t.Length + sim.state.s; }
    }

    /// A race for twelve cars: grid, computer drivers, slipstream, contact, places and the finish.
    public class RaceField
    {
        public const int Size = 12, Laps = 3;
        const float CarWidth = 2.7f, CarLength = 4.9f;
        static readonly string[] Names = { "Akira", "Hana", "Kenji", "Mio", "Ryo", "Sora", "Yuki", "Daichi", "Emi", "Jun", "Nao", "Tomo", "Rei" };

        public readonly Racer[] cars = new Racer[Size];
        public readonly List<Racer> order = new List<Racer>();
        /// The person this screen belongs to.
        public Racer Player { get; private set; }
        /// Everybody who is not a computer driver, by seat.
        public readonly List<Racer> people = new List<Racer>();
        public float clock;
        /// For the course check.
        public int passes, touches, leadChanges;
        /// Hardest knock the player took in the last step, m/s.
        public float knock;

        public float Length { get { return track.Length; } }
        public Track Road { get { return track; } }

        readonly Track track;
        readonly CraftTuning tuning;
        readonly Rivals level;
        /// Seconds of driving in one second on the clock.
        readonly float pace;

        /// The player starts at the back. With nobody at the wheel the first car drives itself (tests, title).
        public RaceField(Track track, CraftTuning tuning, HoverSim player, int seed, bool selfDrive = false, Rivals level = null, float pace = 1f, string[] names = null, int mine = 0)
        {
            string[] drivers = names ?? new[] { "You" };
            this.track = track; this.tuning = tuning; this.pace = pace;
            this.level = level = level ?? Rivals.All[Rivals.Default];
            var random = new System.Random(seed);
            var free = new List<string>(Names);
            for (int i = 0; i < Size; i++)
            {
                int seat = Size - 1 - i; // people start at the back, the first of them last
                bool person = seat < drivers.Length, me = seat == mine;
                int pick = random.Next(free.Count);
                var r = new Racer { sim = me ? player : new HoverSim(track, tuning), player = person && !selfDrive, seat = person ? seat : -1, name = person ? drivers[seat] : free[pick], grid = i + 1, place = i + 1 };
                if (!person) free.RemoveAt(pick);
                // Quicker drivers start nearer the front, but not in strict order
                float rank = (Size - 1 - i) / (float)(Size - 1);
                float form = Mathf.Clamp01(rank * 0.7f + (float)random.NextDouble() * 0.3f);
                r.skill = Mathf.Lerp(level.skillLow, level.skillHigh, form);
                r.nerve = Mathf.Lerp(level.nerveLow, level.nerveHigh, form);
                r.lane = Mathf.Lerp(-3f, 3f, (float)random.NextDouble());
                r.wait = 0.05f + 0.3f * (float)random.NextDouble();
                if (person) { r.skill = 1f; r.nerve = 0.95f; }

                int row = i / 4, col = i % 4;
                r.sim.Reset();
                r.sim.state.s = track.Length - 14f - row * 18f - col * 4f;
                r.sim.state.x = (col - 1.5f) * 11f;
                r.aside = r.sim.state.x - track.Line.X(r.sim.state.s);
                r.before = r.sim.state;
                cars[i] = r;
                order.Add(r);
                if (me) Player = r;
                if (person) people.Insert(0, r);
            }
        }

        public void Step(CraftInput playerInput, float dt)
        {
            clock += dt;
            dt *= pace;
            Player.input = playerInput;
            Racer lead = people[0];
            foreach (Racer r in people) if (r.Progress(track) > lead.Progress(track)) lead = r;
            leader = lead.Progress(track);
            foreach (Racer r in cars)
            {
                r.knock = 0f;
                r.before = r.sim.state;
                if (r.remote) { r.Glide(track, clock, dt, pace); continue; }
                r.sim.tow = Mathf.MoveTowards(r.sim.tow, Tow(r), dt * 0.6f);
                CraftInput input = r.player && r.finish == 0f ? r.input : Think(r, dt);
                r.sim.Step(input, dt);
            }
            Touch();
            knock = Player.knock;
            foreach (Racer r in cars) if (!r.remote) Count(r);
            Rank();
        }

        /// How far the quickest person is. The computer drivers pace themselves by it.
        float leader;

        CraftInput Think(Racer r, float dt)
        {
            CraftState c = r.sim.state;
            if (clock < r.wait) return new CraftInput();

            // Hold a lane of your own, and move over for a slower car ahead or one alongside
            float want = r.lane, path = track.Line.X(c.s);
            bool blocked = false;
            foreach (Racer o in cars)
            {
                if (o == r) continue;
                CraftState q = o.sim.state;
                float gap = Gap(q.s, c.s), side = q.x - c.x, closing = c.vForward - q.vForward;
                if (gap > 0f && gap < 12f + Mathf.Max(0f, closing) * 1.4f && Mathf.Abs(side) < 4.2f && closing > -2f)
                {
                    float left = q.x - 5f, right = q.x + 5f;
                    float go = right > 25f ? left : left < -25f ? right : side > 0f ? left : right;
                    want = go - path; blocked = true;
                }
                else if (Mathf.Abs(gap) < 7f && Mathf.Abs(side) < 5f)
                {
                    want = c.x - Mathf.Sign(side == 0f ? r.lane : side) * 3f - path; blocked = true;
                }
            }
            // The lane from the grid fades into the racing line over the first seconds
            r.aside = Mathf.MoveTowards(r.aside, want, (blocked ? 16f : clock < 8f ? 4f : 7f) * dt);

            // Nobody drives away for good: cars ahead of the player ease off a little, cars behind push a little
            float far = r.seat >= 0 ? 0f : Mathf.Clamp((r.Progress(track) - leader) / 500f, -1f, 1f);
            r.sim.power = r.finish > 0f ? 0.6f : r.skill * r.skill * (1f - (far > 0f ? level.wait : level.chase) * far);
            CraftInput i = AutoDriver.Drive(c, track, tuning, Mathf.Clamp(path + r.aside, -24f, 24f) - path, r.nerve - 0.03f * Mathf.Max(0f, far), !blocked);
            if (level.polite && far > 0f) i.nitro = false;
            return i;
        }

        /// Up to 30% less air drag right behind another car.
        float Tow(Racer r)
        {
            float best = 0f;
            foreach (Racer o in cars)
            {
                if (o == r) continue;
                float gap = Gap(o.sim.state.s, r.sim.state.s) - CarLength;
                if (gap < 0f || gap > 70f || Mathf.Abs(o.sim.state.x - r.sim.state.x) > 3.5f || o.sim.state.vForward < 50f) continue;
                best = Mathf.Max(best, 0.30f * (1f - gap / 70f));
            }
            return best;
        }

        void Touch()
        {
            for (int i = 0; i < Size; i++)
                for (int k = i + 1; k < Size; k++)
                {
                    Racer a = cars[i], b = cars[k];
                    if (a.remote && b.remote) continue;
                    CraftState p = a.sim.state, q = b.sim.state;
                    float gap = Gap(q.s, p.s), side = q.x - p.x;
                    float deep = CarLength - Mathf.Abs(gap), wide = CarWidth - Mathf.Abs(side);
                    if (deep <= 0f || wide <= 0f) continue;
                    float hit;
                    if (wide < deep) // side by side: push apart
                    {
                        float dir = side >= 0f ? 1f : -1f, into = (p.vSide - q.vSide) * dir;
                        p.x -= dir * wide * 0.5f; q.x += dir * wide * 0.5f;
                        hit = Mathf.Max(0f, into);
                        if (into > 0f) { p.vSide -= dir * into * 0.7f; q.vSide += dir * into * 0.7f; }
                    }
                    else // nose to tail: the one behind loses speed, the one in front gains it
                    {
                        float dir = gap >= 0f ? 1f : -1f, into = (p.vForward - q.vForward) * dir;
                        p.s = Mathf.Repeat(p.s - dir * deep * 0.5f, track.Length) ; q.s = Mathf.Repeat(q.s + dir * deep * 0.5f, track.Length);
                        KeepLap(ref p, a.sim.state); KeepLap(ref q, b.sim.state);
                        hit = Mathf.Max(0f, into);
                        if (into > 0f) { p.vForward = Mathf.Max(0f, p.vForward - dir * into * 0.6f); q.vForward = Mathf.Max(0f, q.vForward + dir * into * 0.6f); }
                    }
                    // Each computer moves only its own cars. The other one works out its half of the same knock.
                    if (!a.remote) a.sim.state = p;
                    if (!b.remote) b.sim.state = q;
                    if (hit > 1.5f) touches++;
                    if (a.player) a.knock = Mathf.Max(a.knock, hit);
                    if (b.player) b.knock = Mathf.Max(b.knock, hit);
                }
        }

        /// A push across the line must change the lap number too.
        void KeepLap(ref CraftState now, CraftState old)
        {
            if (now.s < old.s - track.Length * 0.5f) now.lap++;
            else if (now.s > old.s + track.Length * 0.5f) now.lap--;
        }

        float Gap(float a, float b)
        {
            float d = Mathf.Repeat(a - b, track.Length);
            return d > track.Length * 0.5f ? d - track.Length : d;
        }

        void Count(Racer r)
        {
            CraftState c = r.sim.state;
            if (c.lap <= r.lap) return;
            float now = clock - (c.vForward > 0f ? Mathf.Min(1f / 60f, c.s / c.vForward) / pace : 0f);
            if (r.lap >= 0 && r.finish == 0f)
            {
                float t = now - r.lapStart;
                if (r.bestLap == 0f || t < r.bestLap) r.bestLap = t;
            }
            r.lap = c.lap; r.lapStart = now;
            if (r.lap >= Laps && r.finish == 0f) r.finish = now;
        }

        void Rank()
        {
            Racer lead = order[0];
            // Few changes per step, so a simple insertion sort is enough
            for (int i = 1; i < Size; i++)
                for (int k = i; k > 0 && Ahead(order[k], order[k - 1]); k--)
                {
                    Racer r = order[k]; order[k] = order[k - 1]; order[k - 1] = r;
                    if (clock > 5f && r.finish == 0f) passes++;
                }
            for (int i = 0; i < Size; i++) order[i].place = i + 1;
            if (order[0] != lead && clock > 5f) leadChanges++;
        }

        bool Ahead(Racer a, Racer b)
        {
            if (a.finish > 0f || b.finish > 0f) return a.finish > 0f && (b.finish == 0f || a.finish < b.finish);
            return a.Progress(track) > b.Progress(track);
        }
    }
}
