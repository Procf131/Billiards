using UnityEngine;

namespace Billiards.Presentation
{
    /// <summary>
    /// The sound of the empty room, always on. The same mono loop plays on the left and on the right, half
    /// a loop apart: two different noises at once are what makes a room sound wide.
    /// </summary>
    public sealed class Ambience : MonoBehaviour
    {
        private const float Width = 0.8f;

        [SerializeField] private AudioClip roomTone;
        [Tooltip("0.015 is about 40 dB below a full ball hit.")]
        [SerializeField, Range(0f, 0.1f)] private float volume = 0.015f;

        private void Start()
        {
            AddSide(-Width, 0f);
            AddSide(Width, roomTone.length * 0.5f);
        }

        private void AddSide(float pan, float startTime)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.clip = roomTone;
            source.loop = true;
            source.panStereo = pan;
            source.volume = volume;
            source.bypassReverbZones = true; // it already is the sound of the room
            source.time = startTime;
            source.Play();
        }
    }
}
