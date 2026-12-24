using UnityEngine;
using UnityEngine.InputSystem;

namespace HoverRacer
{
    /// Reads controller and keyboard together, so either works at any time.
    public static class PlayerInput
    {
        public static CraftInput Read() { return Read(true, Gamepad.current); }

        /// Only these: the keyboard or not, and one controller or none.
        public static CraftInput Read(bool keys, Gamepad pad)
        {
            var i = new CraftInput();
            i.steer = Keymap.Value(Act.SteerRight, keys, pad) - Keymap.Value(Act.SteerLeft, keys, pad);
            i.thrust = Keymap.Value(Act.Thrust, keys, pad) > 0.5f ? 1f : 0f;
            float both = Keymap.Value(Act.Brake, keys, pad);
            i.brakeLeft = Mathf.Max(both, Keymap.Value(Act.AirbrakeLeft, keys, pad));
            i.brakeRight = Mathf.Max(both, Keymap.Value(Act.AirbrakeRight, keys, pad));
            i.nitro = Keymap.Value(Act.Nitro, keys, pad) > 0.5f;
            if (pad != null)
            {
                float x = pad.leftStick.x.ReadValue(); // the stick always steers
                i.steer += Mathf.Sign(x) * x * x; // fine control near the centre
            }
            i.steer = Mathf.Clamp(i.steer, -1f, 1f);
            return i;
        }

        public static bool RestartPressed() { return Keymap.Pressed(Act.Restart); }

        /// Esc always works, so nobody can lock themselves out of the menu.
        public static bool PausePressed()
        {
            foreach (Gamepad g in Gamepad.all) if (g.startButton.wasPressedThisFrame && g != Gamepad.current) return true; // the second player's controller
            return Keymap.Pressed(Act.Pause) || EscPressed();
        }

        public static bool EscPressed() { return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame; }

        public static bool ClearPressed() { return Keyboard.current != null && Keyboard.current.deleteKey.wasPressedThisFrame; }

        public static bool BackPressed()
        {
            Keyboard k = Keyboard.current; Gamepad g = Gamepad.current;
            return (k != null && (k.escapeKey.wasPressedThisFrame || k.backspaceKey.wasPressedThisFrame)) || (g != null && g.buttonEast.wasPressedThisFrame);
        }

        public static bool AcceptPressed()
        {
            Keyboard k = Keyboard.current; Gamepad g = Gamepad.current;
            return (k != null && (k.enterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame))
                || (g != null && g.buttonSouth.wasPressedThisFrame);
        }

        /// Menu steps: x = left/right, y = up/down (+1 is down).
        public static Vector2Int MenuStep()
        {
            var v = new Vector2Int();
            Keyboard k = Keyboard.current; Gamepad g = Gamepad.current;
            if (k != null)
            {
                if (k.upArrowKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame) v.y--;
                if (k.downArrowKey.wasPressedThisFrame || k.sKey.wasPressedThisFrame) v.y++;
                if (k.leftArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame) v.x--;
                if (k.rightArrowKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame) v.x++;
            }
            if (g != null)
            {
                if (g.dpad.up.wasPressedThisFrame || g.leftStick.up.wasPressedThisFrame) v.y--;
                if (g.dpad.down.wasPressedThisFrame || g.leftStick.down.wasPressedThisFrame) v.y++;
                if (g.dpad.left.wasPressedThisFrame || g.leftStick.left.wasPressedThisFrame) v.x--;
                if (g.dpad.right.wasPressedThisFrame || g.leftStick.right.wasPressedThisFrame) v.x++;
            }
            return v;
        }
    }
}
