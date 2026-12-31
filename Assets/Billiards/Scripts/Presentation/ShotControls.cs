using Billiards.Game;
using UnityEngine;
using UnityEngine.UIElements;

namespace Billiards.Presentation
{
    /// <summary>
    /// Power, spin, and the view toggles in the bottom strip. The keys printed on the buttons are read by the
    /// Game assembly; the buttons are the mouse way to the same properties.
    /// </summary>
    public sealed class ShotControls : MonoBehaviour
    {
        [SerializeField] private UIDocument document;
        [SerializeField] private GameController game;

        private VisualElement bottomBar;
        private PowerBar powerBar;
        private VisualElement spinDisc;
        private SpinDial spinDial;
        private Button viewButton;
        private Label viewLabel;
        private Button aimLinesButton;

        private void OnEnable()
        {
            bottomBar = document.rootVisualElement.Q<VisualElement>("bottomBar");
            powerBar = new PowerBar(bottomBar.Q<VisualElement>("powerFill"), bottomBar.Q<Label>("powerLabel"));
            spinDisc = bottomBar.Q<VisualElement>("spinDisc");
            spinDial = new SpinDial(bottomBar.Q<VisualElement>("spinDot"));
            spinDisc.AddManipulator(spinDial);

            viewButton = bottomBar.Q<Button>("viewButton");
            viewLabel = viewButton.Q<Label>("viewLabel");
            aimLinesButton = bottomBar.Q<Button>("aimLinesButton");

            game.StateChanged += Refresh;
            spinDial.SpinPicked += OnSpinPicked;
            viewButton.clicked += ToggleView;
            aimLinesButton.clicked += ToggleAimLines;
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
            spinDial.SpinPicked -= OnSpinPicked;
            viewButton.clicked -= ToggleView;
            aimLinesButton.clicked -= ToggleAimLines;
            spinDisc.RemoveManipulator(spinDial);
        }

        private void Refresh()
        {
            bool inMenu = game.Stage == TurnStage.Menu;
            bottomBar.EnableInClassList("hidden", inMenu);
            if (inMenu) return;

            bool settingUp = game.Stage == TurnStage.PlacingCueBall || game.Stage == TurnStage.Aiming;
            spinDial.Show(game.Spin);
            spinDial.SetLocked(!settingUp || game.IsComputerTurn);

            // The button says where the key leads, not where the player already is.
            viewLabel.text = game.View == CameraView.TopDown ? "Sights view" : "Top view";
            aimLinesButton.EnableInClassList("toggle--on", game.AimLinesVisible);
        }

        private void OnSpinPicked(Vector2 spin)
        {
            game.Spin = spin;
        }

        private void ToggleView()
        {
            game.View = game.View == CameraView.TopDown ? CameraView.Sights : CameraView.TopDown;
        }

        private void ToggleAimLines()
        {
            game.AimLinesVisible = !game.AimLinesVisible;
        }
    }
}
