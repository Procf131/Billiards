using Billiards.Core;
using Billiards.Game;
using Billiards.Rules;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Billiards.Presentation
{
    /// <summary>
    /// A challenge while it is played: the task on the left, the shots that are left on the right. One key
    /// starts it again at any time; only a solved one gets a panel.
    /// </summary>
    public sealed class ChallengeHud : MonoBehaviour
    {
        private const long StarDelayMilliseconds = 450;

        [SerializeField] private UIDocument document;
        [SerializeField] private GameController game;
        [SerializeField] private ChallengeKeeper keeper;
        [SerializeField] private ChallengeMenu menu;
        [SerializeField] private SoundPlayer sounds;

        private StarRow stars;
        private VisualElement goalPanel;
        private VisualElement shotsPanel;
        private Label nameLabel;
        private Label hintLabel;
        private Label shotsLabel;
        private Label wayLabel;

        private Button restartButton;
        private VisualElement retryBar;
        private Button retryButton;
        private Button leaveButton;

        private Dialog result;
        private Label resultTitle;
        private Label bestLabel;
        private Button nextButton;
        private Button againButton;
        private Button levelsButton;

        private int Level => game.Settings.Level;
        private bool IsChallenge => game.Stage != TurnStage.Menu && game.Settings.Mode == GameMode.Challenge;
        private bool IsOver => IsChallenge && (game.Stage == TurnStage.RackOver || game.Stage == TurnStage.MatchOver);
        private bool IsSolved => IsOver && game.Match.End == RackEnd.ChallengeSolved;

        private void OnEnable()
        {
            VisualElement root = document.rootVisualElement;
            BindPanels(root);
            BindResult(root);
            game.StateChanged += Refresh;
            restartButton.clicked += TryAgain;
            retryButton.clicked += TryAgain;
            leaveButton.clicked += ShowLevels;
            nextButton.clicked += PlayNext;
            againButton.clicked += TryAgain;
            levelsButton.clicked += ShowLevels;
        }

        private void OnDisable()
        {
            game.StateChanged -= Refresh;
            restartButton.clicked -= TryAgain;
            retryButton.clicked -= TryAgain;
            leaveButton.clicked -= ShowLevels;
            nextButton.clicked -= PlayNext;
            againButton.clicked -= TryAgain;
            levelsButton.clicked -= ShowLevels;
        }

        private void BindPanels(VisualElement root)
        {
            goalPanel = root.Q<VisualElement>("goalPanel");
            shotsPanel = root.Q<VisualElement>("shotsPanel");
            nameLabel = root.Q<Label>("challengeNameLabel");
            hintLabel = root.Q<Label>("challengeHintLabel");
            shotsLabel = root.Q<Label>("shotsLeftLabel");
            wayLabel = root.Q<Label>("challengeWayLabel");
            restartButton = root.Q<Button>("challengeRestartButton");
            retryBar = root.Q<VisualElement>("retryBar");
            retryButton = root.Q<Button>("retryButton");
            leaveButton = root.Q<Button>("retryLevelsButton");
        }

        private void BindResult(VisualElement root)
        {
            VisualElement panel = root.Q<VisualElement>("challengeResult");
            result = new Dialog(panel);
            resultTitle = panel.Q<Label>("challengeResultTitle");
            bestLabel = panel.Q<Label>("challengeBestLabel");
            nextButton = panel.Q<Button>("nextLevelButton");
            againButton = panel.Q<Button>("sameLevelButton");
            levelsButton = panel.Q<Button>("resultLevelsButton");

            VisualElement holder = panel.Q<VisualElement>("resultStars");
            holder.Clear();
            stars = new StarRow();
            stars.AddToClassList("stars--large");
            holder.Add(stars);
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || !IsChallenge || game.Paused) return;

            if (keyboard[KeyMap.KeyOf(GameAction.Restart)].wasPressedThisFrame)
            {
                TryAgain();
                return;
            }
            if (!IsOver || IsSolved) return;

            bool wantsRetry = keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame;
            if (wantsRetry) TryAgain();
            else if (keyboard.escapeKey.wasPressedThisFrame) ShowLevels();
        }

        private void Refresh()
        {
            goalPanel.EnableInClassList("hidden", !IsChallenge);
            shotsPanel.EnableInClassList("hidden", !IsChallenge);
            restartButton.EnableInClassList("hidden", !IsChallenge || IsOver);
            retryBar.EnableInClassList("hidden", !IsOver || IsSolved);
            if (IsChallenge) ShowGoal(ChallengeCatalog.Levels[Level]);

            if (!IsSolved) result.Close();
            else if (!result.IsOpen) ShowResult();
        }

        private void ShowGoal(ChallengeLevel level)
        {
            int shotsLeft = game.Match.ShotsLeft;
            nameLabel.text = $"{Level + 1}  {level.Name}";
            hintLabel.text = level.Hint;
            shotsLabel.text = shotsLeft == 1 ? "1 shot left" : shotsLeft + " shots left";
            wayLabel.text = level.Way == "" ? "3 stars: in one shot" : "3 stars: in one shot, " + level.Way;
        }

        private void ShowResult()
        {
            bool hasNext = Level + 1 < ChallengeCatalog.Levels.Count;
            resultTitle.text = hasNext ? "Solved!" : "Solved! That was the last one.";
            bestLabel.text = keeper.IsNewBest ? "New personal best" : $"Your best: {keeper.Records.StarsOf(Level)} of 3";
            nextButton.EnableInClassList("hidden", !hasNext);
            result.Open(hasNext ? nextButton : againButton);

            stars.Show(0);
            for (int i = 1; i <= game.Match.Stars; i++) LightStar(i);
        }

        // One after the other, each with a sound.
        private void LightStar(int number)
        {
            stars.schedule.Execute(() =>
            {
                stars.Show(number);
                sounds.PlayPerk();
            }).StartingIn(number * StarDelayMilliseconds);
        }

        private void TryAgain()
        {
            menu.Play(Level);
        }

        private void PlayNext()
        {
            menu.Play(Level + 1);
        }

        private void ShowLevels()
        {
            MatchSettings settings = game.Settings;
            game.ReturnToMenu();
            menu.Open(settings, null);
        }
    }
}
