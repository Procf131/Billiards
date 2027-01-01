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
        private const float FingerRadius = 0.0088f;
        private const float GloveThickness = 0.0008f;
        private const int GlovedFingers = 2;

        /// <summary>How far along its first bone a bare finger comes out of the glove.</summary>
        private const float HemPosition = 0.42f;

        private readonly MeshBuilder builder;
        private readonly HandPose pose;

        // Smooth curves through the joints, so that fingers bend instead of folding.
        private readonly Vector3[] thumb;
        private readonly Vector3[][] fingers;

        private HandArt(MeshBuilder builder, HandPose pose)
        {
            this.builder = builder;
            this.pose = pose;
            thumb = Curves.Through(pose.Thumb, 3);
            fingers = Array.ConvertAll(pose.Fingers, finger => Curves.Through(finger, 3));
        }

        public static void Build(MeshBuilder builder, HandPose pose)
        {
            var hand = new HandArt(builder, pose);
            hand.AddSurfaces();
            hand.AddHems();
            hand.AddSeams();
            hand.AddCuff();
        }

        private void AddSurfaces()
        {
            var bounds = new Bounds();
            bounds.SetMinMax(new Vector3(-0.15f, -0.01f, -0.17f), new Vector3(0.045f, 0.09f, 0.085f));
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
            float withThumb = Melt(palm, Chain(thumb, point, 0.0125f, 0.0088f), 0.01f);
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
            float radius = RadiusOf(index);
            return Chain(fingers[index], point, radius * 1.1f, radius * 0.9f);
        }

        /// <summary>The short piece of glove around the root of a bare finger.</summary>
        private float Sleeve(int index, Vector3 point)
        {
            (Vector3 end, Vector3 direction) = HemOf(index);
            float radius = RadiusOf(index) * 1.12f;
            float tube = RoundCone(point, pose.Fingers[index][0], end + direction * 0.02f, radius, radius);
            return Mathf.Max(tube, Vector3.Dot(point - end, direction));
        }

        /// <summary>One bone from the wrist to every knuckle, melted into a plate, plus the ball of the thumb.</summary>
        private float Palm(Vector3 point)
        {
            float palm = RoundCone(point, pose.Wrist + new Vector3(-0.002f, 0f, -0.016f), pose.Wrist, 0.023f, 0.023f);
            foreach (Vector3[] finger in pose.Fingers)
            {
                palm = Melt(palm, RoundCone(point, Vector3.Lerp(pose.Wrist, finger[0], 0.15f), finger[0], 0.019f, 0.0118f), 0.012f);
            }
            return Melt(palm, RoundCone(point, pose.Wrist, pose.Thumb[0], 0.019f, 0.017f), 0.014f);
        }

        private static float RadiusOf(int finger) => finger == 3 ? FingerRadius * 0.88f : FingerRadius;

        private (Vector3 end, Vector3 direction) HemOf(int finger)
        {
            Vector3 knuckle = pose.Fingers[finger][0];
            Vector3 bone = pose.Fingers[finger][1] - knuckle;
            return (knuckle + bone * HemPosition, bone.normalized);
        }

        private static float Chain(Vector3[] points, Vector3 point, float startRadius, float endRadius)
        {
            float chain = float.MaxValue;
            for (int i = 0; i < points.Length - 1; i++)
            {
                float from = Mathf.Lerp(startRadius, endRadius, i / (points.Length - 1f));
                float to = Mathf.Lerp(startRadius, endRadius, (i + 1) / (points.Length - 1f));
                chain = Mathf.Min(chain, RoundCone(point, points[i], points[i + 1], from, to));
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

        /// <summary>One seam along the back of every covered finger, two across the back of the hand.</summary>
        private void AddSeams()
        {
            AddSeam(thumb);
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

        /// <summary>An elastic band around the wrist. The model ends there.</summary>
        private void AddCuff()
        {
            const float length = 0.03f;
            Vector3 front = pose.Wrist + new Vector3(-0.002f, 0f, -0.016f);
            Vector3 axis = new Vector3(-0.3f, 0.16f, -1f).normalized;
            Vector2[] band = { new Vector2(0.0235f, 0f), new Vector2(0.0262f, 0.002f), new Vector2(0.0268f, length * 0.5f), new Vector2(0.0262f, length) };

            builder.UseSubmesh(TrimSubmesh);
            builder.AddLathe(front, axis, band, 32, true, Swatch.GloveCuff);
            builder.AddLathe(front, axis, new[] { new Vector2(0.0262f, length), new Vector2(0f, length) }, 32, false, Swatch.GloveCuff);
            AddRing(front + axis * 0.003f, axis, 0.0264f, 0.0012f, Swatch.GloveTrim);
            AddRing(front + axis * (length - 0.001f), axis, 0.0264f, 0.0012f, Swatch.GloveTrim);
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
