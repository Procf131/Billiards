using System;
using Billiards.Core;
using UnityEngine.UIElements;

namespace Billiards.Presentation
{
    /// <summary>
    /// All rows of the main menu that describe a match, and the settings they add up to. The buttons of a row
    /// are in the order of the matching enum, so the selected index is the enum value.
    /// </summary>
    public sealed class MatchOptions
    {
        private const string SavePrefix = "Menu.";
        private const int ComputerOption = 1;
        private const int OnlineOption = 2;
        private const int OnOption = 1;
        private const int RealisticOption = 1;
        private const int BigTableOption = 1;
        private static readonly int[] RaceLengths = { 1, 3, 5 };

        private readonly OptionRow mode;
        private readonly OptionRow style;
        private readonly OptionRow opponent;
        private readonly OptionRow race;
        private readonly OptionRow speed;
        private readonly OptionRow table;
        private readonly VisualElement tableGroup;
        private readonly OptionRow calls;
        private readonly OptionRow trickPoints;
        private readonly OptionRow wildBalls;
        private readonly OptionRow moveBalls;
        private readonly OptionRow afterShot;
        private readonly OptionRow views;
        private readonly OptionRow aimAid;
        private readonly OptionRow cueing;
        private readonly OptionRow[] all;

        public MatchOptions(VisualElement menu)
        {
            mode = Row(menu, "modeOptions", 0);
            style = Row(menu, "styleOptions", 0);
            opponent = Row(menu, "opponentOptions", 0);
            race = Row(menu, "raceOptions", 0);
            speed = Row(menu, "speedOptions", 0);
            table = Row(menu, "tableOptions", BigTableOption);
            int index = 0;
            foreach (Button button in menu.Q<VisualElement>("styleOptions").Query<Button>().ToList()) button.tooltip = MenuText.SettingsOf((PlayStyle)index++);
            tableGroup = menu.Q<VisualElement>("tableGroup");
            calls = Row(menu, "callOptions", (int)CallRule.EveryShot);
            trickPoints = Row(menu, "trickOptions", 0);
            wildBalls = Row(menu, "wildOptions", 0);
            moveBalls = Row(menu, "moveOptions", 0);
            afterShot = Row(menu, "afterShotOptions", 0);
            views = Row(menu, "viewOptions", 0);
            aimAid = Row(menu, "aimAidOptions", (int)AimAid.Short);
            cueing = Row(menu, "cueingOptions", 0);

            all = new[] { mode, style, opponent, race, speed, table, calls, trickPoints, wildBalls, moveBalls, afterShot, views, aimAid, cueing };
            foreach (OptionRow row in all) row.Changed += OnChanged;
            ShowWhatApplies();
        }

        public event Action Changed;

        /// <summary>The opponent sits at another computer.</summary>
        public bool IsOnline => opponent.Selected == OnlineOption && !IsAlone;

        /// <summary>A game without an opponent.</summary>
        public bool IsAlone => (GameMode)mode.Selected == GameMode.Challenge || (GameMode)mode.Selected == GameMode.Sandbox;

        public PlayStyle Style => (PlayStyle)style.Selected;

        /// <summary>What to explain before the player has pointed at anything.</summary>
        public string StyleExplanation => style.SelectedButton.tooltip;

        public MatchSettings ToSettings()
        {
            // The custom rows count unless the chosen style replaces them.
            var settings = new MatchSettings
            {
                Mode = (GameMode)mode.Selected,
                ComputerPlaysPlayer2 = opponent.Selected == ComputerOption,
                Calls = (CallRule)calls.Selected,
                Views = (ViewRule)views.Selected,
                AimAid = (AimAid)aimAid.Selected,
                RealisticCue = cueing.Selected == RealisticOption,
                TrickPoints = trickPoints.Selected == OnOption,
                WildBalls = wildBalls.Selected == OnOption,
                MoveBalls = moveBalls.Selected == OnOption,
                WalkToShots = afterShot.Selected == OnOption,
                Speed = (GameSpeed)speed.Selected,
                BigTable = table.Selected == BigTableOption,
                RaceTo = RaceLengths[race.Selected]
            };
            settings.Apply(Style);
            settings.IsCustom = Style == PlayStyle.Custom;
            if (settings.Mode == GameMode.Sandbox) SetUpSandbox(ref settings);
            return settings;
        }

        // Balls are moved from above and tried from below, and there is nobody to play against.
        private static void SetUpSandbox(ref MatchSettings settings)
        {
            settings.Views = ViewRule.Both;
            settings.ComputerPlaysPlayer2 = false;
            settings.WildBalls = false; // there the player picks them one by one
            settings.MoveBalls = false; // and this is always possible
        }

        public void Unbind()
        {
            foreach (OptionRow row in all)
            {
                row.Changed -= OnChanged;
                row.Unbind();
            }
        }

        private static OptionRow Row(VisualElement menu, string name, int defaultIndex)
        {
            return new OptionRow(menu.Q<VisualElement>(name), SavePrefix + name, defaultIndex);
        }

        // Snooker and the challenges bring their own table.
        private void ShowWhatApplies()
        {
            var game = (GameMode)mode.Selected;
            tableGroup.SetEnabled(game == GameMode.EightBall || game == GameMode.NineBall || game == GameMode.Sandbox);
        }

        private void OnChanged()
        {
            ShowWhatApplies();
            Changed?.Invoke();
        }
    }
}
