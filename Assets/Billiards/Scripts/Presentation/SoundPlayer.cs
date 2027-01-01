using Billiards.Core;
using Billiards.Game;
using UnityEngine;

namespace Billiards.Presentation
{
    /// <summary>
    /// Turns game events into sounds. Harder impacts are louder, tiny ones are silent, and every sound on the
    /// table comes from where the player sees it.
    /// </summary>
    public sealed class SoundPlayer : MonoBehaviour
    {
        private const int VoiceCount = 12;
        private const float PitchVariation = 0.05f;

        // Pan at the left and right edge of the screen. 1 would put the sound in one ear only.
        private const float EdgePan = 0.4f;

        private const float SilentSpeed = 0.04f;
        private const float FullVolumeSpeed = 6f;

        // The ear hears loudness on a curve: without this, soft shots would be almost inaudible.
        private const float LoudnessExponent = 0.6f;

        // A break makes dozens of hits in a few frames. Letting only a few through keeps it a crack.
        private const float HitWindowSeconds = 0.04f;
        private const int MaxHitsPerWindow = 3;

        [SerializeField] private GameController game;
        [SerializeField] private Camera view;
        [SerializeField, Range(0f, 1f)] private float masterVolume = 0.7f;

        [Header("Clips")]
        [SerializeField] private AudioClip ballHit;
        [SerializeField] private AudioClip cushion;
        [SerializeField] private AudioClip cueStrike;
        [SerializeField] private AudioClip pocketDrop;
        [SerializeField] private AudioClip miscue;
        [SerializeField] private AudioClip uiClick;
        [SerializeField] private AudioClip win;
        [SerializeField] private AudioClip foul;

        private readonly AudioSource[] voices = new AudioSource[VoiceCount];
        private int nextVoice;
        private float hitWindowStart = float.NegativeInfinity;
        private int hitsInWindow;

        private void Awake()
        {
            for (int i = 0; i < voices.Length; i++)
            {
                voices[i] = gameObject.AddComponent<AudioSource>();
                voices[i].playOnAwake = false;
            }
        }

        private void OnEnable()
        {
            game.CueStruck += OnCueStruck;
            game.Miscued += OnMiscued;
            game.SimulationEvent += OnSimulationEvent;
            game.TurnResolved += OnTurnResolved;
        }

        private void OnDisable()
        {
            game.CueStruck -= OnCueStruck;
            game.Miscued -= OnMiscued;
            game.SimulationEvent -= OnSimulationEvent;
            game.TurnResolved -= OnTurnResolved;
        }

        public void PlayClick()
        {
            PlayInterface(uiClick, 0.6f);
        }

        private void OnCueStruck(float power)
        {
            Vector2 cueBall = game.GetBall(BallSet.Cue).Position;
            PlayOnTable(cueStrike, Mathf.Lerp(0.25f, 1f, power), cueBall);
        }

        // On top of the normal strike: the tip scraping off the ball.
        private void OnMiscued()
        {
            PlayOnTable(miscue, 0.8f, game.GetBall(BallSet.Cue).Position);
        }

        private void OnSimulationEvent(SimEvent simEvent)
        {
            float loudness = LoudnessOf(simEvent.Speed);
            switch (simEvent.Type)
            {
                case SimEventType.BallHitBall:
                    if (simEvent.Speed > SilentSpeed) PlayBallHit(loudness, simEvent.Position);
                    break;
                case SimEventType.BallHitCushion:
                    if (simEvent.Speed > SilentSpeed) PlayOnTable(cushion, loudness, simEvent.Position);
                    break;
                case SimEventType.BallPocketed:
                    // Even a ball that barely rolls in falls the same height.
                    PlayOnTable(pocketDrop, Mathf.Lerp(0.5f, 1f, loudness), simEvent.Position);
                    break;
            }
        }

        private void OnTurnResolved(TurnResult result)
        {
            if (result.Winner >= 0) PlayInterface(win, 0.8f);
            else if (result.Foul != Foul.None) PlayInterface(foul, 0.8f);
        }

        private void PlayBallHit(float loudness, Vector2 position)
        {
            if (Time.time - hitWindowStart > HitWindowSeconds)
            {
                hitWindowStart = Time.time;
                hitsInWindow = 0;
            }
            if (hitsInWindow == MaxHitsPerWindow) return;

            // Each extra hit in the window is quieter, so the sum of all of them does not clip.
            hitsInWindow++;
            PlayOnTable(ballHit, loudness / hitsInWindow, position);
        }

        private void PlayOnTable(AudioClip clip, float volume, Vector2 position)
        {
            AudioSource voice = NextVoice(clip, volume);
            voice.pitch = Random.Range(1f - PitchVariation, 1f + PitchVariation);
            voice.panStereo = PanAt(position);
            voice.bypassReverbZones = false;
            voice.Play();
        }

        // Clicks and jingles belong to the interface, not to the room: centred and without echo.
        private void PlayInterface(AudioClip clip, float volume)
        {
            AudioSource voice = NextVoice(clip, volume);
            voice.pitch = 1f;
            voice.panStereo = 0f;
            voice.bypassReverbZones = true;
            voice.Play();
        }

        private AudioSource NextVoice(AudioClip clip, float volume)
        {
            AudioSource voice = voices[nextVoice];
            nextVoice = (nextVoice + 1) % voices.Length;
            voice.clip = clip;
            voice.volume = volume * masterVolume;
            return voice;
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

        private static float LoudnessOf(float speed)
        {
            return Mathf.Pow(Mathf.Clamp01(speed / FullVolumeSpeed), LoudnessExponent);
        }
    }
}
