using Billiards.Core;
using UnityEngine;

namespace Billiards.Presentation
{
    /// <summary>
    /// The audio sources behind SoundPlayer. Sounds on the table come from where the player sees them, sounds of
    /// the interface from the middle and without the echo of the room.
    /// </summary>
    internal sealed class SoundVoices
    {
        private const int Count = 32;

        // Pan at the left and right edge of the screen. 1 would put the sound in one ear only.
        private const float EdgePan = 0.4f;

        // Enough to keep two takes from being identical, too little to notice as a change of pitch.
        private const float PitchVariation = 0.02f;

        private readonly AudioSource[] sources = new AudioSource[Count];
        private readonly Camera view;
        private readonly float masterVolume;
        private int next;

        /// <summary>For sounds on the table. Lower in slow motion.</summary>
        public float Pitch { get; set; } = 1f;

        public SoundVoices(GameObject owner, Camera view, float masterVolume)
        {
            this.view = view;
            this.masterVolume = masterVolume;
            for (int i = 0; i < Count; i++)
            {
                sources[i] = owner.AddComponent<AudioSource>();
                sources[i].playOnAwake = false;
            }
        }

        /// <param name="delay">In seconds, to spread hits that happen within the same frame.</param>
        public void PlayOnTable(AudioClip clip, float volume, Vector2 position, float delay = 0f)
        {
            AudioSource source = Next(clip, volume);
            source.pitch = Pitch * Random.Range(1f - PitchVariation, 1f + PitchVariation);
            source.panStereo = PanAt(position);
            source.bypassReverbZones = false;
            source.PlayScheduled(AudioSettings.dspTime + delay);
        }

        public void PlayInterface(AudioClip clip, float volume)
        {
            AudioSource source = Next(clip, volume);
            source.pitch = 1f;
            source.panStereo = 0f;
            source.bypassReverbZones = true;
            source.Play();
        }

        private AudioSource Next(AudioClip clip, float volume)
        {
            AudioSource source = sources[next];
            next = (next + 1) % Count;
            source.clip = clip;
            source.volume = volume * masterVolume;
            return source;
        }

        /// <summary>
        /// Follows the place on the screen, so left and right match the picture in every camera view. Real 3D
        /// sources would use the angle to the camera instead, and from above the whole table is only about
        /// 25 degrees wide: almost no pan at all.
        /// </summary>
        private float PanAt(Vector2 position)
        {
            Vector3 onScreen = view.WorldToViewportPoint(TableSpace.ToWorld(position));
            if (onScreen.z <= 0f) return 0f; // behind the camera left and right are swapped

            return Mathf.Clamp(onScreen.x * 2f - 1f, -1f, 1f) * EdgePan;
        }
    }
}
