using UnityEngine;

namespace HoverRacer
{
    /// Drives along the racing line and over the boost pads. It drives the rivals, the title screen and the tests.
    public static class AutoDriver
    {
        const float Edge = 25f;

        /// aside = metres to the right of the racing line. nerve = how close to the limit it takes corners, 1 = all of it.
        public static CraftInput Drive(CraftState c, Track track, CraftTuning t, float aside = 0f, float nerve = 1f, bool pads = true)
        {
            var i = new CraftInput { thrust = 1f };
            RacingLine line = track.Line;
            float ahead = c.s + c.vForward * 0.25f;
            float target = line.X(c.s) + aside, slope = line.Slope(c.s + c.vForward * 0.1f);
            if (pads && Mathf.Abs(line.Curve(c.s)) < 0.002f)
            {
                float best = 1e9f;
                foreach (BoostPad p in track.pads)
                {
                    float d = Mathf.Repeat(p.s - c.s, track.Length), off = Mathf.Abs(p.x - c.x);
                    if (d > 280f || d < off * 5f || d + off * 6f > best) continue;
                    best = d + off * 6f; target = p.x + Mathf.Clamp(aside, -2.5f, 2.5f); slope = 0f;
                }
            }
            target = Mathf.Clamp(target, -Edge, Edge);

            float want = line.Curve(ahead) * c.vForward;
            // Steer the direction of travel, not the nose. The craft slides, so the nose has to point further into the corner.
            float going = Mathf.Atan2(c.vSide, Mathf.Max(20f, c.vForward));
            float aim = slope + Mathf.Clamp((target - c.x) * 0.014f, -0.2f, 0.2f);
            float bend = want + (aim - going) * 3.5f;
            float grip = Mathf.Lerp(t.grip, t.airbrakeGrip, Mathf.Clamp01((Mathf.Abs(bend) - t.turnRate) / t.airbrakeTurnRate));
            float nose = Mathf.Clamp(going + bend / grip, -1f, 1f);
            float rate = want + (nose - c.yaw) * 6f;
            i.steer = Mathf.Clamp(rate / t.turnRate, -1f, 1f);
            float extra = Mathf.Abs(rate) - t.turnRate;
            if (extra > 0.05f)
            {
                float b = Mathf.Clamp01(extra / t.airbrakeTurnRate);
                if (rate > 0f) i.brakeRight = b; else i.brakeLeft = b;
            }
            if (TooFast(c, line, t, nerve))
            {
                // Brake with both, but let go of the outer one as far as the corner needs
                float b = Mathf.Clamp01(extra / t.airbrakeTurnRate);
                i.thrust = 0f;
                i.brakeLeft = rate > 0f ? 1f - b : 1f; i.brakeRight = rate > 0f ? 1f : 1f - b;
            }
            i.nitro = i.thrust > 0f && Straight(c, line) && (c.burning || c.nitro > 0.45f);
            return i;
        }

        /// Looks ahead and asks whether the brakes can still slow the craft for every corner in sight.
        static bool TooFast(CraftState c, RacingLine line, CraftTuning t, float nerve)
        {
            const float braking = 75f; // m/s lost per second with both airbrakes; the real figure is higher at speed
            float turn = (t.turnRate + t.airbrakeTurnRate * 0.5f) * nerve;
            for (float d = 0f; d < 320f; d += 8f)
            {
                float corner = turn / Mathf.Max(0.0005f, Mathf.Abs(line.Curve(c.s + d)));
                if (c.vForward * c.vForward > corner * corner + 2f * braking * Mathf.Max(0f, d - 15f - c.vForward * 0.16f)) return true;
            }
            return false;
        }

        /// No real corner in the next 260 metres, so nitro will not end in a wall.
        static bool Straight(CraftState c, RacingLine line)
        {
            for (float d = 0f; d < 260f; d += 20f)
                if (Mathf.Abs(line.Curve(c.s + d)) > 0.0018f) return false;
            return true;
        }
    }
}
