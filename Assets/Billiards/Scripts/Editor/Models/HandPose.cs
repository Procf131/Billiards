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
            Wrist = new Vector3(-0.068f, 0.043f, -0.108f),
            Thumb = new[] { new Vector3(-0.036f, 0.028f, -0.078f), new Vector3(0.003f, 0.024f, -0.05f), new Vector3(0.0165f, 0.034f, -0.024f), new Vector3(0.0165f, 0.0445f, -0.002f) },
            Fingers = new[]
            {
                // Long and nearly flat: fingers that bend down behind the knuckles look like stumps to the player.
                new[] { new Vector3(-0.022f, 0.031f, -0.022f), new Vector3(-0.0258f, 0.0265f, 0.024f), new Vector3(-0.0285f, 0.016f, 0.0485f), new Vector3(-0.0302f, 0.0082f, 0.071f) },
                new[] { new Vector3(-0.044f, 0.0315f, -0.018f), new Vector3(-0.0588f, 0.0265f, 0.03f), new Vector3(-0.0677f, 0.016f, 0.057f), new Vector3(-0.0742f, 0.0082f, 0.0785f) },
                new[] { new Vector3(-0.064f, 0.0295f, -0.027f), new Vector3(-0.0892f, 0.0245f, 0.0118f), new Vector3(-0.1036f, 0.015f, 0.0338f), new Vector3(-0.1152f, 0.0078f, 0.0518f) },
                new[] { new Vector3(-0.081f, 0.0255f, -0.043f), new Vector3(-0.108f, 0.021f, -0.0203f), new Vector3(-0.1227f, 0.0135f, -0.008f), new Vector3(-0.1357f, 0.0072f, 0.0028f) }
            }
        };

        /// <summary>Up on the fingertips, for hitting high or over a ball.</summary>
        public static readonly HandPose HighOpen = new HandPose
        {
            CueHeight = 0.066f,
            Wrist = new Vector3(-0.068f, 0.053f, -0.108f),
            Thumb = new[] { new Vector3(-0.036f, 0.041f, -0.078f), new Vector3(0.003f, 0.041f, -0.05f), new Vector3(0.0165f, 0.0515f, -0.024f), new Vector3(0.0165f, 0.0625f, -0.002f) },
            Fingers = new[]
            {
                new[] { new Vector3(-0.022f, 0.054f, -0.02f), new Vector3(-0.0255f, 0.046f, 0.025f), new Vector3(-0.028f, 0.027f, 0.042f), new Vector3(-0.0295f, 0.0085f, 0.052f) },
                new[] { new Vector3(-0.044f, 0.056f, -0.016f), new Vector3(-0.058f, 0.047f, 0.031f), new Vector3(-0.0655f, 0.027f, 0.052f), new Vector3(-0.0705f, 0.0085f, 0.064f) },
                new[] { new Vector3(-0.064f, 0.052f, -0.025f), new Vector3(-0.087f, 0.043f, 0.0125f), new Vector3(-0.0995f, 0.025f, 0.0305f), new Vector3(-0.1085f, 0.008f, 0.042f) },
                new[] { new Vector3(-0.081f, 0.045f, -0.04f), new Vector3(-0.1068f, 0.037f, -0.0185f), new Vector3(-0.1195f, 0.022f, -0.0075f), new Vector3(-0.129f, 0.0075f, -0.0005f) }
            }
        };

        /// <summary>The index finger loops over the cue and meets the thumb.</summary>
        public static readonly HandPose Closed = new HandPose
        {
            CueHeight = 0.052f,
            Wrist = new Vector3(-0.068f, 0.041f, -0.108f),
            Thumb = new[] { new Vector3(-0.036f, 0.025f, -0.078f), new Vector3(0.001f, 0.02f, -0.05f), new Vector3(0.016f, 0.0275f, -0.02f), new Vector3(0.0142f, 0.0385f, 0.0085f) },
            Fingers = new[]
            {
                // A tight ring around the cue: every joint is one finger and half a cue away from its axis. The
                // tip presses on the side of the thumb. Meeting it end to end looks like a claw.
                new[] { new Vector3(-0.0235f, 0.039f, -0.028f), new Vector3(-0.016f, 0.0585f, 0.011f), new Vector3(0.0072f, 0.0658f, 0.0215f), new Vector3(0.0205f, 0.0445f, 0.019f) },
                new[] { new Vector3(-0.044f, 0.037f, -0.018f), new Vector3(-0.056f, 0.0305f, 0.0295f), new Vector3(-0.0625f, 0.0185f, 0.0565f), new Vector3(-0.067f, 0.0085f, 0.0775f) },
                new[] { new Vector3(-0.064f, 0.034f, -0.027f), new Vector3(-0.0875f, 0.028f, 0.0125f), new Vector3(-0.101f, 0.017f, 0.035f), new Vector3(-0.1118f, 0.008f, 0.0533f) },
                new[] { new Vector3(-0.081f, 0.028f, -0.043f), new Vector3(-0.1078f, 0.023f, -0.0205f), new Vector3(-0.1224f, 0.015f, -0.0083f), new Vector3(-0.1354f, 0.0075f, 0.0026f) }
            }
        };

        /// <summary>Flat on the wooden rail. The cue slides on the wood between index and middle finger.</summary>
        public static readonly HandPose Rail = new HandPose
        {
            CueHeight = 0.0125f,
            Wrist = new Vector3(-0.064f, 0.037f, -0.112f),
            Thumb = new[] { new Vector3(-0.044f, 0.02f, -0.082f), new Vector3(-0.026f, 0.014f, -0.055f), new Vector3(-0.0215f, 0.011f, -0.03f), new Vector3(-0.021f, 0.009f, -0.012f) },
            Fingers = new[]
            {
                new[] { new Vector3(-0.026f, 0.029f, -0.032f), new Vector3(-0.006f, 0.033f, 0.002f), new Vector3(0.0175f, 0.023f, 0.02f), new Vector3(0.021f, 0.009f, 0.036f) },
                new[] { new Vector3(-0.045f, 0.028f, -0.024f), new Vector3(-0.0405f, 0.0235f, 0.0225f), new Vector3(-0.035f, 0.0145f, 0.046f), new Vector3(-0.031f, 0.009f, 0.065f) },
                new[] { new Vector3(-0.066f, 0.026f, -0.03f), new Vector3(-0.074f, 0.022f, 0.0125f), new Vector3(-0.079f, 0.014f, 0.037f), new Vector3(-0.0825f, 0.0085f, 0.056f) },
                new[] { new Vector3(-0.084f, 0.023f, -0.043f), new Vector3(-0.1035f, 0.019f, -0.0135f), new Vector3(-0.1135f, 0.013f, 0.003f), new Vector3(-0.122f, 0.0085f, 0.0165f) }
            }
        };
    }
}
