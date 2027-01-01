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

        /// <summary>From the wrist to where the sleeve ends. Has to lead out of the picture.</summary>
        public Vector3 Arm = new Vector3(-0.0837f, 0.0739f, -0.2462f);

        /// <summary>How the finished hand is turned. Its joints are given as if it lay palm down.</summary>
        public Quaternion Turn = Quaternion.identity;

        /// <summary>How high it hangs over the table. 0 for hands that stand on it.</summary>
        public float Lift;

        /// <summary>Where the turned hand belongs, so that the cue still runs through the same place.</summary>
        public Vector3 Place => Vector3.up * (CueHeight + Lift) - Turn * (Vector3.up * CueHeight);

        /// <summary>From the root of the thumb to its tip.</summary>
        public Vector3[] Thumb;

        /// <summary>Index to little finger, each from knuckle to tip.</summary>
        public Vector3[][] Fingers;

        // All four come from one skeleton: bones of fixed length, a palm that keeps its shape, and joints that only bend
        // the way real ones do. A solver looked for the angles at which the fingertips stand on the table and the cue
        // lies on the hand. So don't move single joints here: a finger would get longer or shorter.

        /// <summary>Low and flat: the cue lies between the thumb and the knuckle of the index finger.</summary>
        public static readonly HandPose Open = new HandPose
        {
            CueHeight = 0.04f,
            Wrist = new Vector3(-0.0433f, 0.0223f, -0.0873f),
            Thumb = new[] { new Vector3(-0.0221f, 0.0107f, -0.063f), new Vector3(0.0061f, 0.0205f, -0.0306f), new Vector3(0.0119f, 0.0296f, 0.0006f), new Vector3(0.028f, 0.0358f, 0.0213f) },
            Fingers = new[]
            {
                new[] { new Vector3(-0.01f, 0.0241f, 0f), new Vector3(-0.0053f, 0.0255f, 0.0427f), new Vector3(-0.0035f, 0.0184f, 0.0666f), new Vector3(-0.0026f, 0.0077f, 0.0847f) },
                new[] { new Vector3(-0.0303f, 0.0283f, 0.0058f), new Vector3(-0.031f, 0.025f, 0.0527f), new Vector3(-0.0321f, 0.0166f, 0.0804f), new Vector3(-0.0332f, 0.0073f, 0.1003f) },
                new[] { new Vector3(-0.0508f, 0.0283f, 0.0017f), new Vector3(-0.0573f, 0.0245f, 0.044f), new Vector3(-0.0618f, 0.0164f, 0.0694f), new Vector3(-0.0655f, 0.007f, 0.0889f) },
                new[] { new Vector3(-0.0701f, 0.025f, -0.0065f), new Vector3(-0.083f, 0.0213f, 0.0236f), new Vector3(-0.0909f, 0.0148f, 0.0408f), new Vector3(-0.0981f, 0.0063f, 0.0562f) }
            }
        };

        /// <summary>Up on the fingertips, for hitting high or over a ball.</summary>
        public static readonly HandPose HighOpen = new HandPose
        {
            CueHeight = 0.055f,
            Wrist = new Vector3(-0.0471f, 0.0368f, -0.0869f),
            Thumb = new[] { new Vector3(-0.0256f, 0.0273f, -0.0619f), new Vector3(0.0027f, 0.0366f, -0.0295f), new Vector3(0.0125f, 0.0449f, 0.0009f), new Vector3(0.028f, 0.0509f, 0.0222f) },
            Fingers = new[]
            {
                new[] { new Vector3(-0.0138f, 0.045f, 0f), new Vector3(-0.0097f, 0.0375f, 0.0421f), new Vector3(-0.0086f, 0.0235f, 0.0628f), new Vector3(-0.0085f, 0.0071f, 0.076f) },
                new[] { new Vector3(-0.0341f, 0.0491f, 0.0056f), new Vector3(-0.0345f, 0.0404f, 0.0518f), new Vector3(-0.0356f, 0.0241f, 0.0757f), new Vector3(-0.0368f, 0.0071f, 0.0897f) },
                new[] { new Vector3(-0.0547f, 0.0483f, 0.0015f), new Vector3(-0.0608f, 0.0392f, 0.0431f), new Vector3(-0.0647f, 0.0238f, 0.0649f), new Vector3(-0.0677f, 0.0069f, 0.0786f) },
                new[] { new Vector3(-0.0738f, 0.044f, -0.0065f), new Vector3(-0.0863f, 0.0339f, 0.0224f), new Vector3(-0.0927f, 0.0213f, 0.0366f), new Vector3(-0.0976f, 0.0062f, 0.047f) }
            }
        };

        /// <summary>The index finger loops over the cue and meets the thumb.</summary>
        public static readonly HandPose Closed = new HandPose
        {
            CueHeight = 0.036f,
            Wrist = new Vector3(-0.0701f, 0.0246f, -0.0766f),
            Thumb = new[] { new Vector3(-0.0414f, 0.0194f, -0.0585f), new Vector3(-0.0173f, 0.0201f, -0.0217f), new Vector3(-0.0022f, 0.0202f, 0.0076f), new Vector3(0.01f, 0.0203f, 0.0317f) },
            Fingers = new[]
            {
                new[] { new Vector3(-0.0181f, 0.0373f, 0f), new Vector3(0.0012f, 0.0593f, 0.0315f), new Vector3(0.0137f, 0.043f, 0.0456f), new Vector3(0.0165f, 0.0222f, 0.0454f) },
                new[] { new Vector3(-0.0367f, 0.0365f, 0.0107f), new Vector3(-0.0264f, 0.0309f, 0.0562f), new Vector3(-0.0194f, 0.0197f, 0.082f), new Vector3(-0.0139f, 0.0076f, 0.0995f) },
                new[] { new Vector3(-0.057f, 0.0313f, 0.0117f), new Vector3(-0.061f, 0.0272f, 0.0543f), new Vector3(-0.0623f, 0.0179f, 0.0796f), new Vector3(-0.0626f, 0.0071f, 0.0987f) },
                new[] { new Vector3(-0.0762f, 0.0231f, 0.0083f), new Vector3(-0.0856f, 0.0212f, 0.0398f), new Vector3(-0.0902f, 0.0151f, 0.0583f), new Vector3(-0.0938f, 0.0064f, 0.0748f) }
            }
        };

        /// <summary>Flat on the wooden rail. The index finger lies over the cue and holds it.</summary>
        public static readonly HandPose Rail = new HandPose
        {
            CueHeight = 0.026f,
            Wrist = new Vector3(-0.072f, 0.0228f, -0.0761f),
            Thumb = new[] { new Vector3(-0.0443f, 0.014f, -0.0581f), new Vector3(-0.0094f, 0.0132f, -0.0312f), new Vector3(-0.0051f, 0.0107f, 0.0014f), new Vector3(-0.0169f, 0.0083f, 0.0256f) },
            Fingers = new[]
            {
                new[] { new Vector3(-0.0183f, 0.0296f, 0f), new Vector3(0.0037f, 0.0478f, 0.0321f), new Vector3(0.0144f, 0.0316f, 0.0479f), new Vector3(0.0162f, 0.0109f, 0.0507f) },
                new[] { new Vector3(-0.0367f, 0.0316f, 0.0108f), new Vector3(-0.0239f, 0.0267f, 0.0557f), new Vector3(-0.0163f, 0.0173f, 0.0821f), new Vector3(-0.0108f, 0.0073f, 0.1009f) },
                new[] { new Vector3(-0.0576f, 0.0292f, 0.0119f), new Vector3(-0.0572f, 0.0252f, 0.0547f), new Vector3(-0.0569f, 0.0168f, 0.0804f), new Vector3(-0.0566f, 0.007f, 0.1001f) },
                new[] { new Vector3(-0.0778f, 0.0237f, 0.0088f), new Vector3(-0.0861f, 0.0208f, 0.0406f), new Vector3(-0.0907f, 0.0147f, 0.059f), new Vector3(-0.0949f, 0.0063f, 0.0756f) }
            }
        };

        /// <summary>The high bridge for a steep cue: it stands on four nearly straight fingers, and the cue runs down beside the thumb.</summary>
        public static readonly HandPose Steep = new HandPose
        {
            CueHeight = 0.101f,
            Wrist = new Vector3(-0.0738f, 0.1242f, -0.0643f),
            Arm = new Vector3(-0.35f, 0.21f, -0.24f),
            Thumb = new[] { new Vector3(-0.0457f, 0.1095f, -0.0511f), new Vector3(-0.0036f, 0.1171f, -0.0409f), new Vector3(0.0269f, 0.1196f, -0.0286f), new Vector3(0.0491f, 0.1177f, -0.0134f) },
            Fingers = new[]
            {
                new[] { new Vector3(-0.023f, 0.0959f, 0.0088f), new Vector3(-0.0071f, 0.0577f, 0.0206f), new Vector3(0.0002f, 0.0338f, 0.0205f), new Vector3(0.0054f, 0.0137f, 0.0173f) },
                new[] { new Vector3(-0.0418f, 0.0909f, 0.0178f), new Vector3(-0.0289f, 0.0488f, 0.034f), new Vector3(-0.0233f, 0.0208f, 0.0288f), new Vector3(-0.0228f, 0.0054f, 0.013f) },
                new[] { new Vector3(-0.0623f, 0.0868f, 0.0162f), new Vector3(-0.0568f, 0.0504f, 0.0383f), new Vector3(-0.0532f, 0.0256f, 0.0484f), new Vector3(-0.0502f, 0.0054f, 0.0567f) },
                new[] { new Vector3(-0.0818f, 0.0822f, 0.0093f), new Vector3(-0.0836f, 0.0517f, 0.0216f), new Vector3(-0.0836f, 0.0317f, 0.0234f), new Vector3(-0.0829f, 0.0128f, 0.0224f) }
            }
        };

        /// <summary>For a cue that comes almost straight down: an open hand with the palm up that hangs over the table.</summary>
        public static readonly HandPose Air = new HandPose
        {
            CueHeight = 0.06f,
            Wrist = new Vector3(-0.0439f, 0.0587f, -0.1039f),
            Arm = new Vector3(-0.4f, -0.02f, -0.2f),
            Turn = Quaternion.LookRotation(new Vector3(0.9397f, 0f, 0.342f), new Vector3(0f, -1f, 0f)),
            Lift = 0.13f,
            Thumb = new[] { new Vector3(-0.0237f, 0.0487f, -0.078f), new Vector3(-0.0037f, 0.0439f, -0.0391f), new Vector3(0.0111f, 0.0403f, -0.0099f), new Vector3(0.0252f, 0.0372f, 0.013f) },
            Fingers = new[]
            {
                new[] { new Vector3(-0.0175f, 0.0628f, -0.0143f), new Vector3(-0.0143f, 0.0602f, 0.0285f), new Vector3(-0.0126f, 0.0527f, 0.0522f), new Vector3(-0.0114f, 0.0436f, 0.0711f) },
                new[] { new Vector3(-0.0383f, 0.0654f, -0.0101f), new Vector3(-0.0369f, 0.062f, 0.0368f), new Vector3(-0.0363f, 0.0529f, 0.0643f), new Vector3(-0.0359f, 0.0431f, 0.084f) },
                new[] { new Vector3(-0.0585f, 0.0638f, -0.0157f), new Vector3(-0.0609f, 0.0604f, 0.0271f), new Vector3(-0.0624f, 0.0519f, 0.0526f), new Vector3(-0.0637f, 0.042f, 0.0722f) },
                new[] { new Vector3(-0.0767f, 0.059f, -0.0254f), new Vector3(-0.0819f, 0.0564f, 0.0071f), new Vector3(-0.085f, 0.0501f, 0.0258f), new Vector3(-0.0878f, 0.0415f, 0.0425f) }
            }
        };
    }
}
