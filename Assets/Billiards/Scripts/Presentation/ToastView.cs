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

        [SerializeField] private UIDocument document;
        [SerializeField] private GameController game;

        private Label label;
        private IVisualElementScheduledItem hideTimer;
        private bool hasSlipped;

        private void OnEnable()
        {
            label = document.rootVisualElement.Q<Label>("toastLabel");
            hideTimer = label.schedule.Execute(Hide);
            hideTimer.Pause();
            game.TurnResolved += OnTurnResolved;
            game.ShotRefused += OnShotRefused;
            game.Miscued += OnMiscued;
            game.StateChanged += OnStateChanged;
        }

        private void OnDisable()
        {
            hideTimer.Pause();
            game.TurnResolved -= OnTurnResolved;
            game.ShotRefused -= OnShotRefused;
            game.Miscued -= OnMiscued;
            game.StateChanged -= OnStateChanged;
        }

        private void OnTurnResolved(TurnResult result)
        {
            bool wasMiscue = hasSlipped;
            hasSlipped = false;

            // The result panel or the question at the bottom tells that story.
            if (result.Winner >= 0 || game.Match.HasChoices) return;

            string message = HudText.Announcement(result, game.Match, PlayerLines.SeatsOf(game));
            if (message.Length > 0) Show(wasMiscue ? "Miscue! " + message : message, result.Foul != Foul.None);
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
