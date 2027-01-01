using System;
using System.Collections.Generic;
using UnityEngine;

namespace Billiards.EditorTools
{
    /// <summary>
    /// The gloved left hand of a right-handed player, as a bridge for the cue. A pose is just the position of
    /// the joints; round shapes between them melt together into one surface. The cue runs along +z above the
    /// origin at CueHeight, and the hand stands on y = 0.
    /// </summary>
    public static class HandArt
    {
        private const float Cell = 0.004f;
        private const float FingerRadius = 0.0088f;

        /// <summary>Joints in metres: x to the right of the cue, y up, z towards the cue ball.</summary>
        public sealed class Pose
        {
            /// <summary>Height of the cue's axis above the surface the hand stands on.</summary>
            public float CueHeight;

            public Vector3 Wrist;

            /// <summary>From the root of the thumb to its tip.</summary>
            public Vector3[] Thumb;

            /// <summary>Index to little finger, each from knuckle to tip.</summary>
            public Vector3[][] Fingers;
        }

        /// <summary>Low and flat: the cue lies between the thumb and the knuckle of the index finger.</summary>
        public static readonly Pose Open = new Pose
        {
            CueHeight = 0.048f,
            Wrist = new Vector3(-0.066f, 0.036f, -0.108f),
            Thumb = new[] { new Vector3(-0.034f, 0.024f, -0.076f), new Vector3(0.006f, 0.022f, -0.044f), new Vector3(0.02f, 0.033f, -0.014f), new Vector3(0.0185f, 0.045f, 0.012f) },
            Fingers = new[]
            {
                new[] { new Vector3(-0.022f, 0.036f, -0.022f), new Vector3(-0.0235f, 0.034f, 0.022f), new Vector3(-0.023f, 0.021f, 0.044f), new Vector3(-0.022f, 0.009f, 0.06f) },
                new[] { new Vector3(-0.045f, 0.039f, -0.018f), new Vector3(-0.054f, 0.036f, 0.028f), new Vector3(-0.059f, 0.021f, 0.052f), new Vector3(-0.062f, 0.009f, 0.068f) },
                new[] { new Vector3(-0.066f, 0.036f, -0.027f), new Vector3(-0.085f, 0.032f, 0.012f), new Vector3(-0.095f, 0.019f, 0.034f), new Vector3(-0.101f, 0.009f, 0.048f) },
                new[] { new Vector3(-0.083f, 0.03f, -0.042f), new Vector3(-0.107f, 0.025f, -0.015f), new Vector3(-0.121f, 0.015f, 0.001f), new Vector3(-0.13f, 0.008f, 0.011f) }
            }
        };

        /// <summary>Up on the fingertips, for hitting high or over a ball.</summary>
        public static readonly Pose HighOpen = new Pose
        {
            CueHeight = 0.066f,
            Wrist = new Vector3(-0.066f, 0.05f, -0.108f),
            Thumb = new[] { new Vector3(-0.034f, 0.038f, -0.076f), new Vector3(0.006f, 0.04f, -0.044f), new Vector3(0.02f, 0.051f, -0.014f), new Vector3(0.0185f, 0.063f, 0.011f) },
            Fingers = new[]
            {
                new[] { new Vector3(-0.022f, 0.055f, -0.02f), new Vector3(-0.0235f, 0.05f, 0.022f), new Vector3(-0.023f, 0.029f, 0.034f), new Vector3(-0.022f, 0.009f, 0.038f) },
                new[] { new Vector3(-0.045f, 0.058f, -0.016f), new Vector3(-0.053f, 0.053f, 0.029f), new Vector3(-0.057f, 0.03f, 0.044f), new Vector3(-0.059f, 0.009f, 0.049f) },
                new[] { new Vector3(-0.066f, 0.054f, -0.025f), new Vector3(-0.084f, 0.048f, 0.013f), new Vector3(-0.092f, 0.027f, 0.026f), new Vector3(-0.096f, 0.009f, 0.031f) },
                new[] { new Vector3(-0.083f, 0.046f, -0.04f), new Vector3(-0.106f, 0.039f, -0.013f), new Vector3(-0.117f, 0.022f, -0.002f), new Vector3(-0.123f, 0.008f, 0.003f) }
            }
        };

        /// <summary>The index finger loops over the cue and meets the thumb.</summary>
        public static readonly Pose Closed = new Pose
        {
            CueHeight = 0.048f,
            Wrist = new Vector3(-0.066f, 0.036f, -0.108f),
            Thumb = new[] { new Vector3(-0.034f, 0.022f, -0.076f), new Vector3(0.002f, 0.019f, -0.048f), new Vector3(0.017f, 0.025f, -0.02f), new Vector3(0.019f, 0.034f, 0.006f) },
            Fingers = new[]
            {
                new[] { new Vector3(-0.024f, 0.04f, -0.024f), new Vector3(-0.0205f, 0.06f, 0.012f), new Vector3(0.005f, 0.0665f, 0.022f), new Vector3(0.0205f, 0.049f, 0.014f) },
                new[] { new Vector3(-0.045f, 0.039f, -0.018f), new Vector3(-0.05f, 0.034f, 0.027f), new Vector3(-0.045f, 0.019f, 0.047f), new Vector3(-0.038f, 0.009f, 0.06f) },
                new[] { new Vector3(-0.066f, 0.036f, -0.027f), new Vector3(-0.082f, 0.032f, 0.014f), new Vector3(-0.088f, 0.019f, 0.036f), new Vector3(-0.091f, 0.009f, 0.05f) },
                new[] { new Vector3(-0.083f, 0.03f, -0.042f), new Vector3(-0.107f, 0.025f, -0.015f), new Vector3(-0.121f, 0.015f, 0.001f), new Vector3(-0.13f, 0.008f, 0.011f) }
            }
        };

