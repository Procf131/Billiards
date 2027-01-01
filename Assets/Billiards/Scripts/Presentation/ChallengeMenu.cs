using System.Collections.Generic;
using Billiards.Core;
using Billiards.Game;
using Billiards.Progress;
using Billiards.Rules;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Billiards.Presentation
{
    /// <summary>The grid of trick shot challenges. Opens from the main menu and after a challenge.</summary>
    public sealed class ChallengeMenu : MonoBehaviour
    {
        [SerializeField] private UIDocument document;
        [SerializeField] private GameController game;
        [SerializeField] private ChallengeKeeper keeper;

        private Dialog dialog;
        private VisualElement grid;
        private Label totalLabel;
        private Label infoLabel;
        private Button backButton;
        private MatchSettings settings = MatchSettings.Default;

        private static IReadOnlyList<ChallengeLevel> Levels => ChallengeCatalog.Levels;

        private void OnEnable()
        {
            VisualElement panel = document.rootVisualElement.Q<VisualElement>("challengeMenu");
            dialog = new Dialog(panel);
            grid = panel.Q<VisualElement>("levelGrid");
            totalLabel = panel.Q<Label>("levelTotalLabel");
            infoLabel = panel.Q<Label>("levelInfoLabel");
            backButton = panel.Q<Button>("levelsBackButton");
            backButton.clicked += Close;
        }

        private void OnDisable()
        {
            backButton.clicked -= Close;
        }

        private void Update()
        {
            if (!dialog.IsOpen || Keyboard.current == null) return;
            if (Keyboard.current.escapeKey.wasPressedThisFrame) Close();
        }

        /// <param name="chosen">View, lines and cueing from the main menu. Everything else is fixed for challenges.</param>
        /// <param name="opener">Gets the keyboard focus back when the menu closes.</param>
        public void Open(MatchSettings chosen, Button opener)
        {
            settings = chosen;
            settings.Mode = GameMode.Challenge;
            settings.ComputerPlaysPlayer2 = false;
            settings.TrickPoints = false;
            settings.Calls = CallRule.Off;
            settings.RaceTo = 1;

            dialog.Open(BuildGrid(), opener);
        }

        public void Play(int level)
        {
            settings.Level = level;
            dialog.Close();
            game.StartMatch(settings);
        }

        private void Close()
        {
            dialog.Close();
        }

        /// <summary>Returns the button of the first challenge that still wants to be solved.</summary>
        private Button BuildGrid()
        {
            ChallengeRecords records = keeper.Records;
            totalLabel.text = $"{records.TotalStars} / {Levels.Count * ChallengeLevel.MaxStars} stars";
            infoLabel.text = "Solve a challenge to open the next one.";

            Button next = null;
            grid.Clear();
            for (int level = 0; level < Levels.Count; level++)
            {
                Button tile = BuildTile(level, records);
                grid.Add(tile);
                if (next == null && records.IsUnlocked(level) && !records.IsSolved(level)) next = tile;
            }
            return next ?? backButton;
        }

        private Button BuildTile(int level, ChallengeRecords records)
        {
            ChallengeLevel challenge = Levels[level];
            bool isUnlocked = records.IsUnlocked(level);
            bool isHidden = challenge.IsSecret && !isUnlocked;

            var tile = new Button(() => Play(level));
            tile.AddToClassList("level");
            tile.Add(MakeLabel((level + 1).ToString(), "level__number"));
            tile.Add(MakeLabel(isHidden ? "???" : challenge.Name, "level__name"));

            var stars = new StarRow();
            stars.Show(records.StarsOf(level));
            tile.Add(stars);

            tile.SetEnabled(isUnlocked);
            tile.RegisterCallback<PointerEnterEvent>(evt => infoLabel.text = challenge.StarText);
            tile.RegisterCallback<FocusEvent>(evt => infoLabel.text = challenge.StarText);
            return tile;
        }

        private static Label MakeLabel(string text, string className)
        {
            var label = new Label(text) { pickingMode = PickingMode.Ignore };
            label.AddToClassList(className);
            return label;
        }
    }
}
