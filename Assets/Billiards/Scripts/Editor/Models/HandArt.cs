using System;
using System.Collections.Generic;
using UnityEngine;

namespace Billiards.EditorTools
{
    /// <summary>
    /// The bridge hand in a three-finger billiard glove: thumb, index and middle finger are covered, the other
    /// two are bare. Round shapes between the joints of a <see cref="HandPose"/> melt together into two smooth
    /// surfaces, glove and skin; seams and hems are thin cords on top.
    /// </summary>
    public sealed class HandArt
    {
        public const int GloveSubmesh = 0;
        public const int SkinSubmesh = 1;
        public const int TrimSubmesh = 2;

        private const float Cell = 0.0028f;
        private const float FingerRadius = 0.0084f;
        private const float GloveThickness = 0.0008f;
        private const int GlovedFingers = 2;
        private const int StepsPerBone = 3;

        // Thickness from knuckle to tip, as a share of FingerRadius, one value per point of the smooth curve.
        // Wider at the two joints, narrower in between: without that, fingers look like sausages.
        private static readonly float[] FingerShape = { 1.1f, 0.99f, 0.97f, 1.07f, 0.95f, 0.91f, 0.97f, 0.9f, 0.84f, 0.74f };
        private static readonly float[] ThumbShape = { 1.4f, 1.3f, 1.18f, 1.2f, 1.04f, 1.03f, 1.14f, 1.1f, 1.02f, 0.84f };

        /// <summary>How far along its first bone a bare finger comes out of the glove.</summary>
        private const float HemPosition = 0.28f;

        // The heads of the bones show on the back of a hand that is stretched out.
        private const float KnuckleRadius = 0.0092f;
        private static readonly Vector3 KnuckleHeight = new Vector3(0f, 0.0038f, -0.002f);

        private readonly MeshBuilder builder;
        private readonly HandPose pose;

        // Smooth curves through the joints, so that fingers bend instead of folding.
        private readonly Vector3[] thumb;
        private readonly Vector3[][] fingers;

        private HandArt(MeshBuilder builder, HandPose pose)
        {
            this.builder = builder;
            this.pose = pose;
            thumb = Curves.Through(pose.Thumb, StepsPerBone);
            fingers = Array.ConvertAll(pose.Fingers, finger => Curves.Through(finger, StepsPerBone));
        }

        public static void Build(MeshBuilder builder, HandPose pose)
        {
            var hand = new HandArt(builder, pose);
            hand.AddSurfaces();
            hand.AddHems();
            hand.AddSeams();
            hand.AddNails();
            hand.AddArm();
        }

        private void AddSurfaces()
        {
            var bounds = new Bounds();
            bounds.SetMinMax(new Vector3(-0.15f, -0.01f, -0.17f), new Vector3(0.045f, 0.09f, 0.095f));
            builder.UseSubmesh(GloveSubmesh);
            SurfaceMesher.Add(builder, Glove, bounds, Cell);
            builder.UseSubmesh(SkinSubmesh);
            SurfaceMesher.Add(builder, BareFingers, bounds, Cell);
        }

        // ---- Shape, as distance functions ----

        private float Glove(Vector3 point)
        {
            float palm = Palm(point);
            float withFingers = palm;
            for (int i = 0; i < fingers.Length; i++)
            {
                float finger = i < GlovedFingers ? Finger(i, point) : Sleeve(i, point);
                withFingers = Melt(withFingers, finger, 0.006f);
            }

            // Not melted into each other: where thumb and index finger touch, a crease has to remain.
            float withThumb = Melt(palm, Chain(thumb, point, ThumbShape, FingerRadius), 0.01f);
            return Mathf.Max(Mathf.Min(withThumb, withFingers) - GloveThickness, -point.y); // flat where it rests
        }

        private float BareFingers(Vector3 point)
        {
            float nearest = float.MaxValue;
            for (int i = GlovedFingers; i < fingers.Length; i++) nearest = Mathf.Min(nearest, Finger(i, point));
            return Mathf.Max(nearest, -point.y);
        }

