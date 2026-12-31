using UnityEngine;

namespace Billiards.Game
{
    /// <summary>The way of one ball across the table, reduced to the points where it changes direction.</summary>
    internal sealed class BallPath
    {
        private const int Capacity = 256;
        private const float StraightAngle = 0.4f; // degrees

        private readonly Vector2[] points = new Vector2[Capacity];

        public int Count { get; private set; }

        public Vector2 this[int index] => points[index];

        public void Clear()
        {
            Count = 0;
        }

        /// <summary>Adds a point. On a straight stretch this only moves the end of the line.</summary>
        public void Add(Vector2 point)
        {
            if (Count > 0 && point == points[Count - 1]) return;

            bool replacesLast = Count == Capacity || (Count >= 2 && IsStraight(points[Count - 2], points[Count - 1], point));
            if (replacesLast) Count--;
            points[Count] = point;
            Count++;
        }

        private static bool IsStraight(Vector2 a, Vector2 b, Vector2 c)
        {
            return Vector2.Angle(b - a, c - b) < StraightAngle;
        }
    }
}
