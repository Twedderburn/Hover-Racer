using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

namespace HoverRacer
{
    /// Finds out where a boost pad is worth the most: one simulated lap for every possible place on every course.
    /// The chosen places are written to Logs/pads.txt, ready to be copied into Courses.cs.
    public static class PadLab
    {
        const float Step = 1f / 120f, Every = 20f;
        const float Apart = 440f;      // three seconds between boosts, so each one is felt and the road has quiet parts
        const float FromStart = 300f;  // the field has spread out by then
        const int Zones = 12;
        const float Brake = 1.3f;      // seconds between a pad and the next braking point

        [MenuItem("Hover Racer/Find Boost Pad Places")]
        public static void Run()
        {
            var tuning = Resources.Load<CraftTuning>("CraftTuning") ?? ScriptableObject.CreateInstance<CraftTuning>();
            var lines = new string[Course.All.Length];
            var tracks = Course.All.Select(c => c.build()).ToArray();
            Parallel.For(0, lines.Length, i => lines[i] = Search(Course.All[i], tracks[i], tuning));
            Directory.CreateDirectory("Logs");
            File.WriteAllText("Logs/pads.txt", string.Join("\n", lines));
        }

        /// Seconds for the second lap, and the state of the car along it.
        static float Lap(Track t, CraftTuning tuning, float[] speed, bool[] brakes)
        {
            var sim = new HoverSim(t, tuning);
            int n = 0;
            for (int i = 0; i < 120 * 400 && sim.state.lap < 2; i++)
            {
                CraftInput input = AutoDriver.Drive(sim.state, t, tuning);
                input.nitro = false;
                sim.Step(input, Step);
                if (sim.state.lap != 1) continue;
                n++;
                int k = Mathf.Min(t.Count - 1, (int)(sim.state.s / t.Length * t.Count));
                if (speed != null) speed[k] = sim.state.Speed;
                if (brakes != null && input.thrust < 0.5f) brakes[k] = true;
            }
            return n * Step;
        }

        /// Two pads side by side in each zone: one on the racing line and one for the car that wants to pass.
        /// Where the road bends soon after, only the one on the line.
        static void Fill(Track t, List<float> zones)
        {
            t.pads.Clear();
            foreach (float s in zones)
            {
                float x = Mathf.Round(t.Line.X(s)), bend = 0f;
                for (float d = 0f; d < 170f; d += 10f) bend = Mathf.Max(bend, Mathf.Abs(t.Sample(s + d).curve));
                t.pads.Add(new BoostPad(s, x));
                if (bend < 0.003f) t.pads.Add(new BoostPad(s, x > 0f ? x - 12f : x + 12f));
            }
        }

