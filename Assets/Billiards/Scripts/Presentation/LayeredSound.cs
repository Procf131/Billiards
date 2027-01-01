using System;
using UnityEngine;

namespace Billiards.Presentation
{
    /// <summary>
    /// One sound at three strengths. A harder hit does not only sound louder but different, so the two strengths
    /// around the real speed are mixed.
    /// </summary>
    [Serializable]
    public sealed class LayeredSound
    {
        // The speeds in m/s the three sets of clips are made for, see SoundBuilder.
        private const float SoftSpeed = 0.4f;
        private const float MediumSpeed = 1.7f;
        private const float HardSpeed = 6f;

        [SerializeField] private SoundTakes soft;
        [SerializeField] private SoundTakes medium;
        [SerializeField] private SoundTakes hard;

        /// <param name="blend">0 = only the lower clip, 1 = only the upper one.</param>
        public void Pick(float speed, out AudioClip lower, out AudioClip upper, out float blend)
        {
            bool isStrong = speed > MediumSpeed;
            blend = isStrong ? Between(MediumSpeed, HardSpeed, speed) : Between(SoftSpeed, MediumSpeed, speed);
            lower = (isStrong ? medium : soft).Next();
            upper = (isStrong ? hard : medium).Next();
        }

        // On a logarithmic scale: from 1 to 2 m/s is as big a step for the ear as from 2 to 4.
        private static float Between(float low, float high, float speed)
        {
            return Mathf.InverseLerp(Mathf.Log(low), Mathf.Log(high), Mathf.Log(Mathf.Max(speed, low)));
        }
    }
}
