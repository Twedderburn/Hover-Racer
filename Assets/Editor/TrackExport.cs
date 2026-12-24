using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace HoverRacer
{
    /// Writes Logs/tracks.json for the web page: the shape of every course, and one flying lap of the computer driver.
    public static class TrackExport
    {
        public static void Run()
        {
            CultureInfo.DefaultThreadCurrentCulture = CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            var tuning = Resources.Load<CraftTuning>("CraftTuning");
            var o = new StringBuilder("[");
            foreach (Course c in Course.All)
            {
                Track t = c.build();
                const int points = 260;
                if (o.Length > 1) o.Append(",\n");
                o.Append("{\"key\":\"" + c.Key + "\",\"length\":" + t.Length.ToString("0") + ",\"points\":[");
                for (int i = 0; i < points; i++)
                {
                    Vector3 p = t.Sample(i * t.Length / points).pos;
                    o.Append((i > 0 ? "," : "") + p.x.ToString("0") + "," + p.y.ToString("0") + "," + p.z.ToString("0"));
                }
                // One lap at speed: where the car is, in thousandths of the lap, four times a second
                var sim = new HoverSim(t, tuning);
                float time = 0f, top = 0f; int lap = -1; var run = new StringBuilder(); int n = 0;
                for (int i = 0; i < 120 * 300; i++)
                {
                    sim.Step(AutoDriver.Drive(sim.state, t, tuning), 1f / 120f);
                    if (sim.state.lap == 2) break;
                    if (sim.state.lap != 1) continue;
                    if (lap < 0) lap = i;
                    time = (i - lap + 1) / 120f; top = Mathf.Max(top, sim.state.Speed);
                    if ((i - lap) % 30 == 0) run.Append((n++ > 0 ? "," : "") + (sim.state.s / t.Length * 1000f).ToString("0.0"));
                }
                o.Append("],\"lap\":" + time.ToString("0.00") + ",\"top\":" + (top * 3.6f).ToString("0") + ",\"run\":[" + run + "]}");
            }
            File.WriteAllText("Logs/tracks.json", o + "]");
        }
    }
}
