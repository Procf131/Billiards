using Billiards.Core;
using Billiards.Game;
using UnityEngine;
using UnityEngine.UIElements;

namespace Billiards.Presentation
{
    /// <summary>Collects the match settings and starts the match. Open whenever the game is in the menu stage.</summary>
    public sealed class MainMenu : MonoBehaviour
    {
        // In the order of the buttons in Hud.uxml. The first option of every row is the default.
        private static readonly int[] RaceLengths = { 1, 3, 5 };
        private const int ComputerOption = 1;
        private const int CallShotsOnOption = 0;

        private const string EightBallDescription = "Clear your group, then sink the eight.";
        private const string NineBallDescription = "Lowest ball first. Sink the nine to win.";

        [SerializeField] private UIDocument document;
        [SerializeField] private GameController game;

        private Dialog dialog;
        private VisualElement menuCard;
        private VisualElement controlsCard;
        private VisualElement callShotsRow;
        private Label modeDescription;

        private OptionRow modeOptions;
        private OptionRow opponentOptions;
        private OptionRow raceOptions;
        private OptionRow callShotsOptions;

        private Button startButton;
        private Button controlsButton;
        private Button quitButton;
        private Button backButton;

        private void OnEnable()
        {
            VisualElement menu = document.rootVisualElement.Q<VisualElement>("mainMenu");
            dialog = new Dialog(menu);
            BindCards(menu);
            BindOptions(menu);
            Subscribe();
            ShowMode();
            ShowControls(false);
        }

        private void Start()
        {
            Refresh();
        }

        private void OnDisable()
        {
            Unsubscribe();
            modeOptions.Unbind();
            opponentOptions.Unbind();
            raceOptions.Unbind();
            callShotsOptions.Unbind();
        }

        private void BindCards(VisualElement menu)
        {
            VisualElement title = menu.Q<VisualElement>("title");
            title.Clear();
            title.Add(new Wordmark());

            menuCard = menu.Q<VisualElement>("menuCard");
            startButton = menuCard.Q<Button>("startButton");
            controlsButton = menuCard.Q<Button>("controlsButton");
            quitButton = menuCard.Q<Button>("menuQuitButton");

            controlsCard = menu.Q<VisualElement>("controlsCard");
            backButton = controlsCard.Q<Button>("backButton");
        }

        private void BindOptions(VisualElement menu)
        {
            modeDescription = menu.Q<Label>("modeDescription");
            callShotsRow = menu.Q<VisualElement>("callShotsRow");
            modeOptions = new OptionRow(menu.Q<VisualElement>("modeOptions"));
            opponentOptions = new OptionRow(menu.Q<VisualElement>("opponentOptions"));
            raceOptions = new OptionRow(menu.Q<VisualElement>("raceOptions"));
            callShotsOptions = new OptionRow(menu.Q<VisualElement>("callShotsOptions"));
        }

        private void Subscribe()
        {
            game.StateChanged += Refresh;
            modeOptions.Changed += ShowMode;
            startButton.clicked += StartMatch;
            controlsButton.clicked += OpenControls;
            backButton.clicked += CloseControls;
            controlsCard.RegisterCallback<NavigationCancelEvent>(OnControlsCancel);
            quitButton.clicked += ApplicationExit.Quit;
        }

        private void Unsubscribe()
        {
            game.StateChanged -= Refresh;
            modeOptions.Changed -= ShowMode;
            startButton.clicked -= StartMatch;
            controlsButton.clicked -= OpenControls;
            backButton.clicked -= CloseControls;
            controlsCard.UnregisterCallback<NavigationCancelEvent>(OnControlsCancel);
            quitButton.clicked -= ApplicationExit.Quit;
        }

        private void Refresh()
        {
            if (game.Stage == TurnStage.Menu) dialog.Open(startButton);
            else dialog.Close();
        }

        private GameMode SelectedMode => (GameMode)modeOptions.Selected;

        private void ShowMode()
        {
            bool isEightBall = SelectedMode == GameMode.EightBall;
            modeDescription.text = isEightBall ? EightBallDescription : NineBallDescription;
            callShotsRow.SetEnabled(isEightBall);
        }

        private void StartMatch()
        {
            game.StartMatch(new MatchSettings
            {
                Mode = SelectedMode,
                ComputerPlaysPlayer2 = opponentOptions.Selected == ComputerOption,
                Calls = SelectedMode == GameMode.EightBall && callShotsOptions.Selected == CallShotsOnOption ? CallRule.EveryShot : CallRule.Off,
                AimAid = AimAid.Short,
                RaceTo = RaceLengths[raceOptions.Selected]
            });
        }

        private void OpenControls()
        {
            ShowControls(true);
            dialog.MoveFocusTo(backButton);
        }

        private void CloseControls()
        {
            ShowControls(false);
            dialog.MoveFocusTo(controlsButton);
        }

        // Escape, sent by UI Toolkit to the focused button.
        private void OnControlsCancel(NavigationCancelEvent evt)
        {
            CloseControls();
        }

        private void ShowControls(bool isVisible)
        {
            menuCard.EnableInClassList("hidden", isVisible);
            controlsCard.EnableInClassList("hidden", !isVisible);
        }
    }
}
