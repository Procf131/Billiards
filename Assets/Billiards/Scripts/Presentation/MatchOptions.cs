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
        private static readonly int[] RaceLengths = { 1, 3, 5 };

        private readonly OptionRow mode;
        private readonly OptionRow style;
        private readonly OptionRow opponent;
        private readonly OptionRow race;
        private readonly OptionRow speed;
        private readonly OptionRow calls;
        private readonly OptionRow trickPoints;
        private readonly OptionRow wildBalls;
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
            calls = Row(menu, "callOptions", (int)CallRule.EveryShot);
            trickPoints = Row(menu, "trickOptions", 0);
            wildBalls = Row(menu, "wildOptions", 0);
            views = Row(menu, "viewOptions", 0);
            aimAid = Row(menu, "aimAidOptions", (int)AimAid.Short);
            cueing = Row(menu, "cueingOptions", 0);

            all = new[] { mode, style, opponent, race, speed, calls, trickPoints, wildBalls, views, aimAid, cueing };
            foreach (OptionRow row in all) row.Changed += OnChanged;
        }

        public event Action Changed;

        /// <summary>The opponent sits at another computer.</summary>
        public bool IsOnline => opponent.Selected == OnlineOption;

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
                Speed = (GameSpeed)speed.Selected,
                RaceTo = RaceLengths[race.Selected]
            };
            settings.Apply(Style);
            return settings;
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

        private void OnChanged()
        {
            Changed?.Invoke();
        }
    }
}
