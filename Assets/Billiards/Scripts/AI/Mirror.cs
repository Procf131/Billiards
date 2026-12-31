using Billiards.Core;
using UnityEngine;

namespace Billiards.AI
{
    /// <summary>
    /// The four cushions as mirrors: a ball that bounces off a cushion seems to come from behind it. Real
    /// cushions are not perfect mirrors, so every shot planned with this needs to be corrected by simulation.
    /// </summary>
    public static class Mirror
    {
        public const int Count = 4;

        /// <summary>Mirror image of a ball centre. Rails: 0 = right, 1 = left, 2 = top, 3 = bottom.</summary>
        public static Vector2 Reflect(int rail, Vector2 point)
        {
            // Ball centres turn back one radius in front of the cushion.
            float line = Line(rail);
            return IsShortRail(rail) ? new Vector2(2f * line - point.x, point.y) : new Vector2(point.x, 2f * line - point.y);
        }

        /// <summary>Where a ball going from one point to the other bounces. False if there is no cushion there.</summary>
        public static bool TryBounce(int rail, Vector2 from, Vector2 to, out Vector2 bounce)
        {
            Vector2 image = Reflect(rail, to);
            float distance = IsShortRail(rail) ? image.x - from.x : image.y - from.y;
            float needed = IsShortRail(rail) ? Line(rail) - from.x : Line(rail) - from.y;
            bounce = from;
            if (Mathf.Abs(distance) < 0.001f) return false;

            bounce = from + (image - from) * (needed / distance);
            return IsOnCushion(rail, bounce);
        }

        private static bool IsShortRail(int rail)
        {
            return rail < 2;
        }

        private static float Line(int rail)
        {
            float half = (IsShortRail(rail) ? Table.Spec.HalfLength : Table.Spec.HalfWidth) - Table.Spec.BallRadius;
            return rail % 2 == 0 ? half : -half;
        }

        /// <summary>The cushions stop at the pockets.</summary>
        private static bool IsOnCushion(int rail, Vector2 bounce)
        {
            float cornerGap = Table.Spec.CornerMouth / Mathf.Sqrt(2f);
            if (IsShortRail(rail)) return Mathf.Abs(bounce.y) < Table.Spec.HalfWidth - cornerGap;

            float x = Mathf.Abs(bounce.x);
            return x < Table.Spec.HalfLength - cornerGap && x > Table.Spec.SideMouth * 0.5f;
        }
    }
}
