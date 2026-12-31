using Billiards.Game;
using UnityEngine;
using UnityEngine.UIElements;

namespace Billiards.Presentation
{
    /// <summary>
    /// Shows the mouse and spin controls until the player has clearly understood them: after three shots, or
    /// one from each view. From then on they are only in the Controls list. The menu starts it over.
    /// </summary>
    public sealed class ShotHints : MonoBehaviour
    {
        private const int ShotsToLearn = 3;

        [SerializeField] private UIDocument document;
        [SerializeField] private GameController game;

        private VisualElement mouseHint;
        private Label mouseKey;
        private Label mouseAction;
        private VisualElement fineAimHint;
        private VisualElement spinHint;

        private int shots;
        private bool shotFromAbove;
        private bool shotFromSights;
        private bool humanAimed;
        private bool wasCharging;

        private bool HasLearned => shots >= ShotsToLearn || (shotFromAbove && shotFromSights);

        private void OnEnable()
        {
            VisualElement bottomBar = document.rootVisualElement.Q<VisualElement>("bottomBar");
            mouseHint = bottomBar.Q<VisualElement>("mouseHint");
            mouseKey = bottomBar.Q<Label>("mouseKey");
            mouseAction = bottomBar.Q<Label>("mouseAction");
            fineAimHint = bottomBar.Q<VisualElement>("fineAimHint");
            spinHint = bottomBar.Q<VisualElement>("spinHint");

            game.StateChanged += Refresh;
            game.CueStruck += OnCueStruck;
        }

        private void OnDisable()
        {
            game.StateChanged -= Refresh;
            game.CueStruck -= OnCueStruck;
        }

        // Starting to pull back does not raise StateChanged.
        private void Update()
        {
            if (game.IsCharging == wasCharging) return;

            wasCharging = game.IsCharging;
            Refresh();
        }

        private void Refresh()
        {
            if (game.Stage == TurnStage.Menu) StartOver();

            bool placing = game.Stage == TurnStage.PlacingCueBall && !game.IsComputerTurn;
            bool aiming = game.Stage == TurnStage.Aiming && !game.IsComputerTurn;
            if (game.Stage == TurnStage.Aiming) humanAimed = aiming;

            if (placing) SetMouseHint("LMB", "Place the cue ball");
            else if (aiming && wasCharging) SetMouseHint("RMB", "Cancel");
            else if (aiming) SetMouseHint("LMB", "Pull back to shoot");

            // Ball in hand is rare enough to explain every time.
            bool teaching = aiming && !HasLearned;
            SetVisible(mouseHint, placing || teaching);
            SetVisible(fineAimHint, teaching && !wasCharging);
            SetVisible(spinHint, teaching && !wasCharging);
        }

        private void OnCueStruck(float power)
        {
            if (!humanAimed) return;

            shots++;
            if (game.View == CameraView.TopDown) shotFromAbove = true;
            else shotFromSights = true;
        }

        private void StartOver()
        {
            shots = 0;
            shotFromAbove = false;
            shotFromSights = false;
        }

        private void SetMouseHint(string key, string action)
        {
            mouseKey.text = key;
            mouseAction.text = action;
        }

        private static void SetVisible(VisualElement hint, bool isVisible)
        {
            hint.EnableInClassList("chip--visible", isVisible);
        }
    }
}
