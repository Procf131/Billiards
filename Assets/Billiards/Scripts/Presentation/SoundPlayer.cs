using System.Collections.Generic;
using Billiards.Core;
using Billiards.Game;
using Billiards.Progress;
using UnityEngine;

namespace Billiards.Presentation
{
    /// <summary>Turns game events into sounds. Harder impacts are louder and brighter, tiny ones are silent.</summary>
    public sealed class SoundPlayer : MonoBehaviour
    {
        private const float SilentSpeed = 0.04f;
        private const float FullVolumeSpeed = 6f;

        // The ear hears loudness on a curve: without this, soft shots would be almost inaudible.
        private const float LoudnessExponent = 0.6f;

        // A break makes dozens of hits within a few frames. This many get through at normal speed, spread over a
        // few milliseconds, which makes a crackle of different clicks. Faster games have less time for them.
        private const float HitWindowSeconds = 0.05f;
        private const int HitsPerWindow = 9;
        private const int FewestHits = 2;
        private const float HitSpreadSeconds = 0.014f;

        private const float SlowMotionPitch = 0.7f;

        [SerializeField] private GameController game;
        [SerializeField] private Camera view;
        [SerializeField, Range(0f, 1f)] private float masterVolume = 0.7f;

        [Header("On the table")]
        [SerializeField] private LayeredSound ballHit;
        [Tooltip("In the order of the buttons in Settings.uxml.")]
        [SerializeField] private HitSounds[] hitSounds;
        [SerializeField] private SoundTakes pocketEmpty;
        [SerializeField] private SoundTakes pocketFull;
        [SerializeField] private SoundTakes ballLand;
        [SerializeField] private SoundTakes ballOffTable;
        [SerializeField] private SoundTakes doubleHit;
        [Tooltip("In the order of the buttons in Settings.uxml.")]
        [SerializeField] private SoundTakes[] miscues;
        [SerializeField] private SoundTakes blast;

        [Header("Interface")]
        [SerializeField] private AudioClip uiClick;
        [SerializeField] private AudioClip win;
        [SerializeField] private AudioClip foul;
        [SerializeField] private AudioClip perk;
        [SerializeField] private AudioClip trick;
        [SerializeField] private AudioClip streak;

        private SoundVoices voices;
        private bool tipSlipped;
        private int filledPockets; // bit n: a ball went into pocket n in this rack
        private float hitWindowStart = float.NegativeInfinity;
        private int hitsInWindow;

        /// <summary>Which of the hit sounds is in use.</summary>
        public int HitSound { get; set; }

        /// <summary>Which of the miscue sounds is in use.</summary>
        public int MiscueSound { get; set; }

        private HitSounds Hits => hitSounds[HitSound];

        private Vector2 CueBall => game.GetBall(BallSet.Cue).Position;

        private void Awake()
        {
            voices = new SoundVoices(gameObject, view, masterVolume);
        }

        private void OnEnable()
        {
            game.CueStruck += OnCueStruck;
            game.Miscued += OnMiscued;
            game.SimulationEvent += OnSimulationEvent;
            game.TurnResolved += OnTurnResolved;
            game.TricksScored += OnTricksScored;
        }

        private void OnDisable()
        {
            game.CueStruck -= OnCueStruck;
            game.Miscued -= OnMiscued;
            game.SimulationEvent -= OnSimulationEvent;
            game.TurnResolved -= OnTurnResolved;
            game.TricksScored -= OnTricksScored;
        }

        public void PlayClick()
        {
            voices.PlayInterface(uiClick, 0.6f);
        }

        /// <summary>A shot of medium strength and a cushion, to hear what was picked.</summary>
        public void PlaySample()
        {
            PlayLayered(Hits.CueStrike, 2.5f, 0.7f, Vector2.zero);
            PlayLayered(Hits.Cushion, 2f, 0.6f, Vector2.zero, 0.45f);
        }

        public void PlayMiscueSample()
        {
            voices.PlayOnTable(miscues[MiscueSound].Next(), 0.8f, Vector2.zero);
        }

        public void PlayPerk()
        {
            voices.PlayInterface(perk, 0.7f);
        }

        public void PlayStreak()
        {
            voices.PlayInterface(streak, 0.8f);
        }

