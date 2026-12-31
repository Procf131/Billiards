using Billiards.Core;
using Billiards.Game;
using UnityEngine;
using UnityEngine.UIElements;

namespace Billiards.Presentation
{
    /// <summary>What the shooter announces: ball and pocket under the status line, Safety and Push-out as toggles.</summary>
    public sealed class CallPanel : MonoBehaviour
    {
        [SerializeField] private UIDocument document;
        [SerializeField] private GameController game;

        private VisualElement callRow;
        private VisualElement callKeys;
        private Label callLabel;
        private ShotCall shownCall;
        private Button safetyButton;
        private Button pushOutButton;

        private void OnEnable()
        {
            VisualElement root = document.rootVisualElement;
            callRow = root.Q<VisualElement>("callRow");
            callKeys = root.Q<VisualElement>("callKeys");
            callLabel = root.Q<Label>("callLabel");
            safetyButton = root.Q<Button>("safetyButton");
            pushOutButton = root.Q<Button>("pushOutButton");
            ShowCall(ShotCall.None);

            game.StateChanged += Refresh;
            safetyButton.clicked += ToggleSafety;
            pushOutButton.clicked += TogglePushOut;
        }

        private void OnDisable()
        {
            game.StateChanged -= Refresh;
            safetyButton.clicked -= ToggleSafety;
            pushOutButton.clicked -= TogglePushOut;
        }

        private void Refresh()
        {
            if (game.Stage == TurnStage.Menu) return;

            MatchSnapshot match = game.Match;
            ShotCall call = game.Call;
            bool callsShots = game.Settings.Mode == GameMode.EightBall && game.Settings.Calls != CallRule.Off
                && match.Phase != MatchPhase.Break;
            bool humanAims = game.Stage == TurnStage.Aiming && !game.IsComputerTurn;

            RefreshCallRow(call, callsShots, humanAims);
            RefreshToggle(safetyButton, callsShots, call.Safety, humanAims);
            RefreshToggle(pushOutButton, match.PushOutAvailable, call.PushOut, humanAims);
        }

        // Without a call the row explains how to make one. When nobody can call anything it takes no space.
        private void RefreshCallRow(ShotCall call, bool callsShots, bool humanAims)
        {
            bool shotPending = game.Stage == TurnStage.Aiming || game.Stage == TurnStage.Simulating;
            bool hasCall = HudText.HasCall(call);
            bool isVisible = callsShots && shotPending && (hasCall || humanAims);

            callRow.EnableInClassList("hidden", !isVisible);
            callKeys.EnableInClassList("hidden", !hasCall || !humanAims);
            if (!IsSameCall(call, shownCall)) ShowCall(call);
        }

        private static void RefreshToggle(Button button, bool isVisible, bool isOn, bool isEnabled)
        {
            button.EnableInClassList("hidden", !isVisible);
            button.EnableInClassList("toggle--on", isOn);
            button.SetEnabled(isEnabled);
        }

        // The call follows the aim line, so this only builds new text when it really changed.
        private void ShowCall(ShotCall call)
        {
            shownCall = call;
            callLabel.text = HudText.DescribeCall(call);
        }

        private static bool IsSameCall(ShotCall a, ShotCall b)
        {
            return a.BallId == b.BallId && a.PocketIndex == b.PocketIndex && a.Safety == b.Safety;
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
