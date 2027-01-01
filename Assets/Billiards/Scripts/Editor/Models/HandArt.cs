using System;
using System.Collections.Generic;
using UnityEngine;

namespace Billiards.EditorTools
{
    /// <summary>
    /// The bridge hand, bare or in a three-finger billiard glove: thumb, index and middle finger are covered then, the
    /// other two are not. Round shapes between the joints of a <see cref="HandPose"/> melt together into two smooth
    /// surfaces, glove and skin; seams and hems are thin cords on top.
    /// </summary>
    public sealed class HandArt
    {
        public const int GloveSubmesh = 0;
        public const int SkinSubmesh = 1;
        public const int TrimSubmesh = 2;

        private const float Cell = 0.0028f;
        private const float FingerRadius = 0.0083f;
        private const float GloveThickness = 0.0008f;
        private const int GlovedFingers = 2;
        private const float JointRounding = 0.007f;

        // Thickness from knuckle to tip, as a share of FingerRadius, one value per point of Curves.Bones: wider at the
        // two joints and narrower in between, as real fingers are.
        private static readonly float[] FingerShape = { 1.12f, 1.0f, 1.06f, 0.99f, 0.94f, 0.98f, 0.93f, 0.76f };
        private static readonly float[] ThumbShape = { 1.5f, 1.24f, 1.24f, 1.16f, 1.07f, 1.14f, 1.1f, 0.84f };

        /// <summary>How far along its first bone a bare finger comes out of the glove.</summary>
        private const float HemPosition = 0.5f;

        /// <summary>So far up the first bone the skin between two fingers reaches.</summary>
        private const float WebShare = 0.3f;

        // The heads of the bones show on the back of a hand that is stretched out.
        private const float KnuckleRadius = 0.0092f;
        private static readonly Vector3 KnuckleHeight = new Vector3(0f, 0.0022f, -0.003f);

        private readonly MeshBuilder builder;
        private readonly HandPose pose;
        private readonly bool isBare;

        // Smooth curves through the joints, so that fingers bend instead of folding.
        private readonly Vector3[] thumb;
        private readonly Vector3[][] fingers;

        private HandArt(MeshBuilder builder, HandPose pose, bool isBare = false)
        {
            this.isBare = isBare;
            this.builder = builder;
            this.pose = pose;
            thumb = Curves.Bones(pose.Thumb, JointRounding);
            fingers = Array.ConvertAll(pose.Fingers, finger => Curves.Bones(finger, JointRounding));
        }

        public static void Build(MeshBuilder builder, HandPose pose, bool isBare)
        {
            var hand = new HandArt(builder, pose, isBare);
            hand.AddSurfaces();
            if (!isBare) hand.AddHems();
            hand.AddNails();
        }

        /// <summary>
        /// The elastic band of the glove and the arm behind it, which leads out of the picture. A model of its own with
        /// the wrist at the origin: when the hand tips up, the wrist bends and the arm stays low.
        /// </summary>
        public static void BuildArm(MeshBuilder builder, HandPose pose)
        {
            builder.UseSubmesh(0);
            new HandArt(builder, pose).AddArm();
        }

