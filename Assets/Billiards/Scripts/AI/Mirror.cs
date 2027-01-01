using System.Collections.Generic;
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
        /// <summary>
        /// Every way over one or two cushions, as rail numbers in the order they are hit.
        /// Rails: 0 = right, 1 = left, 2 = top, 3 = bottom.
        /// </summary>
        public static readonly int[][] Routes =
        {
            new[] { 0 }, new[] { 1 }, new[] { 2 }, new[] { 3 },
            new[] { 0, 1 }, new[] { 0, 2 }, new[] { 0, 3 }, new[] { 1, 0 }, new[] { 1, 2 }, new[] { 1, 3 },
            new[] { 2, 0 }, new[] { 2, 1 }, new[] { 2, 3 }, new[] { 3, 0 }, new[] { 3, 1 }, new[] { 3, 2 }
        };

        /// <summary>Where the target seems to be for a ball that is about to take the route: aim straight at it.</summary>
        public static Vector2 ImageOfTarget(int[] route, Vector2 target)
        {
            for (int i = route.Length - 1; i >= 0; i--) target = Reflect(route[i], target);
            return target;
        }

        /// <summary>Where a ball seems to have come from after taking the route.</summary>
        public static Vector2 ImageOfStart(int[] route, Vector2 start)
        {
            foreach (int rail in route) start = Reflect(rail, start);
            return start;
        }

        /// <summary>Start, bounces and end of the route. False if it would hit a pocket instead of a cushion.</summary>
        public static bool TryTrace(int[] route, Vector2 from, Vector2 to, List<Vector2> corners)
        {
            corners.Clear();
            corners.Add(from);
            for (int i = 0; i < route.Length; i++)
            {
                Vector2 next = to;
                for (int later = route.Length - 1; later > i; later--) next = Reflect(route[later], next);
                if (!TryBounce(route[i], corners[i], next, out Vector2 bounce)) return false;
                corners.Add(bounce);
            }
            corners.Add(to);
            return true;
        }

        private static Vector2 Reflect(int rail, Vector2 point)
        {
            // Ball centres turn back one radius in front of the cushion.
            float line = Line(rail);
            return IsShortRail(rail) ? new Vector2(2f * line - point.x, point.y) : new Vector2(point.x, 2f * line - point.y);
        }

        /// <summary>Where a ball going from one point to the other bounces. False if there is no cushion there.</summary>
        private static bool TryBounce(int rail, Vector2 from, Vector2 to, out Vector2 bounce)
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
