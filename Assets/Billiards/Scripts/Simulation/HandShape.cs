using Billiards.Core;
using UnityEngine;

namespace Billiards.Simulation
{
    /// <summary>A round rod: one bone with the flesh around it.</summary>
    internal readonly struct Rod
    {
        public readonly Vector3 From;
        public readonly Vector3 To;
        public readonly float Radius;

        public Rod(Vector3 from, Vector3 to, float radius)
        {
            From = from;
            To = to;
            Radius = radius;
        }
    }

    /// <summary>
    /// A bridge hand as the rods it is made of, in metres: x to the right of the cue, y up from the surface it stands
    /// on, z towards the cue ball, with the cue resting at x = z = 0. The joints are those of HandPose in the editor
    /// code; both come from the same skeleton.
    /// </summary>
    internal sealed class HandShape
    {
        /// <summary>Height of the cue's axis above the surface.</summary>
        public float CueHeight;

        /// <summary>The fingertips that stand on the surface.</summary>
        public Vector3[] Tips;
        public Rod[] Rods;

        /// <summary>Where the arm begins. It keeps its direction while the hand tips up.</summary>
        public Vector3 Wrist;
        public Vector3 Arm = new Vector3(-0.0837f, 0.0739f, -0.2462f);
        public const float ArmRadius = 0.033f;

        public static HandShape Of(Bridge bridge) => All[(int)bridge];

        /// <summary>The high bridge for a steep cue.</summary>
        public static HandShape Steep => All[All.Length - 1];

