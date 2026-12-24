using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HoverRacer
{
    /// Who holds what when two people play on one computer.
    public static class Seats
    {
        public enum Plan { KeysAndPad, TwoPads, OneKeyboard }

        static readonly string[] Names = { "Keyboard and controller", "Two controllers", "One keyboard" };
        public static Plan Now { get; private set; }

        public static string Name { get { return Names[(int)Now]; } }

        static bool Works(Plan p) { return p == Plan.OneKeyboard || Gamepad.all.Count >= (p == Plan.TwoPads ? 2 : 1); }

        /// The best plan for what is plugged in.
        public static void Pick()
        {
            Now = Works(Plan.TwoPads) ? Plan.TwoPads : Works(Plan.KeysAndPad) ? Plan.KeysAndPad : Plan.OneKeyboard;
        }

        /// The next plan that works with what is plugged in.
        public static void Step(int by)
        {
            if (by == 0) return;
            do Now = (Plan)(((int)Now + by + 3) % 3); while (!Works(Now));
        }

        public static bool Choice { get { return Gamepad.all.Count > 0; } }

        // One keyboard: the first player has the left side, the second one the right side.
        // Order: thrust, brake, steer left, steer right, left airbrake, right airbrake, nitro
        static readonly Key[][] Shared =
        {
            new[] { Key.W, Key.S, Key.A, Key.D, Key.F, Key.G, Key.Space },
            new[] { Key.UpArrow, Key.DownArrow, Key.LeftArrow, Key.RightArrow, Key.Comma, Key.Period, Key.Slash }
        };
        static readonly string[][] SharedNames = { new[] { "W", "S", "A", "D", "F", "G", "Space" }, new[] { "Up", "Down", "Left", "Right", ",", ".", "/" } };

        static Gamepad Pad(int seat)
        {
            int n = Now == Plan.TwoPads ? seat : 0;
            return n < Gamepad.all.Count ? Gamepad.all[n] : null;
        }

        static bool Keys(int seat) { return Now == Plan.OneKeyboard || Now == Plan.KeysAndPad && seat == 0; }

        public static CraftInput Read(int seat)
        {
            if (Now != Plan.OneKeyboard) return PlayerInput.Read(Keys(seat), Keys(seat) ? null : Pad(seat));
            var i = new CraftInput();
            Keyboard k = Keyboard.current;
            if (k == null) return i;
            Key[] m = Shared[seat];
            float both = k[m[1]].ReadValue();
            i.thrust = k[m[0]].ReadValue();
            i.steer = k[m[3]].ReadValue() - k[m[2]].ReadValue();
            i.brakeLeft = Mathf.Max(both, k[m[4]].ReadValue());
            i.brakeRight = Mathf.Max(both, k[m[5]].ReadValue());
            i.nitro = k[m[6]].isPressed;
            return i;
        }

        /// The key caps for the set-up screen: what it does and what to press.
        public static List<string> Help(int seat)
        {
            var list = new List<string>();
            if (Now == Plan.OneKeyboard)
            {
                string[] n = SharedNames[seat];
                list.AddRange(new[] { "Thrust", n[0], "", "Brake", n[1], "", "Steer", n[2], n[3], "Airbrakes", n[4], n[5], "Nitro", n[6], "" });
                return list;
            }
            int at = Keys(seat) ? 0 : 2;
            list.AddRange(new[] { "Thrust", Label(Act.Thrust, at), "" });
            if (at == 0) list.AddRange(new[] { "Brake", Label(Act.Brake, at), "", "Steer", Label(Act.SteerLeft, at), Label(Act.SteerRight, at) });
            else list.AddRange(new[] { "Brake", Label(Act.AirbrakeLeft, at), Label(Act.AirbrakeRight, at), "Steer", "Left stick", "" });
            list.AddRange(new[] { "Airbrakes", Label(Act.AirbrakeLeft, at), Label(Act.AirbrakeRight, at), "Nitro", Label(Act.Nitro, at), "" });
            return list;
        }

        static string Label(Act a, int slot)
        {
            string s = Keymap.Label(a, slot);
            return s != "" ? s : Keymap.Label(a, slot + 1);
        }
    }

    /// The second player's half of the screen.
    public class SecondView
    {
        public readonly Camera camera;
        public readonly Racer racer;
        public readonly Dials dials = new Dials();
        public readonly LapRecorder laps;
        public ChaseView chase = new ChaseView();
        public float message;
        public string messageText = "";
        public bool over;

        public void Say(string text) { messageText = text; message = 3f; }

        public SecondView(Camera first, Racer racer, float trackLength)
        {
            this.racer = racer;
            laps = new LapRecorder(trackLength, null);
            GameObject g = Object.Instantiate(first.gameObject, first.transform.parent);
            g.name = "Second camera";
            Object.Destroy(g.GetComponent<AudioListener>());
            camera = g.GetComponent<Camera>();
            first.rect = new Rect(0f, 0.5f, 1f, 0.5f);
            camera.rect = new Rect(0f, 0f, 1f, 0.5f);
            chase.Reset(racer.sim.state);
        }

        public void Close(Camera first)
        {
            if (first != null) first.rect = new Rect(0f, 0f, 1f, 1f);
            if (camera != null) Object.Destroy(camera.gameObject);
        }
    }

    /// The chase camera. It follows the road surface, so loops stay readable.
    public class ChaseView
    {
        public float shake;
        float x, yaw;

        public void Reset(CraftState c) { x = c.x; yaw = 0f; shake = 0f; }

        /// low: half a screen. The angle opens up less there, or the sides would stretch.
        public void Follow(Camera cam, Track track, CraftState now, float s, float atX, float atYaw, bool low, float dt)
        {
            x = Mathf.Lerp(x, atX, 1f - Mathf.Exp(-7f * dt));
            yaw = Mathf.Lerp(yaw, atYaw, 1f - Mathf.Exp(-5f * dt));
            shake = Mathf.MoveTowards(shake, 0f, dt * 2.5f);
            TrackFrame back = track.Sample(s - 9f), here = track.Sample(s), ahead = track.Sample(s + 22f);
            Vector3 jolt = Random.insideUnitSphere * (shake * 0.5f);
            float edge = Track.HalfWidth - 0.5f;
            cam.transform.position = back.pos + back.right * Mathf.Clamp(x - Mathf.Sin(yaw) * 7f, -edge, edge) + back.up * 4.2f + jolt;
            Vector3 aim = ahead.pos + ahead.right * (x + Mathf.Sin(yaw) * 14f) + ahead.up * 1.8f;
            cam.transform.rotation = Quaternion.LookRotation(aim - cam.transform.position, here.up);
            // The view opens up with speed: 52 degrees standing still, about 88 at top speed, more on boost and nitro
            float rush = Mathf.Clamp01(now.Speed / 140f);
            float fov = Mathf.Min(118f, (52f + 36f * rush * rush + 12f * Mathf.Clamp01(now.boost) + (now.burning ? 6f : 0f)) * Options.ViewScale);
            if (low) fov = 56f + Mathf.Max(0f, fov - 52f) * 0.42f; // 56 keeps the car in the picture on the grid
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, fov, 1f - Mathf.Exp(-5f * dt));
        }
    }

    /// The name this computer shows to others on the network.
    public static class Nickname
    {
        const string NameKey = "HoverRacer.Name";
        static string typed;

        public static bool Typing { get { return typed != null; } }

        /// Starts as a made-up name. The name of the Windows account is never used.
        public static string Now
        {
            get
            {
                if (typed != null) return typed;
                string s = PlayerPrefs.GetString(NameKey, "");
                if (s == "") PlayerPrefs.SetString(NameKey, s = "Driver " + new System.Random().Next(10, 100));
                return s;
            }
        }

        public static void Edit()
        {
            if (Typing || Keyboard.current == null) return;
            typed = "";
            Keyboard.current.onTextInput += Hear;
        }

        static void Hear(char c) { if (typed != null && typed.Length < 12 && c > ' ' - 1 && c < 127) typed = typed + c; }

        /// True when the typing has just ended.
        public static bool Work()
        {
            Keyboard k = Keyboard.current;
            if (k == null) return false;
            if (k.backspaceKey.wasPressedThisFrame && typed.Length > 0) typed = typed.Substring(0, typed.Length - 1);
            bool keep = k.enterKey.wasPressedThisFrame, stop = k.escapeKey.wasPressedThisFrame;
            if (!keep && !stop) return false;
            k.onTextInput -= Hear;
            if (keep && typed.Trim() != "") PlayerPrefs.SetString(NameKey, Lan.Clean(typed));
            typed = null;
            return true;
        }
    }
}
