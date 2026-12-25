using UnityEngine;
using UnityEngine.InputSystem;

namespace HoverRacer
{
    /// The first drive: six things to try, alone on the road. Each one waits until the player has done it.
    public class Lesson
    {
        public enum Part { Thrust, Steer, Airbrakes, Brake, Pad, Nitro, Ready }

        const string TaughtKey = "HoverRacer.Taught";
        /// True once the lesson is finished or skipped, so it is only offered on the first launch.
        public static bool Taught
        {
            get { return PlayerPrefs.GetInt(Key, 0) == 1; }
            set { PlayerPrefs.SetInt(Key, value ? 1 : 0); PlayerPrefs.Save(); }
        }
        /// The self-check has its own mark, so it never touches the player's.
        static string Key { get { return SelfCheck.Wanted ? TaughtKey + ".Check" : TaughtKey; } }

        const float GoSpeed = 300f, SlowSpeed = 150f; // km/h on the dial
        const float SteerTime = 0.5f, AirbrakeTime = 0.6f, BurnTime = 1.2f, Pause = 1.1f, Goodbye = 2.6f;

        readonly HoverSim sim;
        readonly Track track;
        readonly Sounds sounds;
        readonly float rate;
        float left, right, burned, rest, shown;
        bool good, pad;

        public Part Now { get; private set; }
        public bool Over { get; private set; }
        public float Done { get; private set; }

        public Lesson(HoverSim sim, Track track, Sounds sounds, float rate)
        {
            this.sim = sim; this.track = track; this.sounds = sounds; this.rate = rate;
            sounds.Teach(Now);
        }

        float Dial { get { return sim.state.Speed * 3.6f * rate; } }

        /// Runs after the physics, once a frame.
        public void Step(CraftInput input, float dt)
        {
            Gamepad g = Gamepad.current;
            if (g != null && (g.leftStick.ReadValue().magnitude > 0.4f || g.buttonSouth.isPressed || g.leftTrigger.isPressed || g.rightTrigger.isPressed)) pad = true;
            if (Keyboard.current != null && Keyboard.current.anyKey.isPressed) pad = false;
            shown += dt;

            if (good)
            {
                rest -= dt;
                if (rest <= 0f) Next();
                return;
            }
            float swing = input.brakeRight - input.brakeLeft;
            switch (Now)
            {
                case Part.Thrust: Done = Dial / GoSpeed; break;
                case Part.Steer: Done = Both(input.steer, SteerTime, dt); break;
                case Part.Airbrakes: Done = Both(swing, AirbrakeTime, dt); break;
                case Part.Brake:
                    // Only the brake counts: rolling to a stop does not
                    if (Mathf.Min(input.brakeLeft, input.brakeRight) > 0.5f) left += dt;
                    Done = Mathf.Min(left / 0.5f, Mathf.InverseLerp(GoSpeed + 100f, SlowSpeed, Dial));
                    break;
                case Part.Pad: Done = sim.state.onPad ? 1f : 0f; break;
                case Part.Nitro:
                    if (sim.state.burning) burned += dt;
                    else if (sim.state.nitro < 0.3f) Fill(); // let go too early: another try
                    Done = burned / BurnTime;
                    break;
                case Part.Ready: Over = shown > Goodbye; return;
            }
            Done = Mathf.Clamp01(Done);
            if (Done < 1f) return;
            good = true; rest = Pause;
            sounds.Accept();
        }

        /// Half of the step for each side.
        float Both(float value, float time, float dt)
        {
            if (value < -0.4f) left += dt;
            if (value > 0.4f) right += dt;
            return 0.5f * Mathf.Clamp01(left / time) + 0.5f * Mathf.Clamp01(right / time);
        }

        void Fill() { sim.state.nitro = 1f; }

        void Next()
        {
            Now++;
            good = false; left = right = burned = shown = Done = 0f;
            if (Now == Part.Nitro) Fill();
            sounds.Teach(Now);
        }

        // ---- What the player sees ----

        static readonly string[] Titles = { "Hold to go", "Steer left, then right", "Turn harder with the airbrakes", "Slow down for corners", "Drive over a boost pad", "Burn your nitro", "You are ready" };

