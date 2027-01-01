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
        [SerializeField] private OnlinePanel online;
        [SerializeField] private GuidePanel guide;

        private VisualElement menu;
        private Dialog dialog;
        private MatchOptions options;

        private VisualElement menuCard;
        private VisualElement houseRulesCard;
        private VisualElement callGroup;
        private VisualElement customGroup;
        private VisualElement opponentRow;
        private VisualElement guides;
        private VisualElement trickGuide;
        private VisualElement wildGuide;
        private VisualElement trickGroup;
        private VisualElement wildGroup;
        private Label menuExplanation;
        private Label houseRulesExplanation;
        private Label houseRulesSummary;

        private Button startButton;
        private Button houseRulesButton;
        private Button houseRulesBackButton;
        private Button settingsButton;
        private Button guideButton;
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

            menu.Q<Label>("versionLabel").text = "v" + Application.version;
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
            guides = menu.Q<VisualElement>("guides");
            wildGuide = menu.Q<VisualElement>("wildGuide");
            WildGuide.Build(menu.Q<VisualElement>("wildGuideList"));
            trickGroup = menu.Q<VisualElement>("trickGroup");
            wildGroup = menu.Q<VisualElement>("wildGroup");
        }

        private void BindButtons()
        {
            startButton = menu.Q<Button>("startButton");
            houseRulesButton = menu.Q<Button>("houseRulesButton");
            houseRulesBackButton = menu.Q<Button>("houseRulesBackButton");
            settingsButton = menu.Q<Button>("menuSettingsButton");
            guideButton = menu.Q<Button>("menuGuideButton");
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
            guideButton.clicked += OpenGuide;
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
            guideButton.clicked -= OpenGuide;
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
            opponentRow.SetEnabled(!options.IsAlone);
            startButton.text = isChallenge ? "Choose a challenge" : settingsSoFar.Mode == GameMode.Sandbox ? "Open the sandbox" : options.IsOnline ? "Play online" : "Start";
            callGroup.SetEnabled(settingsSoFar.Mode == GameMode.EightBall);
            customGroup.EnableInClassList("hidden", options.Style != PlayStyle.Custom);
            houseRulesSummary.text = MenuText.HouseRules(settingsSoFar);
            game.ShowInMenu(settingsSoFar);
        }

        private void StartMatch()
        {
            MatchSettings settingsNow = options.ToSettings();
            if (settingsNow.Mode == GameMode.Challenge) challenges.Open(settingsNow, startButton);
            else if (options.IsOnline) guide.ExplainBefore(settingsNow, () => online.Open(settingsNow, startButton), startButton);
            else guide.ExplainBefore(settingsNow, () => game.StartMatch(settingsNow), startButton);
        }

        private void OpenGuide()
        {
            guide.Open(options.ToSettings(), guideButton);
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
            guides.EnableInClassList("hidden", !isVisible);
            if (!isVisible) return;

            MatchSettings settingsSoFar = options.ToSettings();
            ShowGuide(settingsSoFar.WildBalls ? wildGuide : settingsSoFar.TrickPoints ? trickGuide : null);
        }

        // There is room for one at a time: the one for the rule the player points at.
        private void ShowGuide(VisualElement guide)
        {
            trickGuide.EnableInClassList("hidden", guide != trickGuide);
            wildGuide.EnableInClassList("hidden", guide != wildGuide);
        }

        private void PointAt(VisualElement element)
        {
            Explain(element?.tooltip);
            if (trickGroup.Contains(element)) ShowGuide(trickGuide);
            else if (wildGroup.Contains(element)) ShowGuide(wildGuide);
        }

        // Escape, sent by UI Toolkit to the focused button.
        private void OnHouseRulesCancel(NavigationCancelEvent evt)
        {
            CloseHouseRules();
        }

        private void OnFocusIn(FocusInEvent evt)
        {
            PointAt(evt.target as VisualElement);
        }

        private void OnPointerOver(PointerOverEvent evt)
        {
            PointAt(evt.target as VisualElement);
        }

        // Over anything without an explanation of its own, the chosen mode is explained.
        private void Explain(string text)
        {
            if (string.IsNullOrEmpty(text)) text = options.StyleExplanation;

            menuExplanation.text = text;
            houseRulesExplanation.text = text;
        }
    }
}
