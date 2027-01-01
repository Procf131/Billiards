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
                CueHeight = 0.041f,
                Tips = new[] { new Vector3(-0.0246f, 0.0073f, 0.0759f), new Vector3(-0.0668f, 0.0073f, 0.0814f), new Vector3(-0.1024f, 0.0071f, 0.0588f), new Vector3(-0.1215f, 0.0064f, 0.0228f) },
                Wrist = new Vector3(-0.0408f, 0.0289f, -0.0903f),
                Rods = new[]
                {
                    new Rod(new Vector3(-0.0166f, 0.0297f, 0f), new Vector3(-0.014f, 0.036f, 0.0425f), 0.0083f),
                    new Rod(new Vector3(-0.014f, 0.036f, 0.0425f), new Vector3(-0.0187f, 0.0232f, 0.0635f), 0.0083f),
                    new Rod(new Vector3(-0.0187f, 0.0232f, 0.0635f), new Vector3(-0.0246f, 0.0073f, 0.0759f), 0.0083f),
                    new Rod(new Vector3(-0.0356f, 0.0392f, 0.0032f), new Vector3(-0.0468f, 0.0402f, 0.0489f), 0.0083f),
                    new Rod(new Vector3(-0.0468f, 0.0402f, 0.0489f), new Vector3(-0.058f, 0.0242f, 0.0704f), 0.0083f),
                    new Rod(new Vector3(-0.058f, 0.0242f, 0.0704f), new Vector3(-0.0668f, 0.0073f, 0.0814f), 0.0083f),
                    new Rod(new Vector3(-0.055f, 0.0439f, -0.0032f), new Vector3(-0.0772f, 0.0398f, 0.0334f), 0.008f),
                    new Rod(new Vector3(-0.0772f, 0.0398f, 0.0334f), new Vector3(-0.0917f, 0.0241f, 0.0499f), 0.008f),
                    new Rod(new Vector3(-0.0917f, 0.0241f, 0.0499f), new Vector3(-0.1024f, 0.0071f, 0.0588f), 0.008f),
                    new Rod(new Vector3(-0.0736f, 0.0448f, -0.0133f), new Vector3(-0.0968f, 0.0311f, 0.0057f), 0.0072f),
                    new Rod(new Vector3(-0.0968f, 0.0311f, 0.0057f), new Vector3(-0.11f, 0.0195f, 0.0153f), 0.0072f),
                    new Rod(new Vector3(-0.11f, 0.0195f, 0.0153f), new Vector3(-0.1215f, 0.0064f, 0.0228f), 0.0072f),
                    new Rod(new Vector3(-0.0257f, 0.0145f, -0.0631f), new Vector3(0.0019f, 0.0228f, -0.0298f), 0.0095f),
                    new Rod(new Vector3(0.0019f, 0.0228f, -0.0298f), new Vector3(0.0155f, 0.0328f, -0.0015f), 0.0095f),
                    new Rod(new Vector3(0.0155f, 0.0328f, -0.0015f), new Vector3(0.0159f, 0.0448f, 0.0227f), 0.0095f),
                    new Rod(new Vector3(-0.0408f, 0.0289f, -0.0903f), new Vector3(-0.0166f, 0.0297f, 0f), 0.0165f),
                    new Rod(new Vector3(-0.0408f, 0.0289f, -0.0903f), new Vector3(-0.0736f, 0.0448f, -0.0133f), 0.0165f)
                }
            },
            new HandShape
            {
                CueHeight = 0.057f,
                Tips = new[] { new Vector3(-0.0214f, 0.0073f, 0.0575f), new Vector3(-0.0616f, 0.0073f, 0.0644f), new Vector3(-0.094f, 0.007f, 0.0462f), new Vector3(-0.113f, 0.0069f, 0.0163f) },
                Wrist = new Vector3(-0.044f, 0.0546f, -0.0897f),
                Rods = new[]
                {
                    new Rod(new Vector3(-0.0179f, 0.0513f, 0f), new Vector3(-0.0123f, 0.048f, 0.0425f), 0.0083f),
                    new Rod(new Vector3(-0.0123f, 0.048f, 0.0425f), new Vector3(-0.0159f, 0.0276f, 0.0565f), 0.0083f),
                    new Rod(new Vector3(-0.0159f, 0.0276f, 0.0565f), new Vector3(-0.0214f, 0.0073f, 0.0575f), 0.0083f),
                    new Rod(new Vector3(-0.0375f, 0.0588f, 0.0042f), new Vector3(-0.0468f, 0.0524f, 0.0498f), 0.0083f),
                    new Rod(new Vector3(-0.0468f, 0.0524f, 0.0498f), new Vector3(-0.0557f, 0.0284f, 0.0635f), 0.0083f),
                    new Rod(new Vector3(-0.0557f, 0.0284f, 0.0635f), new Vector3(-0.0616f, 0.0073f, 0.0644f), 0.0083f),
                    new Rod(new Vector3(-0.0574f, 0.0622f, -0.0015f), new Vector3(-0.0771f, 0.0507f, 0.035f), 0.008f),
                    new Rod(new Vector3(-0.0771f, 0.0507f, 0.035f), new Vector3(-0.0878f, 0.0281f, 0.0452f), 0.008f),
                    new Rod(new Vector3(-0.0878f, 0.0281f, 0.0452f), new Vector3(-0.094f, 0.007f, 0.0462f), 0.008f),
                    new Rod(new Vector3(-0.0762f, 0.0621f, -0.0113f), new Vector3(-0.0939f, 0.0382f, 0.0029f), 0.0072f),
                    new Rod(new Vector3(-0.0939f, 0.0382f, 0.0029f), new Vector3(-0.1041f, 0.0227f, 0.0105f), 0.0072f),
                    new Rod(new Vector3(-0.1041f, 0.0227f, 0.0105f), new Vector3(-0.113f, 0.0069f, 0.0163f), 0.0072f),
                    new Rod(new Vector3(-0.027f, 0.0397f, -0.0638f), new Vector3(0.0045f, 0.0414f, -0.0331f), 0.0095f),
                    new Rod(new Vector3(0.0045f, 0.0414f, -0.0331f), new Vector3(0.0182f, 0.049f, -0.0041f), 0.0095f),
                    new Rod(new Vector3(0.0182f, 0.049f, -0.0041f), new Vector3(0.0154f, 0.0607f, 0.0201f), 0.0095f),
                    new Rod(new Vector3(-0.044f, 0.0546f, -0.0897f), new Vector3(-0.0179f, 0.0513f, 0f), 0.0165f),
                    new Rod(new Vector3(-0.044f, 0.0546f, -0.0897f), new Vector3(-0.0762f, 0.0621f, -0.0113f), 0.0165f)
                }
            },
            new HandShape
            {
                CueHeight = 0.047f,
                Tips = new[] { new Vector3(-0.0816f, 0.0073f, 0.0818f), new Vector3(-0.1203f, 0.0071f, 0.0609f), new Vector3(-0.141f, 0.0064f, 0.0254f) },
                Wrist = new Vector3(-0.0548f, 0.0322f, -0.0892f),
                Rods = new[]
                {
                    new Rod(new Vector3(-0.0384f, 0.0545f, 0f), new Vector3(-0.0067f, 0.0711f, 0.0238f), 0.0083f),
                    new Rod(new Vector3(-0.0067f, 0.0711f, 0.0238f), new Vector3(0.0109f, 0.0585f, 0.0364f), 0.0083f),
                    new Rod(new Vector3(0.0109f, 0.0585f, 0.0364f), new Vector3(0.0192f, 0.0401f, 0.0421f), 0.0083f),
                    new Rod(new Vector3(-0.0595f, 0.0517f, 0.0028f), new Vector3(-0.0764f, 0.0423f, 0.0457f), 0.0083f),
                    new Rod(new Vector3(-0.0764f, 0.0423f, 0.0457f), new Vector3(-0.081f, 0.0246f, 0.0682f), 0.0083f),
                    new Rod(new Vector3(-0.081f, 0.0246f, 0.0682f), new Vector3(-0.0816f, 0.0073f, 0.0818f), 0.0083f),
                    new Rod(new Vector3(-0.0779f, 0.0438f, -0.0036f), new Vector3(-0.1056f, 0.0406f, 0.0291f), 0.008f),
                    new Rod(new Vector3(-0.1056f, 0.0406f, 0.0291f), new Vector3(-0.1161f, 0.0245f, 0.0482f), 0.008f),
                    new Rod(new Vector3(-0.1161f, 0.0245f, 0.0482f), new Vector3(-0.1203f, 0.0071f, 0.0609f), 0.008f),
                    new Rod(new Vector3(-0.0933f, 0.0329f, -0.0133f), new Vector3(-0.1211f, 0.0319f, 0.0045f), 0.0072f),
                    new Rod(new Vector3(-0.1211f, 0.0319f, 0.0045f), new Vector3(-0.1333f, 0.0208f, 0.0158f), 0.0072f),
                    new Rod(new Vector3(-0.1333f, 0.0208f, 0.0158f), new Vector3(-0.141f, 0.0064f, 0.0254f), 0.0072f),
                    new Rod(new Vector3(-0.0351f, 0.0315f, -0.0612f), new Vector3(-0.0148f, 0.0317f, -0.0221f), 0.0095f),
                    new Rod(new Vector3(-0.0148f, 0.0317f, -0.0221f), new Vector3(-0.0015f, 0.0311f, 0.008f), 0.0095f),
                    new Rod(new Vector3(-0.0015f, 0.0311f, 0.008f), new Vector3(0.0136f, 0.0324f, 0.0304f), 0.0095f),
                    new Rod(new Vector3(-0.0548f, 0.0322f, -0.0892f), new Vector3(-0.0384f, 0.0545f, 0f), 0.0165f),
                    new Rod(new Vector3(-0.0548f, 0.0322f, -0.0892f), new Vector3(-0.0933f, 0.0329f, -0.0133f), 0.0165f)
                }
            },
            new HandShape
            {
                CueHeight = 0.026f,
                Tips = new[] { new Vector3(0.0166f, 0.0108f, 0.0537f), new Vector3(-0.0263f, 0.0074f, 0.0938f), new Vector3(-0.0873f, 0.0071f, 0.0862f), new Vector3(-0.1162f, 0.0065f, 0.0568f) },
                Wrist = new Vector3(-0.0751f, 0.033f, -0.0733f),
                Rods = new[]
                {
                    new Rod(new Vector3(-0.0177f, 0.0414f, 0f), new Vector3(0.0095f, 0.0484f, 0.0326f), 0.0083f),
                    new Rod(new Vector3(0.0095f, 0.0484f, 0.0326f), new Vector3(0.0178f, 0.0311f, 0.0486f), 0.0083f),
                    new Rod(new Vector3(0.0178f, 0.0311f, 0.0486f), new Vector3(0.0166f, 0.0108f, 0.0537f), 0.0083f),
                    new Rod(new Vector3(-0.0352f, 0.0473f, 0.0109f), new Vector3(-0.0278f, 0.0417f, 0.057f), 0.0083f),
                    new Rod(new Vector3(-0.0278f, 0.0417f, 0.057f), new Vector3(-0.0261f, 0.025f, 0.0805f), 0.0083f),
                    new Rod(new Vector3(-0.0261f, 0.025f, 0.0805f), new Vector3(-0.0263f, 0.0074f, 0.0938f), 0.0083f),
                    new Rod(new Vector3(-0.0561f, 0.0481f, 0.0129f), new Vector3(-0.0719f, 0.0375f, 0.0514f), 0.008f),
                    new Rod(new Vector3(-0.0719f, 0.0375f, 0.0514f), new Vector3(-0.0809f, 0.0227f, 0.0721f), 0.008f),
                    new Rod(new Vector3(-0.0809f, 0.0227f, 0.0721f), new Vector3(-0.0873f, 0.0071f, 0.0862f), 0.008f),
                    new Rod(new Vector3(-0.077f, 0.0452f, 0.0109f), new Vector3(-0.0961f, 0.0301f, 0.0332f), 0.0072f),
                    new Rod(new Vector3(-0.0961f, 0.0301f, 0.0332f), new Vector3(-0.1069f, 0.0189f, 0.0458f), 0.0072f),
                    new Rod(new Vector3(-0.1069f, 0.0189f, 0.0458f), new Vector3(-0.1162f, 0.0065f, 0.0568f), 0.0072f),
                    new Rod(new Vector3(-0.048f, 0.0226f, -0.0549f), new Vector3(-0.0125f, 0.0161f, -0.0298f), 0.0095f),
                    new Rod(new Vector3(-0.0125f, 0.0161f, -0.0298f), new Vector3(-0.0073f, 0.0112f, 0.0024f), 0.0095f),
                    new Rod(new Vector3(-0.0073f, 0.0112f, 0.0024f), new Vector3(-0.0158f, 0.0084f, 0.0279f), 0.0095f),
                    new Rod(new Vector3(-0.0751f, 0.033f, -0.0733f), new Vector3(-0.0177f, 0.0414f, 0f), 0.0165f),
                    new Rod(new Vector3(-0.0751f, 0.033f, -0.0733f), new Vector3(-0.077f, 0.0452f, 0.0109f), 0.0165f)
                }
            },
            new HandShape
            {
                CueHeight = 0.09f,
                Tips = new[] { new Vector3(-0.0148f, 0.0073f, 0.0358f), new Vector3(-0.0459f, 0.0071f, 0.0477f), new Vector3(-0.074f, 0.007f, 0.0372f), new Vector3(-0.0925f, 0.0071f, 0.0143f) },
                Wrist = new Vector3(-0.0492f, 0.1008f, -0.0811f), Arm = new Vector3(-0.38f, 0.17f, -0.24f),
                Rods = new[]
                {
                    new Rod(new Vector3(-0.0099f, 0.0761f, 0f), new Vector3(-0.0131f, 0.0524f, 0.0357f), 0.0083f),
                    new Rod(new Vector3(-0.0131f, 0.0524f, 0.0357f), new Vector3(-0.0144f, 0.0278f, 0.0402f), 0.0083f),
                    new Rod(new Vector3(-0.0144f, 0.0278f, 0.0402f), new Vector3(-0.0148f, 0.0073f, 0.0358f), 0.0083f),
                    new Rod(new Vector3(-0.0299f, 0.076f, 0.0077f), new Vector3(-0.0415f, 0.0562f, 0.0487f), 0.0083f),
                    new Rod(new Vector3(-0.0415f, 0.0562f, 0.0487f), new Vector3(-0.0455f, 0.0281f, 0.0544f), 0.0083f),
                    new Rod(new Vector3(-0.0455f, 0.0281f, 0.0544f), new Vector3(-0.0459f, 0.0071f, 0.0477f), 0.0083f),
                    new Rod(new Vector3(-0.0507f, 0.0752f, 0.0046f), new Vector3(-0.0674f, 0.0545f, 0.0384f), 0.008f),
                    new Rod(new Vector3(-0.0674f, 0.0545f, 0.0384f), new Vector3(-0.0729f, 0.0284f, 0.0423f), 0.008f),
                    new Rod(new Vector3(-0.0729f, 0.0284f, 0.0423f), new Vector3(-0.074f, 0.007f, 0.0372f), 0.008f),
                    new Rod(new Vector3(-0.0701f, 0.0729f, -0.0035f), new Vector3(-0.0813f, 0.0436f, 0.0066f), 0.0072f),
                    new Rod(new Vector3(-0.0813f, 0.0436f, 0.0066f), new Vector3(-0.0875f, 0.0252f, 0.0114f), 0.0072f),
                    new Rod(new Vector3(-0.0875f, 0.0252f, 0.0114f), new Vector3(-0.0925f, 0.0071f, 0.0143f), 0.0072f),
                    new Rod(new Vector3(-0.0254f, 0.0839f, -0.0632f), new Vector3(0.0077f, 0.0696f, -0.0379f), 0.0095f),
                    new Rod(new Vector3(0.0077f, 0.0696f, -0.0379f), new Vector3(0.0191f, 0.0774f, -0.0079f), 0.0095f),
                    new Rod(new Vector3(0.0191f, 0.0774f, -0.0079f), new Vector3(0.0154f, 0.0934f, 0.0134f), 0.0095f),
                    new Rod(new Vector3(-0.0492f, 0.1008f, -0.0811f), new Vector3(-0.0099f, 0.0761f, 0f), 0.0165f),
                    new Rod(new Vector3(-0.0492f, 0.1008f, -0.0811f), new Vector3(-0.0701f, 0.0729f, -0.0035f), 0.0165f)
                }
            }
        };
    }
}
