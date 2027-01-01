using UnityEngine;

namespace Billiards.EditorTools
{
    /// <summary>
    /// Where the joints of the bridge hand are, in metres: x to the right of the cue, y up, z towards the cue
    /// ball. It is the left hand of a right-handed player. The cue runs along +z above the origin at CueHeight,
    /// and the hand stands on y = 0.
    /// </summary>
    public sealed class HandPose
    {
        /// <summary>Height of the cue's axis above the surface the hand stands on.</summary>
        public float CueHeight;

        public Vector3 Wrist;

        /// <summary>From the root of the thumb to its tip.</summary>
        public Vector3[] Thumb;

        /// <summary>Index to little finger, each from knuckle to tip.</summary>
        public Vector3[][] Fingers;

        /// <summary>Low and flat: the cue lies between the thumb and the knuckle of the index finger.</summary>
        public static readonly HandPose Open = new HandPose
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
        public static readonly HandPose HighOpen = new HandPose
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
        public static readonly HandPose Closed = new HandPose
        {
            CueHeight = 0.052f,
            Wrist = new Vector3(-0.066f, 0.036f, -0.108f),
            Thumb = new[] { new Vector3(-0.034f, 0.022f, -0.076f), new Vector3(0.002f, 0.02f, -0.048f), new Vector3(0.0185f, 0.0295f, -0.02f), new Vector3(0.022f, 0.0445f, 0.006f) },
            Fingers = new[]
            {
                new[] { new Vector3(-0.024f, 0.042f, -0.024f), new Vector3(-0.0205f, 0.064f, 0.012f), new Vector3(0.006f, 0.071f, 0.021f), new Vector3(0.0215f, 0.0565f, 0.014f) },
                new[] { new Vector3(-0.045f, 0.039f, -0.018f), new Vector3(-0.05f, 0.034f, 0.027f), new Vector3(-0.045f, 0.019f, 0.047f), new Vector3(-0.038f, 0.009f, 0.06f) },
                new[] { new Vector3(-0.066f, 0.036f, -0.027f), new Vector3(-0.082f, 0.032f, 0.014f), new Vector3(-0.088f, 0.019f, 0.036f), new Vector3(-0.091f, 0.009f, 0.05f) },
                new[] { new Vector3(-0.083f, 0.03f, -0.042f), new Vector3(-0.107f, 0.025f, -0.015f), new Vector3(-0.121f, 0.015f, 0.001f), new Vector3(-0.13f, 0.008f, 0.011f) }
            }
        };

        /// <summary>Flat on the wooden rail. The cue slides on the wood between index and middle finger.</summary>
        public static readonly HandPose Rail = new HandPose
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
    }
}
