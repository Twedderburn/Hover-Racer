using UnityEngine;

namespace HoverRacer
{
    public struct CraftInput
    {
        public float steer;                 // -1 left .. 1 right
        public float thrust;                // 0 .. 1
        public float brakeLeft, brakeRight; // 0 .. 1
        public bool nitro;                  // held down
    }

    public struct CraftState
    {
        public float s;        // metres along the lap, 0 .. track length
        public int lap;        // -1 before the first crossing of the line
        public float x;        // metres from the centre line, + = right
        public float h;        // height above the road
        public float yaw;      // nose angle against the track direction, + = right
        public float vForward, vSide; // velocity along and across the track
        public float vHover;
        public float steer;    // smoothed steering
        public float boost;    // seconds of boost left
        public float nitro;    // tank, 0 .. 1
        public bool burning;   // nitro is firing in this step
        public bool onPad;
        public float wallHit;  // strength of a wall hit in this step, for effects
        public float Speed { get { return Mathf.Sqrt(vForward * vForward + vSide * vSide); } }
    }

    /// Craft physics. It runs on the surface of the track, so "down" is always the road:
    /// loops and wall rides cannot throw the craft off. No Unity physics is used.
    public class HoverSim
    {
        public const float CraftHalfWidth = 1.7f;
        const float MaxYaw = 1.2f;

        public CraftState state;
        /// Share of the air drag that a car in front takes away, 0 to 1.
        public float tow;
        /// Engine strength: 1 = the player's car.
        public float power = 1f;
        readonly Track track;
        readonly CraftTuning t;

        public HoverSim(Track track, CraftTuning tuning)
        {
            this.track = track; t = tuning; Reset();
        }

        public void Reset()
        {
            state = new CraftState { s = track.Length - 60f, lap = -1, h = t.hoverHeight, nitro = t.nitroStart };
        }

        public void Step(CraftInput input, float dt)
        {
            CraftState c = state;
            TrackFrame f = track.Sample(c.s);
            float bl = Mathf.Clamp01(input.brakeLeft), br = Mathf.Clamp01(input.brakeRight);

            // Steering
            c.steer = Mathf.MoveTowards(c.steer, Mathf.Clamp(input.steer, -1f, 1f), t.steerResponse * dt);
            float swing = br - bl;
            float yawRate = c.steer * t.turnRate + swing * t.airbrakeTurnRate;
            float handsOff = 1f - Mathf.Clamp01(Mathf.Abs(c.steer) + Mathf.Abs(swing));

            // Follow the bend of the road: the world turns under the craft
            float ds = c.vForward / Mathf.Max(0.3f, 1f - f.curve * c.x);
            float bend = f.curve * ds * dt;
            float cb = Mathf.Cos(bend), sb = Mathf.Sin(bend);
            float vf = c.vForward * cb + c.vSide * sb;
            float vs = c.vSide * cb - c.vForward * sb;
            c.yaw += yawRate * dt - bend;
            c.yaw -= c.yaw * t.autoAlign * handsOff * dt;
            c.yaw = Mathf.Clamp(c.yaw, -MaxYaw, MaxYaw);

            // Split velocity into nose direction and slide
            float cy = Mathf.Cos(c.yaw), sy = Mathf.Sin(c.yaw);
            float nose = vf * cy + vs * sy;
            float slide = vs * cy - vf * sy;

            // Grip turns part of the slide back into forward speed
            float grip = Mathf.Lerp(t.grip, t.airbrakeGrip, Mathf.Abs(swing));
            float kept = slide * Mathf.Exp(-grip * dt);
            float lost = slide * slide - kept * kept;
            if (nose > 0f) nose = Mathf.Sqrt(nose * nose + lost * t.slideRecovery);
            slide = kept;

            // Thrust, boost and drag
            bool pad = track.OnPad(c.s, c.x);
            if (pad) c.boost = t.boostTime;
            if (pad && !c.onPad) c.nitro += t.nitroFromPad;
            c.onPad = pad;
            // Sliding through a corner earns nitro; a small trickle stops the tank from staying empty
            if (Mathf.Abs(swing) > 0.3f && Mathf.Abs(slide) > t.nitroSlideSpeed) c.nitro += t.nitroFromSlide * dt;
            // Once lit it burns until the button is released or the tank is empty. It needs a small reserve to light.
            c.burning = input.nitro && c.nitro > (c.burning ? 0f : t.nitroMinimum);
            c.nitro = Mathf.Clamp01(c.nitro + (c.burning ? -1f / t.nitroTime : t.nitroTrickle) * dt);
            float push = Mathf.Clamp01(input.thrust) * t.thrust * power;
            if (c.boost > 0f) { push += t.boostThrust * (c.boost / t.boostTime); c.boost = Mathf.Max(0f, c.boost - dt); }
            if (c.burning) push += t.nitroThrust;
            float air = t.thrust / (t.topSpeed * t.topSpeed) * (1f - tow);
            push -= air * nose * Mathf.Abs(nose);
            push -= nose * t.coastDrag * (1f - Mathf.Clamp01(input.thrust));
            push -= nose * t.airbrakeDrag * (bl + br) * (Mathf.Min(bl, br) > 0.5f ? 1.8f : 1f);
            nose += push * dt;

            vf = nose * cy - slide * sy;
            vs = nose * sy + slide * cy;

            // Gravity still pulls a little on slopes and banks
            vf -= t.gravity * t.slopeEffect * f.forward.y * dt;
            vs -= t.gravity * t.bankEffect * f.right.y * dt;
            vf = Mathf.Max(0f, vf);

            // Move
            c.x += vs * dt;
            float next = c.s + vf / Mathf.Max(0.3f, 1f - f.curve * c.x) * dt;
            if (next >= track.Length) { next -= track.Length; c.lap++; }
            c.s = next;

            // Walls
            c.wallHit = 0f;
            float limit = Track.HalfWidth - CraftHalfWidth;
            if (Mathf.Abs(c.x) >= limit)
            {
                float side = Mathf.Sign(c.x);
                c.x = side * limit;
                float into = vs * side;
                if (into > 0f)
                {
                    c.wallHit = into;
                    if (into > 4f) c.nitro = Mathf.Max(0f, c.nitro - t.nitroWallLoss);
                    vs = -vs * t.wallBounce;
                    vf = Mathf.Max(vf * 0.45f, vf - into * t.wallImpactLoss);
                }
                vf -= vf * t.wallScrapeDrag * dt;
                if (c.yaw * side > 0f) c.yaw -= c.yaw * Mathf.Min(1f, 7f * dt);
            }

            // Hover spring. Hard bends press the craft down; crests let it rise.
            float target = Mathf.Clamp(t.hoverHeight - f.lift * vf * vf * 0.003f, 0.7f, 3.2f);
            c.vHover += ((target - c.h) * 90f - c.vHover * 11f) * dt;
            c.h += c.vHover * dt;

            c.vForward = vf; c.vSide = vs;
            state = c;
        }
    }
}
