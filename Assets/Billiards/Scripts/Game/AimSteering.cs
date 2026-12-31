using UnityEngine;

namespace Billiards.Game
{
    /// <summary>
    /// The aim angle and how the mouse moves it. In top-down view the cue follows the mouse, but fine
    /// aiming or the other view can leave the two apart. Then the cue never jumps: it only catches up
    /// while the mouse moves. Angles are in degrees, counter-clockwise from +x.
    /// </summary>
    internal sealed class AimSteering
    {
        private enum FirstReading
        {
            Snap,
            KeepAim,
            Done
        }

        private float aimAngle;
        private float mouseAngle;
        private FirstReading firstReading;

        public Vector2 Direction
        {
            get
            {
                float radians = aimAngle * Mathf.Deg2Rad;
                return new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
            }
        }

        /// <summary>New turn: use this direction until the mouse is read, then point at the mouse.</summary>
        public void Begin(Vector2 direction)
        {
            aimAngle = AngleOf(direction);
            firstReading = FirstReading.Snap;
        }

        /// <summary>The mouse went elsewhere (HUD, other view, drag for power): keep the aim when it comes back.</summary>
        public void LoseMouse()
        {
            firstReading = FirstReading.KeepAim;
        }

        /// <param name="toMouse">From the cue ball to the mouse, in table space.</param>
        /// <param name="scale">1 = follow the mouse, less = fine aim.</param>
        /// <param name="catchUp">Share of the gap between cue and mouse to close now, 0..1.</param>
        public void FollowMouse(Vector2 toMouse, float scale, float catchUp)
        {
            float newMouseAngle = AngleOf(toMouse);
            if (firstReading == FirstReading.Snap) aimAngle = newMouseAngle;
            if (firstReading == FirstReading.Done)
            {
                aimAngle += Mathf.DeltaAngle(mouseAngle, newMouseAngle) * scale;
                aimAngle = Mathf.LerpAngle(aimAngle, newMouseAngle, catchUp);
            }

            mouseAngle = newMouseAngle;
            firstReading = FirstReading.Done;
        }

        public void Turn(float degrees)
        {
            aimAngle += degrees;
            LoseMouse();
        }

        private static float AngleOf(Vector2 direction)
        {
            return Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        }
    }
}
