using System;
using System.Collections.Generic;

namespace HoverRacer
{
    [Serializable]
    public struct GhostSample { public float t, s, x, h, yaw, steer; }

    [Serializable]
    public class GhostLap
    {
        public float time;
        public List<GhostSample> samples = new List<GhostSample>();

        public GhostSample At(float t)
        {
            int lo = 0, hi = samples.Count - 1;
            if (t <= samples[0].t) return samples[0];
            if (t >= samples[hi].t) return samples[hi];
            while (hi - lo > 1) { int m = (lo + hi) / 2; if (samples[m].t <= t) lo = m; else hi = m; }
            GhostSample a = samples[lo], b = samples[hi], r;
            float u = (t - a.t) / (b.t - a.t);
            r.t = t;
            r.s = a.s + (b.s - a.s) * u; r.x = a.x + (b.x - a.x) * u; r.h = a.h + (b.h - a.h) * u;
            r.yaw = a.yaw + (b.yaw - a.yaw) * u; r.steer = a.steer + (b.steer - a.steer) * u;
            return r;
        }

        /// When did the ghost reach this point of the lap?
        public float TimeAt(float s)
        {
            int lo = 0, hi = samples.Count - 1;
            if (s <= samples[0].s) return samples[0].t;
            if (s >= samples[hi].s) return samples[hi].t;
            while (hi - lo > 1) { int m = (lo + hi) / 2; if (samples[m].s <= s) lo = m; else hi = m; }
            GhostSample a = samples[lo], b = samples[hi];
            return b.s > a.s ? a.t + (b.t - a.t) * (s - a.s) / (b.s - a.s) : a.t;
        }
    }

    /// Times laps and keeps the fastest one as the ghost.
    public class LapRecorder
    {
        const float SampleGap = 1f / 30f;
        readonly float trackLength;
        GhostLap current;
        int lastLap = -1;
        float nextSample;

        public GhostLap best;
        public float lapTime, lastTime;
        public bool Running { get { return current != null; } }

        public LapRecorder(float trackLength, GhostLap best) { this.trackLength = trackLength; this.best = best; }

        public void Reset() { current = null; lastLap = -1; lapTime = 0f; }

        /// Call after each physics step. Returns true when a new best lap was set.
        public bool Tick(CraftState c, float dt)
        {
            bool record = false;
            if (c.lap != lastLap)
            {
                // Split this step at the finish line, so lap times are finer than one step.
                float after = Math.Min(dt, c.vForward > 0f ? c.s / c.vForward : 0f);
                if (current != null)
                {
                    lastTime = lapTime + dt - after;
                    current.time = lastTime;
                    GhostSample end = Make(c, lastTime);
                    end.s = trackLength;
                    current.samples.Add(end);
                    if (best == null || lastTime < best.time) { best = current; record = true; }
                }
                current = new GhostLap();
                GhostSample start = Make(c, 0f);
                start.s = 0f;
                current.samples.Add(start);
                lapTime = after; nextSample = SampleGap; lastLap = c.lap;
            }
            else if (current != null)
            {
                lapTime += dt;
                if (lapTime >= nextSample) { current.samples.Add(Make(c, lapTime)); nextSample += SampleGap; }
            }
            return record;
        }

        static GhostSample Make(CraftState c, float t)
        {
            return new GhostSample { t = t, s = c.s, x = c.x, h = c.h, yaw = c.yaw, steer = c.steer };
        }
    }
}
