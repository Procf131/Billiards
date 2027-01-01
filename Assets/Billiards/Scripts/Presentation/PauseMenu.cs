using Billiards.Game;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Billiards.Presentation
{
    /// <summary>Opens with Escape or the pause button and freezes the game until it closes.</summary>
    public sealed class PauseMenu : MonoBehaviour
    {
        [SerializeField] private UIDocument document;
        [SerializeField] private GameController game;
        [SerializeField] private SettingsPanel settings;
        [SerializeField] private GuidePanel guide;
        [SerializeField] private RulesPanel rules;

        private Dialog dialog;
        private Button pauseButton;
        private Button helpButton;
        private Button resumeButton;
        private Button rulesButton;
        private Button settingsButton;
        private Button guideButton;
        private Button restartButton;
        private Button mainMenuButton;
        private Button quitButton;

        private void OnEnable()
        {
            VisualElement root = document.rootVisualElement;
            dialog = new Dialog(root.Q<VisualElement>("pauseMenu"));
            pauseButton = root.Q<Button>("pauseButton");
            helpButton = root.Q<Button>("helpButton");
            resumeButton = root.Q<Button>("resumeButton");
            rulesButton = root.Q<Button>("pauseRulesButton");
            settingsButton = root.Q<Button>("pauseSettingsButton");
            guideButton = root.Q<Button>("pauseGuideButton");
            restartButton = root.Q<VisualElement>("pauseMenu").Q<Button>("restartButton");
            mainMenuButton = root.Q<Button>("pauseMenuButton");
            quitButton = root.Q<Button>("pauseQuitButton");

            game.StateChanged += Refresh;
            pauseButton.clicked += TogglePause;
            helpButton.clicked += Help;
            resumeButton.clicked += Resume;
            rulesButton.clicked += OpenRules;
            settingsButton.clicked += OpenSettings;
            guideButton.clicked += OpenGuide;
            restartButton.clicked += RestartMatch;
            mainMenuButton.clicked += ReturnToMenu;
            quitButton.clicked += ApplicationExit.Quit;
        }

        private void OnDisable()
        {
            game.StateChanged -= Refresh;
            pauseButton.clicked -= TogglePause;
            helpButton.clicked -= Help;
            resumeButton.clicked -= Resume;
            rulesButton.clicked -= OpenRules;
            settingsButton.clicked -= OpenSettings;
            guideButton.clicked -= OpenGuide;
            restartButton.clicked -= RestartMatch;
            mainMenuButton.clicked -= ReturnToMenu;
            quitButton.clicked -= ApplicationExit.Quit;
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (settings.UsesEscape || guide.UsesEscape || rules.UsesEscape) return;
            if (keyboard == null) return;
            if (keyboard.escapeKey.wasPressedThisFrame) TogglePause();
            else if (!game.Paused && keyboard[KeyMap.KeyOf(GameAction.Guide)].wasPressedThisFrame) Help();
        }

        private void Refresh()
        {
            restartButton.EnableInClassList("hidden", game.IsGuest); // only the host deals
            rulesButton.EnableInClassList("hidden", !game.CanChangeRules);
            if (game.Paused) dialog.Open(resumeButton);
            else dialog.Close();
        }

        private void TogglePause()
        {
            if (game.Paused) Resume();
            else if (CanPause()) game.Paused = true;
        }

        // The menu and the results already have a panel open, and a charging shot uses Escape to cancel.
        private bool CanPause()
        {
            bool hasPanel = game.Stage == TurnStage.Menu
                || game.Stage == TurnStage.RackOver
                || game.Stage == TurnStage.MatchOver;
            return !hasPanel && !game.IsCharging;
        }

        private void Resume()
        {
            game.Paused = false;
        }

        private void OpenRules()
        {
            rules.Open(rulesButton);
        }

        private void OpenSettings()
        {
            settings.Open(settingsButton);
        }

        private void OpenGuide()
        {
            guide.Open(game.Settings, guideButton);
        }

        // Straight from the table and back to it, without the pause menu in between.
        private void Help()
        {
            if (game.Paused || !CanPause()) return;
            game.Paused = true;
            guide.Open(game.Settings, guideButton, Resume);
        }

        private void RestartMatch()
        {
            game.Paused = false;
            game.StartMatch(game.Settings);
        }

        private void ReturnToMenu()
        {
            game.Paused = false;
            game.ReturnToMenu();
        }
    }
}
