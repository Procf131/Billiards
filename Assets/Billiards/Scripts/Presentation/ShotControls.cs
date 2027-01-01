using Billiards.Core;
using Billiards.Game;
using UnityEngine;
using UnityEngine.UIElements;

namespace Billiards.Presentation
{
    /// <summary>
    /// Power bar and toggles in the bottom strip. The keys printed on the buttons are read by the Game assembly;
    /// the buttons are the mouse way to the same things.
    /// </summary>
    public sealed class ShotControls : MonoBehaviour
    {
        [SerializeField] private UIDocument document;
        [SerializeField] private GameController game;

        private VisualElement bottomBar;
        private PowerBar powerBar;
        private Button viewButton;
        private Label viewLabel;
        private VisualElement peekHint;
        private Button aimLinesButton;
        private Button safetyButton;
        private Button pushOutButton;

        private void OnEnable()
        {
            bottomBar = document.rootVisualElement.Q<VisualElement>("bottomBar");
            powerBar = new PowerBar(bottomBar.Q<VisualElement>("powerFill"), bottomBar.Q<Label>("powerLabel"));
            viewButton = bottomBar.Q<Button>("viewButton");
            viewLabel = bottomBar.Q<Label>("viewLabel");
            peekHint = bottomBar.Q<VisualElement>("peekHint");
            aimLinesButton = bottomBar.Q<Button>("aimLinesButton");
            safetyButton = bottomBar.Q<Button>("safetyButton");
            pushOutButton = bottomBar.Q<Button>("pushOutButton");

            game.StateChanged += Refresh;
            viewButton.clicked += ToggleView;
            aimLinesButton.clicked += ToggleAimLines;
            safetyButton.clicked += ToggleSafety;
            pushOutButton.clicked += TogglePushOut;
        }

        private void Start()
        {
            Refresh();
        }

        private void Update()
        {
            powerBar.Show(game.Power01);
        }

        private void OnDisable()
        {
            game.StateChanged -= Refresh;
            viewButton.clicked -= ToggleView;
            aimLinesButton.clicked -= ToggleAimLines;
            safetyButton.clicked -= ToggleSafety;
            pushOutButton.clicked -= TogglePushOut;
        }

        private void Refresh()
        {
            // While a player has to choose, the question stands in the same place.
            bool isHidden = game.Stage == TurnStage.Menu || game.Stage == TurnStage.Choosing;
            bottomBar.EnableInClassList("hidden", isHidden);
            if (isHidden) return;

            RefreshViews();
            RefreshCalls();
        }

        private void RefreshViews()
        {
            // The button says where the key leads, not where the player already is.
            viewLabel.text = game.View == CameraView.TopDown ? "Sights view" : "Top view";
            viewButton.EnableInClassList("hidden", game.Settings.Views != ViewRule.Both);
            peekHint.EnableInClassList("hidden", game.Settings.Views != ViewRule.SightsOnly);

            aimLinesButton.EnableInClassList("hidden", game.Settings.AimAid == AimAid.Off);
            aimLinesButton.EnableInClassList("toggle--on", game.AimLinesVisible);
        }

        private void RefreshCalls()
        {
            MatchSnapshot match = game.Match;
            ShotCall call = game.Call;
            bool humanAims = game.Stage == TurnStage.Aiming && !game.IsComputerTurn;
            bool callsShots = match.Mode == GameMode.EightBall && game.Settings.Calls != CallRule.Off;

            ShowToggle(safetyButton, callsShots, call.Safety, humanAims && match.Phase != MatchPhase.Break);
            ShowToggle(pushOutButton, match.PushOutAvailable, call.PushOut, humanAims);
        }

        private static void ShowToggle(Button button, bool isVisible, bool isOn, bool isEnabled)
        {
            button.EnableInClassList("hidden", !isVisible);
            button.EnableInClassList("toggle--on", isOn);
            button.SetEnabled(isEnabled);
        }

        private void ToggleView()
        {
            game.View = game.View == CameraView.TopDown ? CameraView.Sights : CameraView.TopDown;
        }

        private void ToggleAimLines()
        {
            game.AimLinesVisible = !game.AimLinesVisible;
        }

        private void ToggleSafety()
        {
            ShotCall call = game.Call;
            call.Safety = !call.Safety;
            game.SetCall(call);
        }

        private void TogglePushOut()
        {
            ShotCall call = game.Call;
            call.PushOut = !call.PushOut;
            game.SetCall(call);
        }
    }
}
