using System;
using UnityEngine;

namespace Billiards.EditorTools
{
    /// <summary>Reusable solids and circle maths on top of <see cref="MeshBuilder"/>.</summary>
    public static class Shapes
    {
        private static readonly Vector3[] BoxFaces =
        {
            Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back
        };

        /// <summary>Unit vector at an angle counter-clockwise from +x.</summary>
        public static Vector2 OnCircle(float degrees)
        {
            float radians = degrees * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
        }

        /// <summary>Evenly spaced angles including both ends, at most maxStep degrees apart.</summary>
        public static float[] Angles(float from, float to, float maxStep)
        {
            int steps = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(to - from) / maxStep));
            var angles = new float[steps + 1];
            for (int i = 0; i <= steps; i++) angles[i] = Mathf.Lerp(from, to, i / (float)steps);
            return angles;
        }

        /// <summary>Adds a box whose bottom can be narrower or wider than its top.</summary>
        /// <param name="uvAt">Texture coordinate for a position and the face normal.</param>
        public static void AddBox(this MeshBuilder builder, Vector3 center, Vector3 size,
            Func<Vector3, Vector3, Vector2> uvAt, float bottomScale = 1f)
        {
            foreach (Vector3 face in BoxFaces)
            {
                var side = new Vector3(face.y, face.z, face.x);
                Vector3 other = Vector3.Cross(face, side);
                Vector3 a = Corner(face - side - other);
                Vector3 b = Corner(face + side - other);
                Vector3 c = Corner(face + side + other);
                Vector3 d = Corner(face - side + other);

                Vector3 normal = Vector3.Cross(b - a, d - a);
                if (Vector3.Dot(normal, face) < 0f) normal = -normal;
                builder.AddPolygon(Vertex(a), Vertex(b), Vertex(c), Vertex(d));

                MeshVertex Vertex(Vector3 position) => new MeshVertex(position, normal, uvAt(position, face));
            }

            Vector3 Corner(Vector3 signs)
            {
                float scale = signs.y < 0f ? bottomScale : 1f;
                return center + Vector3.Scale(signs, new Vector3(size.x * scale, size.y, size.z * scale)) * 0.5f;
            }
        }

        /// <summary>
        /// Spins a profile around an axis. Profile points are (radius, distance along the axis),
        /// ordered along the axis. A smooth lathe looks round along its length, a hard one keeps its edges.
        /// </summary>
        public static void AddLathe(this MeshBuilder builder, Vector3 origin, Vector3 axis, Vector2[] profile,
            int sides, bool smooth, Swatch swatch)
        {
            if (smooth)
            {
                float last = profile.Length - 1f;
                AddLathe(builder, origin, axis, profile, sides, (around, row) => TrimSheet.Uv(swatch, around, row / last));
                return;
            }

            for (int i = 0; i < profile.Length - 1; i++)
            {
                AddLathe(builder, origin, axis, new[] { profile[i], profile[i + 1] }, sides,
                    (around, row) => TrimSheet.Uv(swatch, around, row));
            }
        }

        /// <summary>A smooth lathe with its own texture mapping.</summary>
        /// <param name="uvAt">Texture coordinate for the position around the axis (0..1) and the profile point.</param>
        public static void AddLathe(this MeshBuilder builder, Vector3 origin, Vector3 axis, Vector2[] profile,
            int sides, Func<float, int, Vector2> uvAt)
        {
            Vector3 right = Vector3.ProjectOnPlane(Mathf.Abs(axis.x) > 0.5f ? Vector3.up : Vector3.right, axis).normalized;
            Vector3 forward = Vector3.Cross(axis, right);
            builder.AddGrid(profile.Length, sides + 1, (row, side) =>
            {
                float around = side / (float)sides;
                Vector2 circle = OnCircle(around * 360f);
                Vector3 outward = right * circle.x + forward * circle.y;
                Vector2 slope = profile[Mathf.Min(row + 1, profile.Length - 1)] - profile[Mathf.Max(row - 1, 0)];
                return new MeshVertex(
                    origin + outward * profile[row].x + axis * profile[row].y,
                    outward * slope.y - axis * slope.x,
                    uvAt(around, row));
            });
        }
    }
}
