using Billiards.Core;
using Billiards.Game;
using UnityEngine;

namespace Billiards.Presentation
{
    /// <summary>The soft rumble of balls on cloth: one loop that follows how much is moving on the table.</summary>
    public sealed class RollingSound : MonoBehaviour
    {
        // Speeds of all balls added up, in m/s. A good break gets there, a normal shot reaches about half.
        private const float FullSpeed = 8f;
        private const float LowestPitch = 0.8f;
        private const float HighestPitch = 1.25f;

        // Without it the loop would jump when a ball drops or the game is paused.
        private const float FadeSeconds = 0.15f;

        [SerializeField] private GameController game;
        [SerializeField] private AudioClip roll;
        [Tooltip("0.045 keeps the loudest roll 30 dB below a full ball hit.")]
        [SerializeField, Range(0f, 0.2f)] private float maxVolume = 0.045f;

        private AudioSource source;
        private float activity;

        private void Start()
        {
            source = gameObject.AddComponent<AudioSource>();
            source.clip = roll;
            source.loop = true;
            source.volume = 0f;
            source.Play();
        }

        private void Update()
        {
            float target = game.Paused ? 0f : Mathf.Clamp01(SummedSpeed() / FullSpeed);
            activity = Mathf.MoveTowards(activity, target, Time.unscaledDeltaTime / FadeSeconds);

            // The square root lets a single slow ball still be heard.
            source.volume = maxVolume * Mathf.Sqrt(activity);
            source.pitch = Mathf.Lerp(LowestPitch, HighestPitch, activity);
        }

        private float SummedSpeed()
        {
            float sum = 0f;
            for (int id = 0; id < BallSet.Count; id++)
            {
                BallState ball = game.GetBall(id);
                if (ball.InPlay) sum += ball.Velocity.magnitude;
            }
            return sum;
        }
    }
}
