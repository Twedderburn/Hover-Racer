using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace HoverRacer
{
    /// Drives every course without graphics, with and without nitro, and measures the layouts.
    /// Writes Logs/courses.txt and one outline per course (Logs/course-<id>.csv).
    public static class CourseCheck
    {
        const float Step = 1f / 120f;

        [MenuItem("Hover Racer/Check Courses")]
        public static void Run()
        {
            var tuning = Resources.Load<CraftTuning>("CraftTuning");
            Directory.CreateDirectory("Logs");
            // One thread for each course: the race code uses no Unity objects
            var parts = new string[Course.All.Length];
            System.Threading.Tasks.Parallel.For(0, parts.Length, n => parts[n] = Check(Course.All[n], tuning));
            string all = string.Concat(parts);
            File.WriteAllText("Logs/courses.txt", all);
            Debug.Log(all);
        }

        static string Check(Course c, CraftTuning tuning)
        {
            var o = new StringBuilder();
            {
                Track t = c.build();
                float low = 1e9f, high = -1e9f, tight = 1e9f, turn = 0f, bridge = 1e9f;
                var csv = new StringBuilder();
                for (int i = 0; i < t.Count; i++)
                {
                    TrackFrame f = t.Raw(i);
                    low = Mathf.Min(low, f.pos.y); high = Mathf.Max(high, f.pos.y);
                    if (Mathf.Abs(f.curve) > turn) turn = Mathf.Abs(f.curve);
                    if (i % 5 == 0) csv.AppendLine(f.pos.x.ToString("0.0") + "," + f.pos.y.ToString("0.0") + "," + f.pos.z.ToString("0.0"));
                    for (int k = i + 60; k < t.Count - 60 + i && k < t.Count; k += 2)
                    {
                        Vector3 d = t.Raw(k).pos - f.pos;
                        float gapY = Mathf.Abs(d.y); d.y = 0f;
                        if (gapY > 14f) { if (d.magnitude < 68f) bridge = Mathf.Min(bridge, gapY); continue; }
                        tight = Mathf.Min(tight, d.magnitude);
                    }
                }
                File.WriteAllText("Logs/course-" + c.id + ".csv", csv.ToString());
                o.AppendLine(c.name + "  length " + t.Length.ToString("0") + " m  height " + low.ToString("0") + ".." + high.ToString("0")
                    + "  tightest radius " + (1f / turn).ToString("0") + " m  nearest other road " + tight.ToString("0") + " m"
                    + (bridge < 1e8f ? "  lowest crossing " + bridge.ToString("0") + " m" : ""));
                o.AppendLine(Shape(t, tuning));
                o.AppendLine("   no nitro: " + Drive(t, tuning, false));
                o.AppendLine("   nitro:    " + Drive(t, tuning, true));
                // Three races on each rival level, then how a middling player (brakes early, misses the pads) does against each level
                var races = new string[Rivals.All.Length];
                System.Threading.Tasks.Parallel.For(0, races.Length, n =>
                {
                    races[n] = "   " + Rivals.All[n].name.ToLower() + ":  middling player";
                    for (int seed = 1; seed <= 4; seed++) races[n] += " " + Middling(t, tuning, seed, Rivals.All[n]);
                    races[n] += "\n";
                    for (int seed = 1; seed <= (n == Rivals.Default ? 3 : 1); seed++) races[n] += "      race " + seed + ": " + Race(t, tuning, seed, Rivals.All[n]) + "\n";
                });
                o.Append(string.Concat(races));
                o.Append(Trace(t, tuning));
            }
            return o.ToString();
        }

        /// The two seconds before the first wall hit of a clean lap, to see why it happened.
        static string Trace(Track t, CraftTuning tuning)
        {
            var sim = new HoverSim(t, tuning);
            var log = new List<string>();
            for (int i = 0; i < 120 * 150; i++)
            {
                CraftInput n = AutoDriver.Drive(sim.state, t, tuning);
                sim.Step(n, Step);
                CraftState c = sim.state;
                if (i % 12 == 0) log.Add("     s " + c.s.ToString("0") + " x " + c.x.ToString("0.0") + " line " + t.Line.X(c.s).ToString("0.0") + " road 1/" + (1f / t.Sample(c.s).curve).ToString("0") + " line 1/" + (1f / t.Line.Curve(c.s)).ToString("0")
                    + " v " + (c.vForward * 3.6f).ToString("0") + " side " + c.vSide.ToString("0") + " yaw " + c.yaw.ToString("0.00") + " steer " + n.steer.ToString("0.0") + " L" + n.brakeLeft.ToString("0.0") + " R" + n.brakeRight.ToString("0.0") + " gas " + n.thrust);
                if (c.wallHit > 2f) return string.Join("\n", log.GetRange(Mathf.Max(0, log.Count - 26), Mathf.Min(26, log.Count))) + "\n";
            }
            return "";
        }

        /// The place and best lap of a player who brakes early, does not aim for the pads and lights the nitro half as often.
        public static string Middling(Track t, CraftTuning tuning, int seed, Rivals level)
        {
            var f = new RaceField(t, tuning, new HoverSim(t, tuning), seed, false, level);
            for (int i = 0; i < 120 * 600 && f.Player.finish == 0f; i++)
            {
                CraftInput me = AutoDriver.Drive(f.Player.sim.state, t, tuning, 3f, 0.72f, false);
                if (f.Player.sim.state.nitro < 0.8f && !f.Player.sim.state.burning) me.nitro = false;
                f.Step(me, Step);
            }
            return "P" + f.Player.place + " (" + f.Player.bestLap.ToString("0.0") + ")";
        }

        /// Twelve computer cars over a full race. "Us" is the car that starts last with the player's engine.
        public static string Race(Track t, CraftTuning tuning, int seed, Rivals level)
        {
            var f = new RaceField(t, tuning, new HoverSim(t, tuning), seed, true, level);
            int walls = 0; float slow = 1e9f;
            for (int i = 0; i < 120 * 600 && f.order[RaceField.Size - 1].finish == 0f; i++)
            {
                f.Step(new CraftInput(), Step);
                foreach (Racer r in f.cars)
                {
                    if (r.finish > 0f) continue;
                    if (r.sim.state.wallHit > 2f) walls++;
                    if (f.clock > 8f) slow = Mathf.Min(slow, r.sim.state.Speed);
                }
            }
            Racer first = f.order[0], last = f.order[RaceField.Size - 1];
            return "winner " + first.finish.ToString("0.0") + " s (grid " + first.grid + ")  last +" + (last.finish - first.finish).ToString("0.0") + "  us P" + f.Player.place + " best lap " + f.Player.bestLap.ToString("0.0")
                + "  passes " + f.passes + "  lead changes " + f.leadChanges + "  touches " + f.touches + "  wall hits " + walls + "  slowest " + (slow * 3.6f).ToString("0") + " km/h";
        }

        /// Corners (radius, angle, speed through them), the longest straight and the steepest climb.
        static string Shape(Track t, CraftTuning tuning)
        {
            var speed = new float[t.Count];
            var sim = new HoverSim(t, tuning);
            for (int i = 0; i < 120 * 300 && sim.state.lap < 2; i++)
            {
                sim.Step(AutoDriver.Drive(sim.state, t, tuning), Step);
                if (sim.state.lap == 1) speed[Mathf.Min(t.Count - 1, (int)(sim.state.s / t.Length * t.Count))] = sim.state.Speed * 3.6f;
            }
            float gap = t.Length / t.Count, straight = 0f, run = 0f, up = 0f, down = 0f;
            var corners = new List<string>();
            int from = -1; float angle = 0f, peak = 0f, slow = 1e9f;
            for (int i = 0; i < t.Count; i++)
            {
                TrackFrame f = t.Raw(i);
                if (f.up.y > 0.7f) { up = Mathf.Max(up, f.forward.y); down = Mathf.Min(down, f.forward.y); }
                bool bend = Mathf.Abs(f.curve) > 0.002f && (from < 0 || Mathf.Sign(f.curve) == Mathf.Sign(angle));
                if (bend)
                {
                    if (from < 0) { from = i; angle = 0f; peak = 0f; slow = 1e9f; }
                    angle += f.curve * gap * Mathf.Rad2Deg; peak = Mathf.Max(peak, Mathf.Abs(f.curve));
                    if (speed[i] > 0f) slow = Mathf.Min(slow, speed[i]);
                }
                else if (from >= 0)
                {
                    if (Mathf.Abs(angle) > 15f) corners.Add((angle > 0f ? "R" : "L") + Mathf.Abs(angle).ToString("0") + " r" + (1f / peak).ToString("0") + " @" + slow.ToString("0"));
                    from = -1;
                }
                run = Mathf.Abs(f.curve) < 0.002f ? run + gap : 0f;
                straight = Mathf.Max(straight, run);
            }
            return "   corners " + corners.Count + ": " + string.Join(", ", corners) + "\n   longest straight " + straight.ToString("0")
                + " m  steepest up " + (up * 100f).ToString("0") + "%  down " + (-down * 100f).ToString("0") + "%  pads " + t.pads.Count;
        }

        static string Drive(Track t, CraftTuning tuning, bool nitro)
        {
            var sim = new HoverSim(t, tuning);
            var laps = new LapRecorder(t.Length, null);
            var times = new List<string>();
            float top = 0f, burn = 0f, last = 0f; int hits = 0; var where = new List<string>(); float low = 1e9f;
            for (int i = 0; i < 120 * 400 && times.Count < 3; i++)
            {
                CraftInput input = AutoDriver.Drive(sim.state, t, tuning);
                if (!nitro) input.nitro = false;
                sim.Step(input, Step);
                laps.Tick(sim.state, Step);
                if (laps.lastTime != last) { last = laps.lastTime; times.Add(last.ToString("0.00")); }
                top = Mathf.Max(top, sim.state.Speed);
                if (sim.state.lap >= 0) low = Mathf.Min(low, sim.state.Speed);
                if (sim.state.wallHit > 2f) { hits++; if (laps.lastTime == 0f || times.Count == 1) where.Add(sim.state.s.ToString("0") + " m (" + sim.state.wallHit.ToString("0") + " m/s, x " + sim.state.x.ToString("0") + ")"); }
                if (sim.state.burning) burn += Step;
            }
            return "laps " + string.Join(" / ", times) + " s  top " + (top * 3.6f).ToString("0") + " km/h  slowest " + (low * 3.6f).ToString("0") + "  wall hits " + hits + (hits > 0 ? " at " + string.Join(", ", where) : "") + "  nitro used " + burn.ToString("0.0") + " s";
        }
    }
}