        /// <summary>Flat on the wooden rail. The cue slides on the wood between index and middle finger.</summary>
        public static readonly Pose Rail = new Pose
        {
            CueHeight = 0.0125f,
            Wrist = new Vector3(-0.062f, 0.034f, -0.112f),
            Thumb = new[] { new Vector3(-0.044f, 0.02f, -0.082f), new Vector3(-0.026f, 0.014f, -0.055f), new Vector3(-0.0215f, 0.011f, -0.03f), new Vector3(-0.021f, 0.009f, -0.012f) },
            Fingers = new[]
            {
                new[] { new Vector3(-0.026f, 0.029f, -0.032f), new Vector3(-0.006f, 0.033f, 0.002f), new Vector3(0.0175f, 0.023f, 0.02f), new Vector3(0.021f, 0.009f, 0.036f) },
                new[] { new Vector3(-0.045f, 0.028f, -0.024f), new Vector3(-0.036f, 0.022f, 0.02f), new Vector3(-0.0255f, 0.013f, 0.043f), new Vector3(-0.0185f, 0.0095f, 0.06f) },
                new[] { new Vector3(-0.066f, 0.026f, -0.03f), new Vector3(-0.067f, 0.021f, 0.014f), new Vector3(-0.06f, 0.013f, 0.038f), new Vector3(-0.055f, 0.0095f, 0.054f) },
                new[] { new Vector3(-0.084f, 0.023f, -0.043f), new Vector3(-0.1f, 0.018f, -0.01f), new Vector3(-0.105f, 0.012f, 0.009f), new Vector3(-0.108f, 0.009f, 0.021f) }
            }
        };

        public static void Build(MeshBuilder builder, Pose pose)
        {
            var bounds = new Bounds();
            bounds.SetMinMax(new Vector3(-0.15f, -0.01f, -0.17f), new Vector3(0.045f, 0.09f, 0.085f));
            SurfaceMesher.Add(builder, point => Hand(pose, point), bounds, Cell, TrimSheet.Uv(Swatch.Glove, 0.5f, 0.5f));
            AddSleeve(builder, pose);
        }

        // ---- Shape ----

        private static float Hand(Pose pose, Vector3 point)
        {
            float hand = Palm(pose, point);
            hand = Melt(hand, Chain(pose.Thumb, point, 0.0125f, 0.0085f), 0.01f);
            for (int i = 0; i < pose.Fingers.Length; i++)
            {
                float thickness = i == 3 ? FingerRadius * 0.88f : FingerRadius;
                hand = Melt(hand, Chain(pose.Fingers[i], point, thickness * 1.08f, thickness * 0.86f), 0.006f);
            }
            return Mathf.Max(hand, -point.y); // flat where it rests
        }

        /// <summary>One bone from the wrist to every knuckle, melted into a plate, plus the ball of the thumb.</summary>
        private static float Palm(Pose pose, Vector3 point)
        {
            float palm = RoundCone(point, pose.Wrist + new Vector3(-0.004f, 0f, -0.03f), pose.Wrist, 0.024f, 0.023f);
            foreach (Vector3[] finger in pose.Fingers)
            {
                palm = Melt(palm, RoundCone(point, Vector3.Lerp(pose.Wrist, finger[0], 0.15f), finger[0], 0.019f, 0.0115f), 0.012f);
            }
            return Melt(palm, RoundCone(point, pose.Wrist, pose.Thumb[0], 0.019f, 0.017f), 0.014f);
        }

        private static float Chain(Vector3[] joints, Vector3 point, float startRadius, float endRadius)
        {
            float chain = float.MaxValue;
            for (int i = 0; i < joints.Length - 1; i++)
            {
                float from = Mathf.Lerp(startRadius, endRadius, i / (joints.Length - 1f));
                float to = Mathf.Lerp(startRadius, endRadius, (i + 1) / (joints.Length - 1f));
                chain = Melt(chain, RoundCone(point, joints[i], joints[i + 1], from, to), 0.006f);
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

        // ---- Sleeve ----

        /// <summary>A cuff and a sleeve that leads back to the player, out of the picture.</summary>
        private static void AddSleeve(MeshBuilder builder, Pose pose)
        {
            Vector3 cuff = pose.Wrist + new Vector3(-0.003f, 0.001f, -0.02f);
            Vector3 elbow = new Vector3(-0.17f, 0.1f, -0.42f);
            Vector3 axis = (elbow - cuff).normalized;
            float length = (elbow - cuff).magnitude;

            Vector2[] band = { new Vector2(0.0245f, -0.004f), new Vector2(0.0285f, -0.002f), new Vector2(0.0285f, 0.012f), new Vector2(0.026f, 0.014f) };
            Vector2[] sleeve = { new Vector2(0.027f, 0.012f), new Vector2(0.033f, 0.014f), new Vector2(0.036f, 0.05f), new Vector2(0.046f, length), new Vector2(0f, length) };
            builder.AddLathe(cuff, axis, band, 24, true, Swatch.GloveTrim);
            builder.AddLathe(cuff, axis, sleeve, 24, true, Swatch.Sleeve);
        }
    }
}
