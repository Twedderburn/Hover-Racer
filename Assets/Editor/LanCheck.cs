using System.Diagnostics;
using System.IO;
using System.Text;
using UnityEngine;

namespace HoverRacer
{
    /// Runs a whole network race inside one program: a host and two guests that talk over the real network code,
    /// with a share of the packets thrown away. Writes Logs/lan.txt.
    public static class LanCheck
    {
        const float Step = 1f / 120f;

        class Side
        {
            public Lan lan; public Track track; public RaceField field; public HoverSim sim; public int seen;
            public void Frame(double time, CraftTuning tuning)
            {
                lan.Tick(time);
                if (!lan.Together) return;
                if (lan.phase != Lan.Phase.Lobby && seen != lan.race)
                {
                    seen = lan.race;
                    sim = new HoverSim(track, tuning);
                    var names = new string[lan.people.Count];
                    for (int i = 0; i < names.Length; i++) names[i] = lan.people[i].name;
                    field = new RaceField(track, tuning, sim, lan.seed, false, Rivals.All[lan.level], Pace.All[lan.pace].rate, names, lan.Seat);
                    foreach (Racer r in field.cars) if (r != field.Player && (!lan.Hosting || r.seat >= 0)) r.remote = true;
                    lan.field = field; lan.Ready();
                }
                if (field == null || lan.RaceTime <= 0f) return;
                while (field.clock < lan.RaceTime) field.Step(AutoDriver.Drive(sim.state, track, tuning, 3f * lan.Seat, 0.8f), Step);
            }
        }

        public static void Run()
        {
            var o = new StringBuilder();
            var watch = Stopwatch.StartNew();
            foreach (double drop in new[] { 0.0, 0.25 }) Race(o, drop);
            Junk(o);
            o.AppendLine("took " + watch.Elapsed.TotalSeconds.ToString("0") + " s");
            File.WriteAllText("Logs/lan.txt", o.ToString());
        }

        static void Race(StringBuilder o, double drop)
        {
            var tuning = Resources.Load<CraftTuning>("CraftTuning");
            Lan host = Lan.Open("Tester", 0, 0);
            var sides = new[] { new Side { lan = host }, new Side { lan = Lan.Search("Tester", 1, 2) }, new Side { lan = Lan.Search("Guest <b>two</b> with a long name", 2, 3) } };
            foreach (Side s in sides) { s.track = Course.All[0].build(); s.lan.drop = drop; }
            host.level = 1; host.pace = 1;
            double t = 0;
            for (; t < 20 && host.people.Count < 3; t += 1 / 60.0)
                foreach (Side s in sides)
                {
                    s.Frame(t, tuning);
                    if (s.lan.role == Lan.Role.Searching && s.lan.found.Count > 0) s.lan.Join(s.lan.found[0]);
                }
            o.AppendLine("lost packets " + drop.ToString("0%") + ": " + host.people.Count + " people after " + t.ToString("0.0") + " s: " + string.Join(", ", host.people.ConvertAll(p => p.name)));
            host.Begin(7);
            float worst = 0f, sum = 0f; int n = 0; float clocks = 0f; int left = 0;
            double end = t + 420;
            for (int k = 0; t < end; t += 1 / 60.0, k++)
            {
                foreach (Side s in sides) s.Frame(t, tuning);
                if (sides[0].field != null && sides[1].field != null && sides[2].field != null && sides[0].field.clock > 5f && k % 6 == 0)
                {
                    clocks = Mathf.Max(clocks, Mathf.Abs(sides[0].field.clock - sides[1].field.clock));
                    for (int i = 0; i < 12; i++)
                    {
                        // The car as its own driver sees it, against the two other screens
                        int seat = sides[0].field.cars[i].seat;
                        int home = seat < 0 ? 0 : seat;
                        CraftState real = sides[home].field.cars[i].sim.state;
                        for (int v = 0; v < 3; v++)
                        {
                            if (v == home) continue;
                            CraftState seen = sides[v].field.cars[i].sim.state;
                            float d = Mathf.Abs(real.lap * sides[0].track.Length + real.s - seen.lap * sides[0].track.Length - seen.s) + Mathf.Abs(real.x - seen.x);
                            worst = Mathf.Max(worst, d); sum += d; n++;
                        }
                    }
                }
                if (sides[0].field != null && sides[0].field.order[11].finish > 0f && ++left > 60) break;
            }
            o.AppendLine("  place on other screens: on average " + (sum / Mathf.Max(1, n)).ToString("0.00") + " m off, at worst " + worst.ToString("0.0") + " m; clocks " + (clocks * 1000f).ToString("0") + " ms apart");
            var lists = new string[3];
            for (int v = 0; v < 3; v++) lists[v] = string.Join(" ", sides[v].field.order.ConvertAll(r => r.name.Replace(" ", "_") + ":" + r.finish.ToString("0.00")));
            o.AppendLine("  all three result lists are the same: " + (lists[0] == lists[1] && lists[1] == lists[2]) + "\n  " + lists[0]);
            if (lists[0] != lists[1]) o.AppendLine("  " + lists[1]);
            host.Gather();
            for (int i = 0; i < 120; i++, t += 1 / 60.0) foreach (Side s in sides) s.lan.Tick(t);
            o.AppendLine("  back in the lobby: " + (sides[1].lan.phase == Lan.Phase.Lobby && sides[2].lan.phase == Lan.Phase.Lobby));
            host.Begin(8);
            for (int i = 0; i < 1200; i++, t += 1 / 60.0) foreach (Side s in sides) s.Frame(t, tuning);
            sides[2].lan.Dispose();
            for (int i = 0; i < 700; i++, t += 1 / 60.0) { sides[0].Frame(t, tuning); sides[1].Frame(t, tuning); }
            Racer gone = sides[0].field.people[2];
            float a = gone.Progress(sides[0].track);
            for (int i = 0; i < 120; i++, t += 1 / 60.0) { sides[0].Frame(t, tuning); sides[1].Frame(t, tuning); }
            o.AppendLine("  second race " + sides[1].lan.race + "; a guest leaves and a computer driver takes the car: " + (!gone.remote && !gone.player && gone.Progress(sides[0].track) > a + 50f));
            host.Dispose();
            for (int i = 0; i < 700; i++, t += 1 / 60.0) sides[1].lan.Tick(t);
            o.AppendLine("  the host leaves, the guest is told: " + sides[1].lan.Lost);
            sides[1].lan.Dispose();
        }

        /// Rubbish from the network must never stop the game.
        static void Junk(StringBuilder o)
        {
            Lan host = Lan.Open("Tester", 0, 0);
            var random = new System.Random(3);
            int errors = 0;
            using (var s = new System.Net.Sockets.UdpClient())
                for (int i = 0; i < 6000; i++)
                {
                    var b = new byte[random.Next(0, 200)];
                    random.NextBytes(b);
                    if (b.Length > 4) { b[0] = (byte)'H'; b[1] = (byte)'V'; b[2] = 1; b[3] = (byte)random.Next(0, 9); }
                    s.Send(b, b.Length, "127.0.0.1", Lan.Port);
                    if (i % 50 == 0) try { host.Tick(i / 60.0); } catch (System.Exception e) { errors++; o.AppendLine(e.ToString()); }
                }
            o.AppendLine("6000 packets of rubbish: refused " + host.bad + ", errors " + errors + ", people in the lobby " + host.people.Count);
            host.Dispose();
        }
    }
}