        public void Draw(float w)
        {
            float y = 190f, a = Mathf.Clamp01(shown * 4f);
            bool ready = Now == Part.Ready;
            string title = good ? "Good" : Titles[(int)Now];
            string big = title.ToUpperInvariant();
            float wide = Mathf.Max(760f, Tape.Width(true, big, 34f) + 120f), x = w * 0.5f;
            Tape.Box(x - wide * 0.5f, y - 48f, wide, ready ? 96f : 196f, new Color(0.03f, 0.03f, 0.04f, 0.78f * a), 14f);
            Tape.Show(big, x, y - 17f, 34f, good || ready ? Tape.Light[2] : Tape.Cream, 1);
            if (ready) return;

            if (Now == Part.Pad) PadHint(x, y + 72f);
            else Caps(x, y + 72f);

            // One slanted bar for each step, like the start lights
            const int steps = (int)Part.Ready;
            float gap = 10f, bar = (wide - 80f - gap * (steps - 1)) / steps, bx = x - wide * 0.5f + 40f;
            for (int i = 0; i < steps; i++, bx += bar + gap)
            {
                Tape.Box(bx, y + 122f, bar, 9f, Tape.Fade(Tape.Cream, 0.22f));
                float full = i < (int)Now ? 1f : i == (int)Now ? Done : 0f;
                if (full > 0f) Tape.Box(bx, y + 122f, bar * full, 9f, Tape.Light[Mathf.Min(i, 4)]);
            }
        }

        /// The player's own keys for this step.
        void Caps(float x, float y)
        {
            switch (Now)
            {
                case Part.Thrust: Row(x, y, Name(Act.Thrust), "or", Second(Act.Thrust)); break;
                case Part.Steer:
                    if (pad) Row(x, y, "Left stick", "", "");
                    else Row(x, y, Name(Act.SteerLeft), "then", Name(Act.SteerRight));
                    break;
                case Part.Airbrakes: Row(x, y, Name(Act.AirbrakeLeft), "then", Name(Act.AirbrakeRight)); break;
                case Part.Brake:
                    if (pad) Row(x, y, Name(Act.AirbrakeLeft), "with", Name(Act.AirbrakeRight));
                    else Row(x, y, Name(Act.Brake), "or", Second(Act.Brake));
                    break;
                case Part.Nitro: Row(x, y, Name(Act.Nitro), "or", Second(Act.Nitro)); break;
            }
        }

        string Name(Act a)
        {
            string first = Keymap.Label(a, pad ? 2 : 0);
            return first != "" ? first : Keymap.Label(a, pad ? 3 : 1);
        }

        string Second(Act a)
        {
            string second = Keymap.Label(a, pad ? 3 : 1);
            return second == Name(a) ? "" : second;
        }

        static void Row(float x, float y, string one, string word, string two)
        {
            const float size = 19f, gap = 18f;
            word = word.ToUpperInvariant();
            float a = Tape.KeyWidth(one, size), b = two == "" ? 0f : Tape.KeyWidth(two, size), m = two == "" ? 0f : Tape.Width(false, word, size) + gap * 2f;
            float at = x - (a + m + b) * 0.5f;
            Tape.Key(one, at, y, size, true);
            if (two == "") return;
            Tape.Text(word, at + a + gap, y - size * 0.5f, size, Tape.Cream);
            Tape.Key(two, at + a + m, y, size, true);
        }

        /// The next pad down the road. Of two side by side, the one that is closer to the car.
        public static BoostPad NextPad(Track track, CraftState c)
        {
            BoostPad best = track.pads[0];
            float far = float.MaxValue;
            foreach (BoostPad p in track.pads)
            {
                float d = Mathf.Repeat(p.s - c.s, track.Length);
                bool beside = Mathf.Abs(d - far) < 1f && Mathf.Abs(p.x - c.x) < Mathf.Abs(best.x - c.x);
                if (d < far - 1f || beside) { far = d; best = p; }
            }
            return best;
        }

        /// Where the next pad is: how far, and which way to move.
        void PadHint(float x, float y)
        {
            BoostPad next = NextPad(track, sim.state);
            float far = Mathf.Repeat(next.s - sim.state.s, track.Length), side = next.x;
            float off = side - sim.state.x;
            string text = Mathf.Max(0, Mathf.RoundToInt(far / 10f) * 10) + " m";
            text = text.ToUpperInvariant();
            float half = Tape.Width(true, text, 26f) * 0.5f;
            Tape.Show(text, x, y - 13f, 26f, Tape.Cream, 1);
            if (Mathf.Abs(off) <= BoostPad.HalfWidth) return;
            float push = Mathf.Repeat(shown * 1.6f, 1f) * 16f;
            if (off < 0f) for (int i = 0; i < 3; i++) Display.Arrow(x - half - 50f - i * 34f - push, y, 40f, 0f, Tape.Light[2]);
            else for (int i = 0; i < 3; i++) Display.Arrow(x + half + 50f + i * 34f + push, y, 40f, 180f, Tape.Light[2]);
        }
    }
}
