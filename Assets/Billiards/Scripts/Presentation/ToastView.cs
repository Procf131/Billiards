using System.Collections.Generic;
using Billiards.Core;
using Billiards.Game;
using UnityEngine;
using UnityEngine.UIElements;

namespace Billiards.Presentation
{
    /// <summary>
    /// Short messages that fade out by themselves, mostly about what the last shot changed. The fade is a
    /// USS transition.
    /// </summary>
    public sealed class ToastView : MonoBehaviour
    {
        private const long VisibleMilliseconds = 5000;
        private const float MagnetNearby = 0.35f; // metres from the pocket: about as far as a magnet ball pulls

        [SerializeField] private UIDocument document;
        [SerializeField] private GameController game;

        private Label label;
        private IVisualElementScheduledItem hideTimer;
        private bool hasSlipped;
        private readonly List<string> potted = new List<string>();

        private void OnEnable()
        {
            label = document.rootVisualElement.Q<Label>("toastLabel");
            hideTimer = label.schedule.Execute(Hide);
            hideTimer.Pause();
            game.TurnResolved += OnTurnResolved;
            game.SimulationEvent += OnSimulationEvent;
            game.ShotRefused += OnShotRefused;
            game.Miscued += OnMiscued;
            game.StateChanged += OnStateChanged;
        }

        private void OnDisable()
        {
            hideTimer.Pause();
            game.TurnResolved -= OnTurnResolved;
            game.SimulationEvent -= OnSimulationEvent;
            game.ShotRefused -= OnShotRefused;
            game.Miscued -= OnMiscued;
            game.StateChanged -= OnStateChanged;
        }

        private void OnTurnResolved(TurnResult result)
        {
            bool wasMiscue = hasSlipped;
            hasSlipped = false;
            string dropped = PottedText();
            potted.Clear();

            // The result panel or the question at the bottom tells that story.
            if (result.Winner >= 0 || game.Match.HasChoices) return;

            string message = HudText.Announcement(result, game.Match, PlayerLines.SeatsOf(game));
            if (wasMiscue) message = "Miscue! " + message;
            if (dropped.Length > 0) message = (dropped + " " + message).TrimEnd();
            if (message.Length > 0) Show(message, result.Foul != Foul.None);
        }

        // Nobody should have to count the balls to know what has just dropped.
        private void OnSimulationEvent(SimEvent simEvent)
        {
            if (simEvent.Type != SimEventType.BallPocketed || simEvent.BallId == BallSet.Cue) return;
            string name = BallNames.Of(simEvent.BallId, game.Settings.Mode);
            potted.Add(IsNearMagnet(simEvent) ? name + " (magnet)" : name);
            Show(PottedText());
        }

        private string PottedText()
        {
            return potted.Count == 0 ? "" : $"Potted: {string.Join(", ", potted)}.";
        }

        private bool IsNearMagnet(SimEvent pot)
        {
            for (int id = 1; id < BallSet.Count; id++)
            {
                BallState ball = game.GetBall(id);
                bool isMagnet = ball.InPlay && ball.Kind == BallKind.Magnet && id != pot.BallId;
                if (isMagnet && Vector2.Distance(ball.Position, pot.Position) < MagnetNearby) return true;
            }
            return false;
        }

        private void OnShotRefused(ShotRefusal refusal)
        {
            Show(HudText.DescribeRefusal(refusal), true);
        }

        // Otherwise the weak shot that follows looks like a mistake of the game.
        private void OnMiscued()
        {
            hasSlipped = true;
            Show("Miscue! The tip slipped off the ball");
        }

        private void OnStateChanged()
        {
            bool stale = game.Stage == TurnStage.Menu || game.Stage == TurnStage.RackOver || game.Stage == TurnStage.MatchOver;
            if (stale) Hide();
        }

        public void Show(string message, bool isFoul = false)
        {
            label.text = message;
            label.EnableInClassList("toast--foul", isFoul);
            label.AddToClassList("toast--visible");
            hideTimer.ExecuteLater(VisibleMilliseconds);
        }

        private void Hide()
        {
            label.RemoveFromClassList("toast--visible");
        }
    }
}
