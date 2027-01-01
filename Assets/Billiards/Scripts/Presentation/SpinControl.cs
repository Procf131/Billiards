using Billiards.Core;
using Billiards.Game;
using UnityEngine;
using UnityEngine.UIElements;

namespace Billiards.Presentation
{
    /// <summary>The spin ball in the corner. It grows while the spin is being changed and shrinks back afterwards.</summary>
    public sealed class SpinControl : MonoBehaviour
    {
        // After a key press, so the ball doesn't flicker between two taps.
        private const float StayLargeSeconds = 1f;

        [SerializeField] private UIDocument document;
        [SerializeField] private GameController game;

        private SpinBall ball;
        private SpinDial dial;
        private Vector2 lastSpin;
        private float largeUntil;

        private void OnEnable()
        {
            VisualElement holder = document.rootVisualElement.Q<VisualElement>("spinHolder");
            holder.Clear();
            ball = new SpinBall();
            holder.Add(ball);

            dial = new SpinDial(ball);
            ball.AddManipulator(dial);
            dial.SpinPicked += OnSpinPicked;
        }

        private void OnDisable()
        {
            dial.SpinPicked -= OnSpinPicked;
            ball.RemoveManipulator(dial);
        }

        // Polled and not only on StateChanged, because the stance changes with every aim direction.
        private void Update()
        {
            if (game.Stage == TurnStage.Menu) return;

            bool settingUp = game.Stage == TurnStage.PlacingCueBall || game.Stage == TurnStage.Aiming;
            dial.IsLocked = !settingUp || game.IsWatching;
            ball.EnableInClassList("spin-ball--locked", dial.IsLocked);
            ball.EnableInClassList("spin-ball--large", !dial.IsLocked && (dial.IsInUse || ChangedLately()));
            ball.Show(game.Spin, game.Settings.RealisticCue, PlayerOptions.ShowMiscueZone, game.Stance, game.Suggestion?.Strike.TipOffset);
        }

        private bool ChangedLately()
        {
            if (game.Spin != lastSpin) largeUntil = Time.unscaledTime + StayLargeSeconds;
            lastSpin = game.Spin;
            return Time.unscaledTime < largeUntil;
        }

        private void OnSpinPicked(Vector2 spin)
        {
            game.Spin = spin;
        }
    }
}