        static string Search(Course course, Track t, CraftTuning tuning)
        {
            var text = new StringBuilder();
            var old = t.pads.ToList();
            float before = Lap(t, tuning, null, null);
            // What each of today's pads is worth: the lap without it
            text.Append("== " + course.Key + "  length " + t.Length.ToString("0") + "  lap with today's " + old.Count + " pads " + before.ToString("0.00"));
            t.pads.Clear();
            var speed = new float[t.Count]; var brakes = new bool[t.Count];
            float bare = Lap(t, tuning, speed, brakes);
            for (int i = 1; i < t.Count; i++) if (speed[i] == 0f) speed[i] = speed[i - 1];
            text.Append("  without pads " + bare.ToString("0.00") + "\n  today, alone:");
            foreach (BoostPad p in old) { t.pads.Clear(); t.pads.Add(p); text.Append("  " + p.s.ToString("0") + "/" + p.x.ToString("0") + " " + (bare - Lap(t, tuning, null, null)).ToString("0.00")); }

            float gap = t.Length / t.Count;
            int all = (int)(t.Length / Every);
            var gain = new float[all]; var safe = new bool[all]; var toBrake = new float[all];
            for (int k = 0; k < all; k++)
            {
                float s = k * Every, d = 0f;
                while (d < 2500f && !brakes[(int)(Mathf.Repeat(s + d, t.Length) / gap) % t.Count]) d += gap;
                toBrake[k] = d;
                bool ok = d > (speed[(int)(s / gap) % t.Count] + 25f) * Brake;
                for (float e = -30f; e < 90f; e += 10f)
                    if (Mathf.Abs(t.Line.Curve(s + e)) > 0.002f || t.Sample(s + e).up.y < 0.75f) ok = false;
                safe[k] = ok;
            }
            // Each worker gets its own copy of the course, because a lap reads the pad list
            const int Workers = 3;
            var copies = Enumerable.Range(0, Workers).Select(n => course.build()).ToArray();
            Parallel.For(0, Workers, w =>
            {
                Track mine = copies[w];
                for (int k = w; k < all; k += Workers)
                {
                    mine.pads.Clear(); mine.pads.Add(new BoostPad(k * Every, mine.Line.X(k * Every)));
                    gain[k] = bare - Lap(mine, tuning, null, null);
                }
            });
            t.pads.Clear();
            text.Append("\n  value map (place: seconds won, km/h, metres to the brakes, * = safe)\n");
            for (int k = 0; k < all; k += 2)
                text.Append("  " + (k * Every).ToString("0") + ": " + gain[k].ToString("0.00") + " " + (speed[(int)(k * Every / gap) % t.Count] * 3.6f).ToString("0") + " " + toBrake[k].ToString("0") + (safe[k] ? "*" : "") + (k % 16 == 14 ? "\n" : ""));

            // Best first. Neighbours are averaged, so that one lucky lap does not decide.
            var smooth = new float[all];
            for (int k = 0; k < all; k++) smooth[k] = (gain[(k + all - 1) % all] + 2f * gain[k] + gain[(k + 1) % all]) / 4f;
            var chosen = new List<float>();
            foreach (int k in Enumerable.Range(0, all).Where(k => safe[k] && k * Every >= FromStart && k * Every < t.Length - 150f).OrderByDescending(k => smooth[k]))
                if (chosen.Count < Zones && chosen.All(c => Mathf.Abs(c - k * Every) >= Apart && t.Length - Mathf.Abs(c - k * Every) >= Apart)) chosen.Add(k * Every);
            chosen.Sort();
            // All together: move each zone a little while the lap gets faster
            Fill(t, chosen);
            float lap = Lap(t, tuning, null, null);
            for (int round = 0; round < 2; round++)
                for (int z = 0; z < chosen.Count; z++)
                    foreach (float move in new[] { -60f, -20f, 20f, 60f })
                    {
                        float was = chosen[z], to = was + move;
                        if (to < FromStart || to > t.Length - 150f || !safe[(int)(to / Every)] || chosen.Where((c, n) => n != z).Any(c => Mathf.Abs(c - to) < Apart)) continue;
                        chosen[z] = to; Fill(t, chosen);
                        float now = Lap(t, tuning, null, null);
                        if (now < lap - 0.01f) lap = now; else chosen[z] = was;
                    }
            Fill(t, chosen);
            text.Append("\n  chosen, " + t.pads.Count + " pads, lap " + Lap(t, tuning, null, null).ToString("0.00"));
            for (int z = 0; z < chosen.Count; z++)
            {
                float s = chosen[z];
                int k = (int)(s / Every) % all;
                var others = chosen.Where((c, n) => n != z).ToList();
                Fill(t, others);
                float worth = Lap(t, tuning, null, null) - lap;
                text.Append("\n    s " + s.ToString("0") + "  line x " + t.Line.X(s).ToString("0") + "  worth " + worth.ToString("0.00") + "  " + (speed[(int)(s / gap) % t.Count] * 3.6f).ToString("0") + " km/h  brakes in " + toBrake[k].ToString("0") + " m");
            }
            Fill(t, chosen);
            text.Append("\n    t.Pads(" + string.Join(", ", t.pads.Select(p => p.s.ToString("0") + "f, " + p.x.ToString("0") + "f")) + ");");
            var fresh = t.pads.ToList();
            foreach (var set in new[] { old, fresh })
            {
                t.pads.Clear(); t.pads.AddRange(set);
                foreach (Rivals level in new[] { Rivals.All[Rivals.Default], Rivals.All[Rivals.All.Length - 1] })
                {
                    text.Append("\n  " + (set == old ? "OLD " : "NEW ") + level.name + "  middling " + string.Join(" ", Enumerable.Range(1, 4).Select(seed => CourseCheck.Middling(t, tuning, seed, level))));
                    for (int seed = 1; seed <= 3; seed++) text.Append("\n      " + CourseCheck.Race(t, tuning, seed, level));
                }
            }
            text.Append("\n");
            return text.ToString();
        }
    }
}
