using Billiards.Core;
using UnityEngine;

namespace Billiards.Rules
{
    /// <summary>
    /// Places balls by what they are supposed to do ("lined up with that pocket", "just in front of it") instead of
    /// by trial and error. Everything is on the pool table.
    /// </summary>
    internal static class LayoutMath
    {
        // Pocket indices of TableGeometry. Seen from above with the head string on the left.
        public const int TopLeft = 0;
        public const int TopMiddle = 1;
        public const int TopRight = 2;
        public const int BottomRight = 3;
        public const int BottomMiddle = 4;
        public const int BottomLeft = 5;

        // Touching balls keep this much air between them, so that rounding never makes them overlap. In diameters.
        private const float TouchGap = 1.0002f;

        // A ball this far from the edge of a hole lies safely, but the lightest touch drops it. Metres.
        private const float JawGap = 0.004f;

        private static readonly TableSpec Pool = TableSpec.Pool;

        public static Vector2 PocketAt(int pocket)
        {
            return Pool.Geometry.Pockets[pocket].Center;
        }

        /// <summary>A ball that hangs in front of a pocket.</summary>
        public static Vector2 InJaws(int pocket)
        {
            Pocket hole = Pool.Geometry.Pockets[pocket];
            Vector2 outOfTheHole = hole.IsCorner
                ? new Vector2(-Mathf.Sign(hole.Center.x), -Mathf.Sign(hole.Center.y)).normalized
                : new Vector2(0f, -Mathf.Sign(hole.Center.y));
            return hole.Center + outOfTheHole * (hole.Radius + Pool.BallRadius + JawGap);
        }

        /// <summary>The ball touching this one on the side facing the target. Pushed from behind, it goes there.</summary>
        public static Vector2 TouchingTowards(Vector2 ball, Vector2 target)
        {
            return ball + (target - ball).normalized * (Pool.BallDiameter * TouchGap);
        }

        /// <summary>Where a ball has to be when it hits this one, to send it to the target.</summary>
        public static Vector2 ContactFor(Vector2 ball, Vector2 target)
        {
            return ball - (target - ball).normalized * Pool.BallDiameter;
        }

        /// <summary>A cue ball that has to play this cut to send the ball to the target.</summary>
        /// <param name="cutDegrees">0 = straight. Positive comes from the right-hand side of the pot line.</param>
        /// <param name="distance">How far the cue ball runs until it hits the ball.</param>
        public static Vector2 CueBallFor(Vector2 ball, Vector2 target, float cutDegrees, float distance)
        {
            Vector2 stroke = Rotate((target - ball).normalized, cutDegrees);
            return ContactFor(ball, target) - stroke * distance;
        }

        /// <summary>A point on the way from one to the other, moved sideways. Positive is to the left.</summary>
        public static Vector2 OnTheWay(Vector2 from, Vector2 to, float distance, float sideways = 0f)
        {
            Vector2 ahead = (to - from).normalized;
            return from + ahead * distance + new Vector2(-ahead.y, ahead.x) * sideways;
        }

        /// <summary>Where a target seems to lie for a ball that goes off the long cushion at this side first.</summary>
        /// <param name="side">1 = top cushion, -1 = bottom cushion.</param>
        public static Vector2 MirroredAtLongCushion(Vector2 target, float side)
        {
            float cushion = side * (Pool.HalfWidth - Pool.BallRadius);
            return new Vector2(target.x, 2f * cushion - target.y);
        }

        private static Vector2 Rotate(Vector2 vector, float degrees)
        {
            float cos = Mathf.Cos(degrees * Mathf.Deg2Rad);
            float sin = Mathf.Sin(degrees * Mathf.Deg2Rad);
            return new Vector2(vector.x * cos - vector.y * sin, vector.x * sin + vector.y * cos);
        }
    }
}