        private float Finger(int index, Vector3 point)
        {
            return Chain(fingers[index], point, FingerShape, RadiusOf(index));
        }

        /// <summary>The short piece of glove around the root of a bare finger.</summary>
        private float Sleeve(int index, Vector3 point)
        {
            (Vector3 end, Vector3 direction) = HemOf(index);
            float radius = RadiusOf(index) * 1.12f;
            float tube = RoundCone(point, pose.Fingers[index][0], end + direction * 0.02f, radius, radius);
            return Mathf.Max(tube, Vector3.Dot(point - end, direction));
        }

        /// <summary>One bone from the wrist to every knuckle, melted into a plate, plus the ball and the web of the thumb.</summary>
        private float Palm(Vector3 point)
        {
            // Wider than thick, so it is measured in a space that is squeezed sideways.
            Vector3 fromWrist = point - pose.Wrist;
            fromWrist.x *= 0.8f;
            float palm = RoundCone(fromWrist, new Vector3(-0.002f, 0f, -0.018f), Vector3.zero, 0.0205f, 0.0205f);
            foreach (Vector3[] finger in pose.Fingers)
            {
                palm = Melt(palm, RoundCone(point, Vector3.Lerp(pose.Wrist, finger[0], 0.15f), finger[0], 0.0175f, 0.0102f), 0.011f);
            }
            foreach (Vector3[] finger in pose.Fingers) palm = Melt(palm, (point - finger[0] - KnuckleHeight).magnitude - KnuckleRadius, 0.007f);
            // The skin between thumb and index finger.
            palm = Melt(palm, RoundCone(point, Vector3.Lerp(pose.Thumb[0], pose.Thumb[1], 0.55f), pose.Fingers[0][0], 0.0105f, 0.0092f), 0.013f);
            return Melt(palm, RoundCone(point, pose.Wrist, pose.Thumb[0], 0.019f, 0.017f), 0.014f);
        }

        private static float RadiusOf(int finger) => finger == 3 ? FingerRadius * 0.88f : FingerRadius;

        private (Vector3 end, Vector3 direction) HemOf(int finger)
        {
            Vector3 knuckle = pose.Fingers[finger][0];
            Vector3 bone = pose.Fingers[finger][1] - knuckle;
            return (knuckle + bone * HemPosition, bone.normalized);
        }

        private static float Chain(Vector3[] points, Vector3 point, float[] shape, float radius)
        {
            float chain = float.MaxValue;
            for (int i = 0; i < points.Length - 1; i++)
            {
                chain = Mathf.Min(chain, RoundCone(point, points[i], points[i + 1], shape[i] * radius, shape[i + 1] * radius));
            }
            return chain;
        }

        /// <summary>Distance to a rod with round ends whose thickness changes evenly.</summary>
        private static float RoundCone(Vector3 point, Vector3 a, Vector3 b, float radiusA, float radiusB)
        {
            Vector3 axis = b - a;
            float t = Mathf.Clamp01(Vector3.Dot(point - a, axis) / axis.sqrMagnitude);
            return (point - a - axis * t).magnitude - Mathf.Lerp(radiusA, radiusB, t);
        }

        /// <summary>The smaller of two distances, with a soft fillet of about this size where they meet.</summary>
        private static float Melt(float a, float b, float fillet)
        {
            float overlap = Mathf.Max(fillet - Mathf.Abs(a - b), 0f) / fillet;
            return Mathf.Min(a, b) - overlap * overlap * fillet * 0.25f;
        }

        // ---- Details of the glove ----

        private void AddHems()
        {
            for (int i = GlovedFingers; i < fingers.Length; i++)
            {
                (Vector3 end, Vector3 direction) = HemOf(i);
                AddRing(end, direction, RadiusOf(i) * 1.12f + GloveThickness, 0.0011f, Swatch.GloveTrim);
            }
        }

