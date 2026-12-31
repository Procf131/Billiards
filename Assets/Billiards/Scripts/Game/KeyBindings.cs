using UnityEngine;
using UnityEngine.InputSystem;

namespace Billiards.Game
{
    /// <summary>Every keyboard control of the game loop in one place.</summary>
    internal static class KeyBindings
    {
        public static bool FineAim => IsHeld(Key.LeftShift) || IsHeld(Key.RightShift);
        public static bool CancelShot => WasPressed(Key.Escape);
        public static bool ClearSpin => IsHeld(Key.X);
        public static bool SwitchView => WasPressed(Key.V);

        /// <summary>Held in Sights: look at the layout from above.</summary>
        public static bool Peek => IsHeld(Key.Tab);
        public static bool ToggleAimLines => WasPressed(Key.G);
        public static bool ToggleSafety => WasPressed(Key.F);
        public static bool TogglePushOut => WasPressed(Key.P);

        /// <summary>+1 = next pocket clockwise, -1 = previous, 0 = no key pressed.</summary>
        public static int CyclePocket => (WasPressed(Key.E) ? 1 : 0) - (WasPressed(Key.Q) ? 1 : 0);

        /// <summary>Held spin keys: x = right, y = follow.</summary>
        public static Vector2 SpinNudge => new Vector2(
            Axis(Key.A, Key.LeftArrow, Key.D, Key.RightArrow),
            Axis(Key.S, Key.DownArrow, Key.W, Key.UpArrow));

        private static float Axis(Key minusA, Key minusB, Key plusA, Key plusB)
        {
            float plus = IsHeld(plusA) || IsHeld(plusB) ? 1f : 0f;
            float minus = IsHeld(minusA) || IsHeld(minusB) ? 1f : 0f;
            return plus - minus;
        }

        private static bool IsHeld(Key key)
        {
            return Keyboard.current != null && Keyboard.current[key].isPressed;
        }

        private static bool WasPressed(Key key)
        {
            return Keyboard.current != null && Keyboard.current[key].wasPressedThisFrame;
        }
    }
}
