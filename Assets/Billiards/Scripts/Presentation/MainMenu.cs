using Billiards.Core;
using Billiards.Game;
using UnityEngine;
using UnityEngine.UIElements;

namespace Billiards.Presentation
{
    /// <summary>The first screen: what to play, the house rules behind it, and the way to settings and records.</summary>
    public sealed class MainMenu : MonoBehaviour
    {
        [SerializeField] private UIDocument document;
        [SerializeField] private GameController game;
        [SerializeField] private SettingsPanel settings;
        [SerializeField] private RecordsPanel records;
        [SerializeField] private ChallengeMenu challenges;

        private VisualElement menu;
        private Dialog dialog;
        private MatchOptions options;

        private VisualElement menuCard;
        private VisualElement houseRulesCard;
        private VisualElement callGroup;
        private VisualElement customGroup;
        private VisualElement opponentRow;
        private VisualElement trickGuide;
        private Label menuExplanation;
        private Label houseRulesExplanation;
        private Label houseRulesSummary;

        private Button startButton;
        private Button houseRulesButton;
        private Button houseRulesBackButton;
        private Button settingsButton;
        private Button recordsButton;
        private Button quitButton;

        private void OnEnable()
        {
            menu = document.rootVisualElement.Q<VisualElement>("mainMenu");
            dialog = new Dialog(menu);
            BindCards();
            BindButtons();
            options = new MatchOptions(menu);
            Subscribe();

            ShowHouseRules(false);
            RefreshOptions();
            Explain(options.StyleExplanation);
        }

        private void Start()
        {
            Refresh();
        }

        private void OnDisable()
        {
            Unsubscribe();
            options.Unbind();
        }

        private void BindCards()
        {
            VisualElement title = menu.Q<VisualElement>("title");
            title.Clear();
            title.Add(new Wordmark());

            menuCard = menu.Q<VisualElement>("menuCard");
            menuExplanation = menu.Q<Label>("menuExplanation");
            houseRulesSummary = menu.Q<Label>("houseRulesSummary");

            houseRulesCard = menu.Q<VisualElement>("houseRulesCard");
            houseRulesExplanation = menu.Q<Label>("houseRulesExplanation");
            callGroup = menu.Q<VisualElement>("callGroup");
            customGroup = menu.Q<VisualElement>("customGroup");
            opponentRow = menu.Q<VisualElement>("opponentRow");
            trickGuide = menu.Q<VisualElement>("trickGuide");
            TrickGuide.Build(menu.Q<VisualElement>("trickGuideList"));
        }

        private void BindButtons()
        {
            startButton = menu.Q<Button>("startButton");
            houseRulesButton = menu.Q<Button>("houseRulesButton");
            houseRulesBackButton = menu.Q<Button>("houseRulesBackButton");
            settingsButton = menu.Q<Button>("menuSettingsButton");
            recordsButton = menu.Q<Button>("recordsButton");
            quitButton = menu.Q<Button>("menuQuitButton");
        }

        private void Subscribe()
        {
            game.StateChanged += Refresh;
            options.Changed += RefreshOptions;
            startButton.clicked += StartMatch;
            houseRulesButton.clicked += OpenHouseRules;
            houseRulesBackButton.clicked += CloseHouseRules;
            settingsButton.clicked += OpenSettings;
            recordsButton.clicked += OpenRecords;
            quitButton.clicked += ApplicationExit.Quit;

            houseRulesCard.RegisterCallback<NavigationCancelEvent>(OnHouseRulesCancel);
            menu.RegisterCallback<FocusInEvent>(OnFocusIn);
            menu.RegisterCallback<PointerOverEvent>(OnPointerOver);
        }

        private void Unsubscribe()
        {
            game.StateChanged -= Refresh;
            options.Changed -= RefreshOptions;
            startButton.clicked -= StartMatch;
            houseRulesButton.clicked -= OpenHouseRules;
            houseRulesBackButton.clicked -= CloseHouseRules;
            settingsButton.clicked -= OpenSettings;
            recordsButton.clicked -= OpenRecords;
            quitButton.clicked -= ApplicationExit.Quit;

            houseRulesCard.UnregisterCallback<NavigationCancelEvent>(OnHouseRulesCancel);
            menu.UnregisterCallback<FocusInEvent>(OnFocusIn);
            menu.UnregisterCallback<PointerOverEvent>(OnPointerOver);
        }

        private void Refresh()
        {
            if (game.Stage == TurnStage.Menu) dialog.Open(startButton);
            else dialog.Close();
        }

        private void RefreshOptions()
        {
            MatchSettings settingsSoFar = options.ToSettings();
            bool isChallenge = settingsSoFar.Mode == GameMode.Challenge;
            opponentRow.SetEnabled(!isChallenge);
            startButton.text = isChallenge ? "Choose a challenge" : "Start";
            callGroup.SetEnabled(settingsSoFar.Mode == GameMode.EightBall);
            customGroup.EnableInClassList("hidden", options.Style != PlayStyle.Custom);
            houseRulesSummary.text = MenuText.HouseRules(settingsSoFar);
            trickGuide.EnableInClassList("invisible", !settingsSoFar.TrickPoints);
        }

        private void StartMatch()
        {
            MatchSettings settingsNow = options.ToSettings();
            if (settingsNow.Mode == GameMode.Challenge) challenges.Open(settingsNow, startButton);
            else game.StartMatch(settingsNow);
        }

        private void OpenSettings()
        {
            settings.Open(settingsButton);
        }

        private void OpenRecords()
        {
            records.Open(recordsButton);
        }

        private void OpenHouseRules()
        {
            ShowHouseRules(true);
            dialog.MoveFocusTo(houseRulesBackButton);
        }

        private void CloseHouseRules()
        {
            ShowHouseRules(false);
            dialog.MoveFocusTo(startButton);
        }

        private void ShowHouseRules(bool isVisible)
        {
            menuCard.EnableInClassList("hidden", isVisible);
            houseRulesCard.EnableInClassList("hidden", !isVisible);
            trickGuide.EnableInClassList("hidden", !isVisible);
        }

        // Escape, sent by UI Toolkit to the focused button.
        private void OnHouseRulesCancel(NavigationCancelEvent evt)
        {
            CloseHouseRules();
        }

        private void OnFocusIn(FocusInEvent evt)
        {
            Explain((evt.target as VisualElement)?.tooltip);
        }

        private void OnPointerOver(PointerOverEvent evt)
        {
            Explain((evt.target as VisualElement)?.tooltip);
        }

        // Elements without an explanation leave the last one standing.
        private void Explain(string text)
        {
            if (string.IsNullOrEmpty(text)) return;

            menuExplanation.text = text;
            houseRulesExplanation.text = text;
        }
    }
}
