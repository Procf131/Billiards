using System.Collections.Generic;
using UnityEngine;

namespace Billiards.EditorTools
{
    public static class Curves
    {
        /// <summary>A smooth curve through all the points (Catmull-Rom), with this many steps between two of them.</summary>
        public static Vector3[] Through(Vector3[] points, int steps)
        {
            var curve = new List<Vector3> { points[0] };
            for (int i = 0; i < points.Length - 1; i++)
            {
                Vector3 before = points[Mathf.Max(i - 1, 0)];
                Vector3 after = points[Mathf.Min(i + 2, points.Length - 1)];
                for (int step = 1; step <= steps; step++) curve.Add(Blend(before, points[i], points[i + 1], after, step / (float)steps));
            }
            return curve.ToArray();
        }

        /// <summary>
        /// Straight bones that only bend at the joints: three points for every joint in between, rounded over this
        /// distance to both sides.
        /// </summary>
        public static Vector3[] Bones(Vector3[] joints, float rounding)
        {
            var points = new List<Vector3> { joints[0] };
            for (int i = 1; i < joints.Length - 1; i++)
            {
                Vector3 before = joints[i] + (joints[i - 1] - joints[i]).normalized * rounding;
                Vector3 after = joints[i] + (joints[i + 1] - joints[i]).normalized * rounding;
                points.Add(before);
                points.Add((before + after) * 0.25f + joints[i] * 0.5f);
                points.Add(after);
            }
            points.Add(joints[joints.Length - 1]);
            return points.ToArray();
        }

        private static Vector3 Blend(Vector3 before, Vector3 from, Vector3 to, Vector3 after, float t)
        {
            return 0.5f * (2f * from + (to - before) * t
                + (2f * before - 5f * from + 4f * to - after) * (t * t)
                + (3f * from - before - 3f * to + after) * (t * t * t));
        }
    }
}
