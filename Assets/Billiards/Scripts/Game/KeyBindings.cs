using UnityEngine;
using UnityEngine.InputSystem;

namespace Billiards.Game
{
    /// <summary>Reads the keys the player has assigned to actions in KeyMap.</summary>
    internal static class KeyBindings
    {
        /// <summary>Escape is not in KeyMap: it always means back.</summary>
        public static bool CancelShot => Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;

        /// <summary>Fixed like Escape: Enter always means yes.</summary>
        public static bool Accept => Keyboard.current != null && Keyboard.current.enterKey.wasPressedThisFrame;

        /// <summary>+1 = next pocket clockwise, -1 = previous, 0 = no key pressed.</summary>
        public static int PocketStep =>
            (WasPressed(GameAction.NextPocket) ? 1 : 0) - (WasPressed(GameAction.PreviousPocket) ? 1 : 0);

        /// <summary>Held spin keys: x = right, y = follow.</summary>
        public static Vector2 SpinNudge => new Vector2(
            Axis(GameAction.SpinLeft, GameAction.SpinRight),
            Axis(GameAction.Draw, GameAction.Follow));

        public static bool IsHeld(GameAction action)
        {
            return Keyboard.current != null && Keyboard.current[KeyMap.KeyOf(action)].isPressed;
        }

        public static bool WasPressed(GameAction action)
        {
            return Keyboard.current != null && Keyboard.current[KeyMap.KeyOf(action)].wasPressedThisFrame;
        }

        /// <summary>-1, 0 or +1, depending on which of the two keys is held.</summary>
        public static float Axis(GameAction minus, GameAction plus)
        {
            return (IsHeld(plus) ? 1f : 0f) - (IsHeld(minus) ? 1f : 0f);
        }
    }
}
