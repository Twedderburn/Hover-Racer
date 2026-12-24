using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;

namespace HoverRacer
{
    public enum Act { Thrust, Brake, SteerLeft, SteerRight, AirbrakeLeft, AirbrakeRight, Nitro, Restart, Pause }

    /// Which key or button does what. Every action has two keys and two controller buttons.
    public static class Keymap
    {
        public static readonly string[] Names = { "Thrust", "Brake", "Steer left", "Steer right", "Left airbrake", "Right airbrake", "Nitro", "Restart", "Pause" };
        public const int Slots = 4, None = -1; // slots 0 and 1 are keys, 2 and 3 are buttons
        static string Saved { get { return SelfCheck.Wanted ? "HoverRacer.Check.Keys" : "HoverRacer.Keys"; } }

        static readonly int[,] map = new int[Names.Length, Slots];

        static Keymap() { Reset(); }

        public static void Reset()
        {
            Set(Act.Thrust, Key.W, Key.UpArrow, GamepadButton.South);
            Set(Act.Brake, Key.S, Key.DownArrow);
            Set(Act.SteerLeft, Key.A, Key.None);
            Set(Act.SteerRight, Key.D, Key.None);
            Set(Act.AirbrakeLeft, Key.LeftArrow, Key.None, GamepadButton.LeftTrigger);
            Set(Act.AirbrakeRight, Key.RightArrow, Key.None, GamepadButton.RightTrigger);
            Set(Act.Nitro, Key.LeftShift, Key.Space, GamepadButton.RightShoulder, GamepadButton.East);
            Set(Act.Restart, Key.R, Key.None, GamepadButton.Select);
            Set(Act.Pause, Key.Escape, Key.None, GamepadButton.Start);
        }

        static void Set(Act a, Key one, Key two, GamepadButton? three = null, GamepadButton? four = null)
        {
            map[(int)a, 0] = one == Key.None ? None : (int)one;
            map[(int)a, 1] = two == Key.None ? None : (int)two;
            map[(int)a, 2] = three.HasValue ? (int)three.Value : None;
            map[(int)a, 3] = four.HasValue ? (int)four.Value : None;
        }

        public static int Get(Act a, int slot) { return map[(int)a, slot]; }

        /// Gives a key to an action. A key does one thing only, so it is taken from any other action: returns the name of that one, or null.
        public static string Bind(Act a, int slot, int code)
        {
            string loser = null;
            int first = slot < 2 ? 0 : 2;
            if (code != None)
                for (int i = 0; i < Names.Length; i++)
                    for (int s = first; s < first + 2; s++)
                        if (map[i, s] == code)
                        {
                            map[i, s] = None;
                            if (i != (int)a) loser = Names[i];
                        }
            map[(int)a, slot] = code;
            return loser;
        }

        public static void Load()
        {
            string[] p = PlayerPrefs.GetString(Saved, "").Split(',');
            if (p.Length != map.Length) return;
            for (int i = 0; i < p.Length; i++)
            {
                int code;
                bool good = int.TryParse(p[i], out code) && (code == None || (i % Slots < 2 ? Enum.IsDefined(typeof(Key), code) : Enum.IsDefined(typeof(GamepadButton), code)));
                if (!good) { Reset(); return; }
                map[i / Slots, i % Slots] = code;
            }
        }

        public static void Save()
        {
            var p = new string[map.Length];
            for (int i = 0; i < p.Length; i++) p[i] = map[i / Slots, i % Slots].ToString();
            PlayerPrefs.SetString(Saved, string.Join(",", p));
            PlayerPrefs.Save();
        }

        static ButtonControl Control(int a, int slot) { return Control(a, slot, Gamepad.current); }

        static ButtonControl Control(int a, int slot, Gamepad pad)
        {
            int code = map[a, slot];
            if (code == None) return null;
            if (slot < 2) return Keyboard.current != null ? Keyboard.current[(Key)code] : null;
            return pad != null ? pad[(GamepadButton)code] : null;
        }

        /// 0 to 1. Triggers can be pressed part of the way.
        public static float Value(Act a) { return Value(a, true, Gamepad.current); }

        public static float Value(Act a, bool keys, Gamepad pad)
        {
            float v = 0f;
            for (int s = keys ? 0 : 2; s < Slots; s++)
            {
                ButtonControl b = Control((int)a, s, pad);
                if (b != null) v = Mathf.Max(v, b.ReadValue());
            }
            return v;
        }

        public static bool Held(Act a) { return Value(a) > 0.5f; }

        public static bool Pressed(Act a)
        {
            for (int s = 0; s < Slots; s++)
            {
                ButtonControl b = Control((int)a, s);
                if (b != null && b.wasPressedThisFrame) return true;
            }
            return false;
        }

        /// The key or button that went down in this frame, or None.
        public static int Heard(bool button)
        {
            if (!button)
            {
                if (Keyboard.current != null)
                    foreach (KeyControl k in Keyboard.current.allKeys)
                        if (k != null && k.wasPressedThisFrame) return (int)k.keyCode;
                return None;
            }
            if (Gamepad.current != null)
                foreach (GamepadButton g in Enum.GetValues(typeof(GamepadButton)))
                    if (Gamepad.current[g].wasPressedThisFrame) return (int)g;
            return None;
        }

        public static string Label(Act a, int slot)
        {
            int code = map[(int)a, slot];
            if (code == None) return "";
            if (slot < 2)
            {
                var k = (Key)code;
                switch (k)
                {
                    case Key.UpArrow: return "Up";
                    case Key.DownArrow: return "Down";
                    case Key.LeftArrow: return "Left";
                    case Key.RightArrow: return "Right";
                    case Key.LeftShift: return "Left Shift";
                    case Key.RightShift: return "Right Shift";
                    case Key.Escape: return "Esc";
                    case Key.Space: return "Space";
                }
                string s = Keyboard.current != null ? Keyboard.current[k].displayName : null; // follows the keyboard's own layout
                return string.IsNullOrEmpty(s) ? k.ToString() : s;
            }
            switch ((GamepadButton)code)
            {
                case GamepadButton.South: return "A / Cross";
                case GamepadButton.East: return "B / Circle";
                case GamepadButton.West: return "X / Square";
                case GamepadButton.North: return "Y / Triangle";
                case GamepadButton.LeftShoulder: return "LB / L1";
                case GamepadButton.RightShoulder: return "RB / R1";
                case GamepadButton.LeftTrigger: return "LT / L2";
                case GamepadButton.RightTrigger: return "RT / R2";
                case GamepadButton.LeftStick: return "Left stick click";
                case GamepadButton.RightStick: return "Right stick click";
                case GamepadButton.Select: return "View / Share";
                case GamepadButton.Start: return "Menu / Options";
                case GamepadButton.DpadUp: return "D-pad up";
                case GamepadButton.DpadDown: return "D-pad down";
                case GamepadButton.DpadLeft: return "D-pad left";
                case GamepadButton.DpadRight: return "D-pad right";
            }
            return ((GamepadButton)code).ToString();
        }
    }
}
