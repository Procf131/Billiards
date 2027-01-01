using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Billiards.Presentation
{
    /// <summary>Several recordings of the same thing. Hands out a random one, but never the same twice in a row.</summary>
    [Serializable]
    public sealed class SoundTakes
    {
        [SerializeField] private AudioClip[] clips = new AudioClip[0];

        private int last = -1;

        public AudioClip Next()
        {
            if (clips.Length == 1) return clips[0];

            // One of the others: count on from the last one, at most once around.
            last = last < 0 ? Random.Range(0, clips.Length) : (last + Random.Range(1, clips.Length)) % clips.Length;
            return clips[last];
        }
    }
}