        private void AddNails()
        {
            for (int i = GlovedFingers; i < fingers.Length; i++)
            {
                Vector3[] joints = pose.Fingers[i];
                AddNail(joints[3], (joints[3] - joints[2]).normalized, RadiusOf(i) * FingerShape[FingerShape.Length - 1]);
            }
        }

        /// <summary>A bent oval on the back of the fingertip. Its rim lies just under the skin.</summary>
        private void AddNail(Vector3 tip, Vector3 along, float radius)
        {
            const int cells = 8;
            const float halfLength = 0.0052f;
            const float halfAngle = 52f;
            Vector3 right = Vector3.Cross(Vector3.up, along).normalized;
            Vector3 up = Vector3.Cross(along, right);
            builder.UseSubmesh(TrimSubmesh);
            builder.AddGrid(cells + 1, cells + 1, (row, column) =>
            {
                float lengthwise = row * 2f / cells - 1f;
                float sideways = (column * 2f / cells - 1f) * Mathf.Sqrt(Mathf.Max(0f, 1f - lengthwise * lengthwise * lengthwise * lengthwise));
                float angle = sideways * halfAngle * Mathf.Deg2Rad;
                Vector3 normal = right * Mathf.Sin(angle) + up * Mathf.Cos(angle);
                float rim = Mathf.Max(Mathf.Abs(lengthwise), Mathf.Abs(sideways));
                float height = Mathf.Lerp(0.0007f, -0.0003f, rim * rim * rim * rim);
                // The finger gets thicker behind its tip.
                float thickness = radius * (1f + 0.07f * (1f - lengthwise));
                Vector3 position = tip + along * (lengthwise * halfLength - 0.001f) + normal * (thickness + height);
                return new MeshVertex(position, normal + along * (lengthwise * 0.15f), TrimSheet.Uv(Swatch.Nail, 0.5f, (lengthwise + 1f) * 0.5f));
            });
        }

        /// <summary>One seam along the back of every covered finger, two across the back of the hand.</summary>
        private void AddSeams()
        {
            AddSeam(thumb[(StepsPerBone + 1)..]); // its root is buried in the palm
            for (int i = 0; i < GlovedFingers; i++) AddSeam(fingers[i]);

            Vector3 wrist = pose.Wrist + new Vector3(0f, 0.01f, -0.012f);
            AddSeam(new[] { wrist, Between(0, 1, 0.5f), Between(0, 1, 1f) });
            AddSeam(new[] { wrist, Between(1, 2, 0.5f), Between(1, 2, 1f) });

            Vector3 Between(int a, int b, float along)
            {
                Vector3 web = (pose.Fingers[a][0] + pose.Fingers[b][0]) * 0.5f + new Vector3(0f, 0f, 0.006f);
                return Vector3.Lerp(wrist, web, along);
            }
        }

        /// <summary>A cord on the surface of the glove, on the side facing up and away from the cue.</summary>
        private void AddSeam(Vector3[] guide)
        {
            Vector3[] fine = Curves.Through(guide, 6);
            var points = new Vector3[fine.Length];
            for (int i = 0; i < fine.Length; i++)
            {
                var fromCue = new Vector3(fine[i].x, fine[i].y - pose.CueHeight, 0f);
                Vector3 outwards = (Vector3.up + fromCue.normalized * 0.7f).normalized;
                points[i] = OnGlove(fine[i] + outwards * 0.012f);
            }
            AddCord(points, 0.0007f, Swatch.GloveSeam);
        }

        /// <summary>Walks along the gradient to the surface.</summary>
        private Vector3 OnGlove(Vector3 point)
        {
            for (int i = 0; i < 6; i++) point -= SurfaceMesher.NormalOf(Glove, point, 0.001f) * Glove(point);
            return point;
        }