        private void AddSurfaces()
        {
            var bounds = new Bounds();
            bounds.SetMinMax(new Vector3(-0.15f, -0.01f, -0.17f), new Vector3(0.045f, 0.1f, 0.095f) + Vector3.up * Mathf.Max(0f, pose.Wrist.y - 0.06f));
            Vector3 room = Vector3.one * (4f * FingerRadius); // around a tip, or the model ends before the finger does
            bounds.Encapsulate(new Bounds(pose.Thumb[pose.Thumb.Length - 1], room));
            foreach (Vector3[] finger in pose.Fingers) bounds.Encapsulate(new Bounds(finger[finger.Length - 1], room));
            if (!isBare)
            {
                builder.UseSubmesh(GloveSubmesh);
                SurfaceMesher.Add(builder, Glove, bounds, Cell);
            }
            builder.UseSubmesh(SkinSubmesh);
            SurfaceMesher.Add(builder, isBare ? BareHand : BareFingers, bounds, Cell);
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

        private float BareHand(Vector3 point)
        {
            float palm = Palm(point);
            float withFingers = palm;
            for (int i = 0; i < fingers.Length; i++) withFingers = Melt(withFingers, Finger(i, point), 0.005f);
            float withThumb = Melt(palm, Chain(thumb, point, ThumbShape, FingerRadius), 0.01f);
            return Mathf.Max(Mathf.Min(withThumb, withFingers), -point.y);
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
            foreach (Vector3[] finger in pose.Fingers) palm = Melt(palm, (point - finger[0] - KnuckleHeight).magnitude - KnuckleRadius, 0.011f);
            for (int i = 0; i + 1 < pose.Fingers.Length; i++) palm = Melt(palm, Web(pose.Fingers[i], pose.Fingers[i + 1], point), 0.007f);
            // The skin between thumb and index finger.
            palm = Melt(palm, RoundCone(point, Vector3.Lerp(pose.Thumb[0], pose.Thumb[1], 0.55f), pose.Fingers[0][0], 0.0105f, 0.0092f), 0.013f);
            return Melt(palm, RoundCone(point, pose.Wrist, pose.Thumb[0], 0.019f, 0.017f), 0.014f);
        }

        /// <summary>
        /// The skin between two fingers. It reaches over a third of the first bone, so fingers look shorter than their
        /// bones are. Without it they start at the knuckles and look like the legs of a spider.
        /// </summary>
        private static float Web(Vector3[] a, Vector3[] b, Vector3 point)
        {
            const float radius = 0.0072f;
            Vector3 endA = Vector3.Lerp(a[0], a[1], WebShare);
            Vector3 endB = Vector3.Lerp(b[0], b[1], WebShare);
            float edge = RoundCone(point, endA, endB, radius, radius * 0.92f);
            return Mathf.Min(edge, RoundCone(point, (a[0] + b[0]) * 0.5f, (endA + endB) * 0.5f, radius * 1.15f, radius));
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
            for (int i = isBare ? 0 : GlovedFingers; i < fingers.Length; i++)
            {
                Vector3[] joints = pose.Fingers[i];
                int finger = i;
                AddNail(joints[3], (joints[3] - joints[2]).normalized, BackOf(joints), RadiusOf(i) * FingerShape[FingerShape.Length - 1], point => Finger(finger, point));
            }
            if (isBare) AddNail(pose.Thumb[3], (pose.Thumb[3] - pose.Thumb[2]).normalized, Vector3.up, FingerRadius * ThumbShape[ThumbShape.Length - 1], point => Chain(thumb, point, ThumbShape, FingerRadius));
        }

        /// <summary>A finger bends towards its palm side, so its back is where the joints stick out. That side has the nail.</summary>
        private static Vector3 BackOf(Vector3[] joints)
        {
            Vector3 line = (joints[3] - joints[0]).normalized;
            Vector3 bulge = (joints[1] + joints[2]) * 0.5f - joints[0];
            return bulge - line * Vector3.Dot(bulge, line) + Vector3.up * 0.001f; // a straight finger has its back on top
        }

        /// <summary>A bent oval on the back of the fingertip that follows the skin right to the end. Its rim lies just under it.</summary>
        /// <param name="skin">Distance from a point to the surface of this finger.</param>
        private void AddNail(Vector3 tip, Vector3 along, Vector3 back, float radius, Func<Vector3, float> skin)
        {
            const int cells = 8;
            const float halfLength = 0.0052f;
            const float halfAngle = 52f;
            const float toTheEnd = 0.0036f; // how far past the last joint, where the finger is already getting round
            const int steps = 8;
            Vector3 right = Vector3.Cross(back, along).normalized;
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
                // From inside the finger outwards until the skin is reached.
                float pastJoint = (lengthwise - 1f) * halfLength + toTheEnd;
                Vector3 inside = tip + along * Mathf.Min(0f, pastJoint);
                normal = (normal + along * (Mathf.Max(0f, pastJoint) / radius)).normalized;
                float outwards = radius;
                for (int step = 0; step < steps; step++) outwards -= skin(inside + normal * outwards);
                Vector3 position = inside + normal * (outwards + height);
                return new MeshVertex(position, normal + along * (lengthwise * 0.15f), TrimSheet.Uv(Swatch.Nail, 0.5f, (lengthwise + 1f) * 0.5f));
            });
        }

        private void AddArm()
        {
            const float bandLength = 0.028f;
            float length = pose.Arm.magnitude;
            Vector3 axis = pose.Arm.normalized;
            Vector3 front = axis * 0.012f;

            // Distance from the front, half the width, half the height. A wrist is much wider than thick.
            AddTube(front, axis, Swatch.GloveCuff, new[]
            {
                new Vector3(-0.014f, 0f, 0f), new Vector3(-0.011f, 0.014f, 0.011f), new Vector3(-0.005f, 0.0225f, 0.018f), // round inside the wrist
                new Vector3(0f, 0.0262f, 0.0222f), new Vector3(0.002f, 0.0288f, 0.0244f),
                new Vector3(bandLength, 0.0288f, 0.0244f), new Vector3(bandLength + 0.001f, 0.026f, 0.021f)
            });
            AddTube(front, axis, Swatch.Sleeve, new[]
            {
                new Vector3(bandLength - 0.004f, 0.0262f, 0.0212f), new Vector3(bandLength - 0.002f, 0.0315f, 0.0262f),
                new Vector3(bandLength + 0.012f, 0.0325f, 0.0272f), new Vector3(bandLength + 0.02f, 0.032f, 0.0268f),
                new Vector3(0.14f, 0.039f, 0.034f), new Vector3(length - 0.03f, 0.045f, 0.04f),
                new Vector3(length - 0.008f, 0.036f, 0.032f), new Vector3(length, 0f, 0f)
            });
        }

        /// <param name="rings">x = distance from the start, y = half the width, z = half the height.</param>
        private void AddTube(Vector3 start, Vector3 axis, Swatch swatch, Vector3[] rings)
        {
            const int sides = 32;
            Vector3 right = Vector3.Cross(Vector3.up, axis).normalized;
            Vector3 up = Vector3.Cross(axis, right);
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