        private void OnCueStruck(float power)
        {
            if (game.ShotNumber <= 1) filledPockets = 0; // a new rack
            // A tip that slips never hits the ball properly, so the full sound of a strike would be wrong.
            if (tipSlipped) voices.PlayOnTable(miscues[MiscueSound].Next(), Mathf.Lerp(0.4f, 0.9f, power), CueBall);
            else PlayLayered(Hits.CueStrike, game.SpeedForPower(power), Mathf.Lerp(0.25f, 1f, power), CueBall);
            tipSlipped = false;
        }

        private void OnMiscued()
        {
            tipSlipped = true;
        }

        private void OnSimulationEvent(SimEvent simEvent)
        {
            voices.Pitch = game.TimeFactor < 1f ? SlowMotionPitch : 1f;
            float loudness = LoudnessOf(simEvent.Speed);
            switch (simEvent.Type)
            {
                case SimEventType.BallHitBall:
                    if (simEvent.Speed > SilentSpeed) PlayBallHit(simEvent, loudness);
                    break;
                case SimEventType.BallHitCushion:
                    if (simEvent.Speed > SilentSpeed) PlayLayered(Hits.Cushion, simEvent.Speed, loudness, simEvent.Position);
                    break;
                case SimEventType.BallPocketed:
                    PlayPocket(simEvent, loudness);
                    break;
                case SimEventType.BallLanded:
                    voices.PlayOnTable(ballLand.Next(), loudness, simEvent.Position);
                    break;
                case SimEventType.BallOffTable:
                    voices.PlayOnTable(ballOffTable.Next(), 0.9f, simEvent.Position);
                    break;
                case SimEventType.CueHitAgain:
                    voices.PlayOnTable(doubleHit.Next(), 0.7f, simEvent.Position);
                    break;
                case SimEventType.BallExploded:
                    voices.PlayOnTable(blast.Next(), 1f, simEvent.Position);
                    break;
            }
        }

        private void OnTurnResolved(TurnResult result)
        {
            if (result.Winner >= 0) voices.PlayInterface(win, 0.8f);
            else if (result.Foul != Foul.None) voices.PlayInterface(foul, 0.8f);
        }

        private void OnTricksScored(int points, IReadOnlyList<TrickAward> awards)
        {
            if (awards.Count > 0) voices.PlayInterface(trick, 0.8f);
        }

        private void PlayBallHit(SimEvent simEvent, float loudness)
        {
            if (Time.time - hitWindowStart > HitWindowSeconds)
            {
                hitWindowStart = Time.time;
                hitsInWindow = 0;
            }
            if (hitsInWindow >= MaxHits()) return;

            // The first hit comes at once and in full, the rest crackles behind it.
            float delay = hitsInWindow == 0 ? 0f : Random.Range(0f, HitSpreadSeconds);
            float share = hitsInWindow == 0 ? 1f : 0.6f;
            hitsInWindow++;
            PlayLayered(ballHit, simEvent.Speed, loudness * share, simEvent.Position, delay);
        }

        // Even a ball that barely rolls in falls the same height.
        private void PlayPocket(SimEvent simEvent, float loudness)
        {
            int bit = 1 << simEvent.OtherId;
            SoundTakes takes = (filledPockets & bit) != 0 ? pocketFull : pocketEmpty;
            filledPockets |= bit;
            voices.PlayOnTable(takes.Next(), Mathf.Lerp(0.5f, 1f, loudness), simEvent.Position);
        }

        private void PlayLayered(LayeredSound sound, float speed, float volume, Vector2 position, float delay = 0f)
        {
            sound.Pick(speed, out AudioClip lower, out AudioClip upper, out float blend);
            if (blend < 0.95f) voices.PlayOnTable(lower, volume * (1f - blend), position, delay);
            if (blend > 0.05f) voices.PlayOnTable(upper, volume * blend, position, delay);
        }

        // When the table runs at three times the speed, three times as many hits fall into one window.
        private int MaxHits()
        {
            return Mathf.Max(FewestHits, Mathf.RoundToInt(HitsPerWindow / Mathf.Max(1f, game.TimeFactor)));
        }

        private static float LoudnessOf(float speed)
        {
            return Mathf.Pow(Mathf.Clamp01(speed / FullVolumeSpeed), LoudnessExponent);
        }
    }
}