        /// <summary>The elastic band of the glove and the arm behind it, which leads out of the picture.</summary>
        private void AddArm()
        {
            const float bandLength = 0.028f;
            Vector3 front = pose.Wrist + new Vector3(-0.002f, 0f, -0.012f);
            Vector3 axis = new Vector3(-0.34f, 0.3f, -1f).normalized;

            // Distance from the front, half the width, half the height. A wrist is much wider than thick.
            AddTube(front, axis, Swatch.GloveCuff, new[]
            {
                new Vector3(0f, 0.0255f, 0.0205f), new Vector3(0.002f, 0.0282f, 0.0228f),
                new Vector3(bandLength, 0.0285f, 0.0235f), new Vector3(bandLength + 0.001f, 0.026f, 0.021f)
            });
            AddTube(front, axis, Swatch.Sleeve, new[]
            {
                new Vector3(bandLength - 0.004f, 0.0262f, 0.0212f), new Vector3(bandLength - 0.002f, 0.0315f, 0.0262f),
                new Vector3(bandLength + 0.012f, 0.0325f, 0.0272f), new Vector3(bandLength + 0.02f, 0.032f, 0.0268f),
                new Vector3(0.14f, 0.039f, 0.034f), new Vector3(0.24f, 0.045f, 0.04f),
                new Vector3(0.262f, 0.036f, 0.032f), new Vector3(0.27f, 0f, 0f)
            });
        }

        /// <param name="rings">x = distance from the start, y = half the width, z = half the height.</param>
        private void AddTube(Vector3 start, Vector3 axis, Swatch swatch, Vector3[] rings)
        {
            const int sides = 32;
            Vector3 right = Vector3.Cross(Vector3.up, axis).normalized;
            Vector3 up = Vector3.Cross(axis, right);
            builder.UseSubmesh(TrimSubmesh);
            builder.AddGrid(rings.Length, sides + 1, (row, side) =>
            {
                Vector2 circle = Shapes.OnCircle(side * 360f / sides);
                Vector3 ring = rings[row];
                Vector3 position = start + axis * ring.x + right * (circle.x * ring.y) + up * (circle.y * ring.z);

                // Where the tube gets wider, its surface leans back to the start.
                Vector3 before = rings[Mathf.Max(row - 1, 0)];
                Vector3 after = rings[Mathf.Min(row + 1, rings.Length - 1)];
                float lean = -(after.y - before.y) / Mathf.Max(after.x - before.x, 0.0001f);
                Vector3 outwards = (right * (circle.x / Mathf.Max(ring.y, 0.001f)) + up * (circle.y / Mathf.Max(ring.z, 0.001f))).normalized;
                return new MeshVertex(position, outwards + axis * Mathf.Clamp(lean, -4f, 4f), TrimSheet.Uv(swatch, 0.5f, 0.5f));
            });
        }

        private void AddRing(Vector3 center, Vector3 axis, float radius, float thickness, Swatch swatch)
        {
            Vector3 right = Vector3.Cross(axis, Vector3.up).normalized;
            Vector3 up = Vector3.Cross(right, axis);
            AddCord(Array.ConvertAll(Shapes.Angles(0f, 360f, 12f), angle =>
            {
                Vector2 circle = Shapes.OnCircle(angle) * radius;
                return center + right * circle.x + up * circle.y;
            }), thickness, swatch);
        }

        private void AddCord(IReadOnlyList<Vector3> points, float radius, Swatch swatch)
        {
            const int sides = 6;
            builder.UseSubmesh(TrimSubmesh);
            builder.AddGrid(points.Count, sides + 1, (row, side) =>
            {
                Vector3 along = points[Mathf.Min(row + 1, points.Count - 1)] - points[Mathf.Max(row - 1, 0)];
                Vector3 right = Vector3.Cross(along, Vector3.up + Vector3.right * 0.01f).normalized;
                Vector3 up = Vector3.Cross(right, along).normalized;
                Vector2 circle = Shapes.OnCircle(side * 360f / sides);
                Vector3 normal = right * circle.x + up * circle.y;
                return new MeshVertex(points[row] + normal * radius, normal, TrimSheet.Uv(swatch, 0.5f, 0.5f));
            });
        }
    }
}