        /// <summary>In the order of Bridge, without the rest. The steep one comes last.</summary>
        private static readonly HandShape[] All =
        {
            new HandShape
            {
                CueHeight = 0.04f,
                Tips = new[] { new Vector3(-0.0026f, 0.0077f, 0.0847f), new Vector3(-0.0332f, 0.0073f, 0.1003f), new Vector3(-0.0655f, 0.007f, 0.0889f), new Vector3(-0.0981f, 0.0063f, 0.0562f) },
                Wrist = new Vector3(-0.0433f, 0.0223f, -0.0873f),
                Rods = new[]
                {
                    new Rod(new Vector3(-0.01f, 0.0241f, 0f), new Vector3(-0.0053f, 0.0255f, 0.0427f), 0.0083f),
                    new Rod(new Vector3(-0.0053f, 0.0255f, 0.0427f), new Vector3(-0.0035f, 0.0184f, 0.0666f), 0.0083f),
                    new Rod(new Vector3(-0.0035f, 0.0184f, 0.0666f), new Vector3(-0.0026f, 0.0077f, 0.0847f), 0.0083f),
                    new Rod(new Vector3(-0.0303f, 0.0283f, 0.0058f), new Vector3(-0.031f, 0.025f, 0.0527f), 0.0083f),
                    new Rod(new Vector3(-0.031f, 0.025f, 0.0527f), new Vector3(-0.0321f, 0.0166f, 0.0804f), 0.0083f),
                    new Rod(new Vector3(-0.0321f, 0.0166f, 0.0804f), new Vector3(-0.0332f, 0.0073f, 0.1003f), 0.0083f),
                    new Rod(new Vector3(-0.0508f, 0.0283f, 0.0017f), new Vector3(-0.0573f, 0.0245f, 0.044f), 0.008f),
                    new Rod(new Vector3(-0.0573f, 0.0245f, 0.044f), new Vector3(-0.0618f, 0.0164f, 0.0694f), 0.008f),
                    new Rod(new Vector3(-0.0618f, 0.0164f, 0.0694f), new Vector3(-0.0655f, 0.007f, 0.0889f), 0.008f),
                    new Rod(new Vector3(-0.0701f, 0.025f, -0.0065f), new Vector3(-0.083f, 0.0213f, 0.0236f), 0.0072f),
                    new Rod(new Vector3(-0.083f, 0.0213f, 0.0236f), new Vector3(-0.0909f, 0.0148f, 0.0408f), 0.0072f),
                    new Rod(new Vector3(-0.0909f, 0.0148f, 0.0408f), new Vector3(-0.0981f, 0.0063f, 0.0562f), 0.0072f),
                    new Rod(new Vector3(-0.0221f, 0.0107f, -0.063f), new Vector3(0.0061f, 0.0205f, -0.0306f), 0.0095f),
                    new Rod(new Vector3(0.0061f, 0.0205f, -0.0306f), new Vector3(0.0119f, 0.0296f, 0.0006f), 0.0095f),
                    new Rod(new Vector3(0.0119f, 0.0296f, 0.0006f), new Vector3(0.028f, 0.0358f, 0.0213f), 0.0095f),
                    new Rod(new Vector3(-0.0433f, 0.0223f, -0.0873f), new Vector3(-0.01f, 0.0241f, 0f), 0.0165f),
                    new Rod(new Vector3(-0.0433f, 0.0223f, -0.0873f), new Vector3(-0.0701f, 0.025f, -0.0065f), 0.0165f)
                }
            },
            new HandShape
            {
                CueHeight = 0.055f,
                Tips = new[] { new Vector3(-0.0085f, 0.0071f, 0.076f), new Vector3(-0.0368f, 0.0071f, 0.0897f), new Vector3(-0.0677f, 0.0069f, 0.0786f), new Vector3(-0.0976f, 0.0062f, 0.047f) },
                Wrist = new Vector3(-0.0471f, 0.0368f, -0.0869f),
                Rods = new[]
                {
                    new Rod(new Vector3(-0.0138f, 0.045f, 0f), new Vector3(-0.0097f, 0.0375f, 0.0421f), 0.0083f),
                    new Rod(new Vector3(-0.0097f, 0.0375f, 0.0421f), new Vector3(-0.0086f, 0.0235f, 0.0628f), 0.0083f),
                    new Rod(new Vector3(-0.0086f, 0.0235f, 0.0628f), new Vector3(-0.0085f, 0.0071f, 0.076f), 0.0083f),
                    new Rod(new Vector3(-0.0341f, 0.0491f, 0.0056f), new Vector3(-0.0345f, 0.0404f, 0.0518f), 0.0083f),
                    new Rod(new Vector3(-0.0345f, 0.0404f, 0.0518f), new Vector3(-0.0356f, 0.0241f, 0.0757f), 0.0083f),
                    new Rod(new Vector3(-0.0356f, 0.0241f, 0.0757f), new Vector3(-0.0368f, 0.0071f, 0.0897f), 0.0083f),
                    new Rod(new Vector3(-0.0547f, 0.0483f, 0.0015f), new Vector3(-0.0608f, 0.0392f, 0.0431f), 0.008f),
                    new Rod(new Vector3(-0.0608f, 0.0392f, 0.0431f), new Vector3(-0.0647f, 0.0238f, 0.0649f), 0.008f),
                    new Rod(new Vector3(-0.0647f, 0.0238f, 0.0649f), new Vector3(-0.0677f, 0.0069f, 0.0786f), 0.008f),
                    new Rod(new Vector3(-0.0738f, 0.044f, -0.0065f), new Vector3(-0.0863f, 0.0339f, 0.0224f), 0.0072f),
                    new Rod(new Vector3(-0.0863f, 0.0339f, 0.0224f), new Vector3(-0.0927f, 0.0213f, 0.0366f), 0.0072f),
                    new Rod(new Vector3(-0.0927f, 0.0213f, 0.0366f), new Vector3(-0.0976f, 0.0062f, 0.047f), 0.0072f),
                    new Rod(new Vector3(-0.0256f, 0.0273f, -0.0619f), new Vector3(0.0027f, 0.0366f, -0.0295f), 0.0095f),
                    new Rod(new Vector3(0.0027f, 0.0366f, -0.0295f), new Vector3(0.0125f, 0.0449f, 0.0009f), 0.0095f),
                    new Rod(new Vector3(0.0125f, 0.0449f, 0.0009f), new Vector3(0.028f, 0.0509f, 0.0222f), 0.0095f),
                    new Rod(new Vector3(-0.0471f, 0.0368f, -0.0869f), new Vector3(-0.0138f, 0.045f, 0f), 0.0165f),
                    new Rod(new Vector3(-0.0471f, 0.0368f, -0.0869f), new Vector3(-0.0738f, 0.044f, -0.0065f), 0.0165f)
                }
            },
            new HandShape
            {
                CueHeight = 0.036f,
                Tips = new[] { new Vector3(-0.0139f, 0.0076f, 0.0995f), new Vector3(-0.0626f, 0.0071f, 0.0987f), new Vector3(-0.0938f, 0.0064f, 0.0748f) },
                Wrist = new Vector3(-0.0701f, 0.0246f, -0.0766f),
                Rods = new[]
                {
                    new Rod(new Vector3(-0.0181f, 0.0373f, 0f), new Vector3(0.0012f, 0.0593f, 0.0315f), 0.0083f),
                    new Rod(new Vector3(0.0012f, 0.0593f, 0.0315f), new Vector3(0.0137f, 0.043f, 0.0456f), 0.0083f),
                    new Rod(new Vector3(0.0137f, 0.043f, 0.0456f), new Vector3(0.0165f, 0.0222f, 0.0454f), 0.0083f),
                    new Rod(new Vector3(-0.0367f, 0.0365f, 0.0107f), new Vector3(-0.0264f, 0.0309f, 0.0562f), 0.0083f),
                    new Rod(new Vector3(-0.0264f, 0.0309f, 0.0562f), new Vector3(-0.0194f, 0.0197f, 0.082f), 0.0083f),
                    new Rod(new Vector3(-0.0194f, 0.0197f, 0.082f), new Vector3(-0.0139f, 0.0076f, 0.0995f), 0.0083f),
                    new Rod(new Vector3(-0.057f, 0.0313f, 0.0117f), new Vector3(-0.061f, 0.0272f, 0.0543f), 0.008f),
                    new Rod(new Vector3(-0.061f, 0.0272f, 0.0543f), new Vector3(-0.0623f, 0.0179f, 0.0796f), 0.008f),
                    new Rod(new Vector3(-0.0623f, 0.0179f, 0.0796f), new Vector3(-0.0626f, 0.0071f, 0.0987f), 0.008f),
                    new Rod(new Vector3(-0.0762f, 0.0231f, 0.0083f), new Vector3(-0.0856f, 0.0212f, 0.0398f), 0.0072f),
                    new Rod(new Vector3(-0.0856f, 0.0212f, 0.0398f), new Vector3(-0.0902f, 0.0151f, 0.0583f), 0.0072f),
                    new Rod(new Vector3(-0.0902f, 0.0151f, 0.0583f), new Vector3(-0.0938f, 0.0064f, 0.0748f), 0.0072f),
                    new Rod(new Vector3(-0.0414f, 0.0194f, -0.0585f), new Vector3(-0.0173f, 0.0201f, -0.0217f), 0.0095f),
                    new Rod(new Vector3(-0.0173f, 0.0201f, -0.0217f), new Vector3(-0.0022f, 0.0202f, 0.0076f), 0.0095f),
                    new Rod(new Vector3(-0.0022f, 0.0202f, 0.0076f), new Vector3(0.01f, 0.0203f, 0.0317f), 0.0095f),
                    new Rod(new Vector3(-0.0701f, 0.0246f, -0.0766f), new Vector3(-0.0181f, 0.0373f, 0f), 0.0165f),
                    new Rod(new Vector3(-0.0701f, 0.0246f, -0.0766f), new Vector3(-0.0762f, 0.0231f, 0.0083f), 0.0165f)
                }
            },
            new HandShape
            {
                CueHeight = 0.026f,
                Tips = new[] { new Vector3(0.0162f, 0.0109f, 0.0507f), new Vector3(-0.0108f, 0.0073f, 0.1009f), new Vector3(-0.0566f, 0.007f, 0.1001f), new Vector3(-0.0949f, 0.0063f, 0.0756f) },
                Wrist = new Vector3(-0.072f, 0.0228f, -0.0761f),
                Rods = new[]
                {
                    new Rod(new Vector3(-0.0183f, 0.0296f, 0f), new Vector3(0.0037f, 0.0478f, 0.0321f), 0.0083f),
                    new Rod(new Vector3(0.0037f, 0.0478f, 0.0321f), new Vector3(0.0144f, 0.0316f, 0.0479f), 0.0083f),
                    new Rod(new Vector3(0.0144f, 0.0316f, 0.0479f), new Vector3(0.0162f, 0.0109f, 0.0507f), 0.0083f),
                    new Rod(new Vector3(-0.0367f, 0.0316f, 0.0108f), new Vector3(-0.0239f, 0.0267f, 0.0557f), 0.0083f),
                    new Rod(new Vector3(-0.0239f, 0.0267f, 0.0557f), new Vector3(-0.0163f, 0.0173f, 0.0821f), 0.0083f),
                    new Rod(new Vector3(-0.0163f, 0.0173f, 0.0821f), new Vector3(-0.0108f, 0.0073f, 0.1009f), 0.0083f),
                    new Rod(new Vector3(-0.0576f, 0.0292f, 0.0119f), new Vector3(-0.0572f, 0.0252f, 0.0547f), 0.008f),
                    new Rod(new Vector3(-0.0572f, 0.0252f, 0.0547f), new Vector3(-0.0569f, 0.0168f, 0.0804f), 0.008f),
                    new Rod(new Vector3(-0.0569f, 0.0168f, 0.0804f), new Vector3(-0.0566f, 0.007f, 0.1001f), 0.008f),
                    new Rod(new Vector3(-0.0778f, 0.0237f, 0.0088f), new Vector3(-0.0861f, 0.0208f, 0.0406f), 0.0072f),
                    new Rod(new Vector3(-0.0861f, 0.0208f, 0.0406f), new Vector3(-0.0907f, 0.0147f, 0.059f), 0.0072f),
                    new Rod(new Vector3(-0.0907f, 0.0147f, 0.059f), new Vector3(-0.0949f, 0.0063f, 0.0756f), 0.0072f),
                    new Rod(new Vector3(-0.0443f, 0.014f, -0.0581f), new Vector3(-0.0094f, 0.0132f, -0.0312f), 0.0095f),
                    new Rod(new Vector3(-0.0094f, 0.0132f, -0.0312f), new Vector3(-0.0051f, 0.0107f, 0.0014f), 0.0095f),
                    new Rod(new Vector3(-0.0051f, 0.0107f, 0.0014f), new Vector3(-0.0169f, 0.0083f, 0.0256f), 0.0095f),
                    new Rod(new Vector3(-0.072f, 0.0228f, -0.0761f), new Vector3(-0.0183f, 0.0296f, 0f), 0.0165f),
                    new Rod(new Vector3(-0.072f, 0.0228f, -0.0761f), new Vector3(-0.0778f, 0.0237f, 0.0088f), 0.0165f)
                }
            },
            new HandShape
            {
                CueHeight = 0.09f,
                Tips = new[] { new Vector3(-0.0122f, 0.0073f, 0.0355f), new Vector3(-0.0419f, 0.0073f, 0.0482f), new Vector3(-0.0682f, 0.007f, 0.0395f), new Vector3(-0.0864f, 0.0089f, 0.0177f) },
                Wrist = new Vector3(-0.0513f, 0.1009f, -0.0781f), Arm = new Vector3(-0.38f, 0.17f, -0.24f),
                Rods = new[]
                {
                    new Rod(new Vector3(-0.0074f, 0.0742f, 0f), new Vector3(-0.0072f, 0.0517f, 0.0366f), 0.0083f),
                    new Rod(new Vector3(-0.0072f, 0.0517f, 0.0366f), new Vector3(-0.0095f, 0.0273f, 0.0416f), 0.0083f),
                    new Rod(new Vector3(-0.0095f, 0.0273f, 0.0416f), new Vector3(-0.0122f, 0.0073f, 0.0355f), 0.0083f),
                    new Rod(new Vector3(-0.0266f, 0.076f, 0.0094f), new Vector3(-0.0342f, 0.0557f, 0.0511f), 0.0083f),
                    new Rod(new Vector3(-0.0342f, 0.0557f, 0.0511f), new Vector3(-0.0393f, 0.0276f, 0.0562f), 0.0083f),
                    new Rod(new Vector3(-0.0393f, 0.0276f, 0.0562f), new Vector3(-0.0419f, 0.0073f, 0.0482f), 0.0083f),
                    new Rod(new Vector3(-0.0475f, 0.0771f, 0.0081f), new Vector3(-0.0594f, 0.0537f, 0.0422f), 0.008f),
                    new Rod(new Vector3(-0.0594f, 0.0537f, 0.0422f), new Vector3(-0.0655f, 0.0277f, 0.0462f), 0.008f),
                    new Rod(new Vector3(-0.0655f, 0.0277f, 0.0462f), new Vector3(-0.0682f, 0.007f, 0.0395f), 0.008f),
                    new Rod(new Vector3(-0.0677f, 0.0765f, 0.0018f), new Vector3(-0.0765f, 0.0458f, 0.0101f), 0.0072f),
                    new Rod(new Vector3(-0.0765f, 0.0458f, 0.0101f), new Vector3(-0.0816f, 0.0269f, 0.0142f), 0.0072f),
                    new Rod(new Vector3(-0.0816f, 0.0269f, 0.0142f), new Vector3(-0.0864f, 0.0089f, 0.0177f), 0.0072f),
                    new Rod(new Vector3(-0.0276f, 0.0822f, -0.0618f), new Vector3(0.0068f, 0.0715f, -0.0365f), 0.0095f),
                    new Rod(new Vector3(0.0068f, 0.0715f, -0.0365f), new Vector3(0.0176f, 0.0807f, -0.0068f), 0.0095f),
                    new Rod(new Vector3(0.0176f, 0.0807f, -0.0068f), new Vector3(0.015f, 0.0955f, 0.0157f), 0.0095f),
                    new Rod(new Vector3(-0.0513f, 0.1009f, -0.0781f), new Vector3(-0.0074f, 0.0742f, 0f), 0.0165f),
                    new Rod(new Vector3(-0.0513f, 0.1009f, -0.0781f), new Vector3(-0.0677f, 0.0765f, 0.0018f), 0.0165f)
                }
            }
        };
    }
}
