using System.Collections.Generic;
using Billiards.Core;

namespace Billiards.Presentation
{
    /// <summary>Names of modes and rules, for the menu and for the line under the score.</summary>
    public static class MenuText
    {
        private static readonly PlayStyle[] Styles =
        {
            PlayStyle.Classic, PlayStyle.TopDown, PlayStyle.Guided, PlayStyle.Realistic
        };

        /// <summary>
        /// The mode these settings stand for, or the aim lines if the players mixed their own (next to the eye icon). Settings don't
        /// store the mode, so this finds the one that would lead to the same rules.
        /// </summary>
        public static string ModeName(MatchSettings settings)
        {
            foreach (PlayStyle style in Styles)
            {
                MatchSettings candidate = settings;
                candidate.Apply(style);
                bool same = candidate.Views == settings.Views
                    && candidate.AimAid == settings.AimAid
                    && candidate.RealisticCue == settings.RealisticCue;
                if (same) return NameOf(style);
            }
            return NameOf(settings.AimAid);
        }

        /// <summary>What a mode switches on, straight from the settings it makes. Shown instead of a description.</summary>
        public static string SettingsOf(PlayStyle style)
        {
            if (style == PlayStyle.Custom) return "You set everything yourself, under House rules below.";

            MatchSettings settings = MatchSettings.Default;
            settings.Apply(style);
            return $"Views: {NameOf(settings.Views)}\nAim lines: {LengthOf(settings.AimAid)}\nShooting: {(settings.RealisticCue ? "realistic" : "relaxed")}";
        }

        private static string NameOf(ViewRule views)
        {
            switch (views)
            {
                case ViewRule.TopDownOnly: return "only from above";
                case ViewRule.SightsOnly: return "only behind the cue";
                default: return "behind the cue and from above";
            }
        }

        private static string LengthOf(AimAid aid)
        {
            switch (aid)
            {
                case AimAid.Off: return "off";
                case AimAid.Short: return "short";
                case AimAid.Long: return "long";
                default: return "only marks on the cushions";
            }
        }

        public static string GameName(GameMode mode)
        {
            switch (mode)
            {
                case GameMode.NineBall: return "9-ball";
                case GameMode.Snooker: return "snooker";
                case GameMode.Challenge: return "challenges";
                case GameMode.Sandbox: return "sandbox";
                default: return "8-ball";
            }
        }

        public static string Extras(MatchSettings settings)
        {
            var parts = new List<string>();
            if (settings.TrickPoints) parts.Add("trick points");
            if (settings.WildBalls) parts.Add("wild balls");
            if (settings.MoveBalls) parts.Add("move balls");
            if (settings.WalkToShots) parts.Add("walk");
            return parts.Count == 0 ? "none" : string.Join(", ", parts);
        }

        public static string HouseRules(MatchSettings settings)
        {
            var parts = new List<string>();
            if (settings.Mode == GameMode.EightBall) parts.Add(NameOf(settings.Calls));
            return parts.Count == 0 ? "standard" : string.Join(", ", parts);
        }

        private static string NameOf(PlayStyle style)
        {
            switch (style)
            {
                case PlayStyle.TopDown: return "Top-down";
                case PlayStyle.Guided: return "Guided";
                case PlayStyle.Realistic: return "Realistic";
                default: return "Classic";
            }
        }

        private static string NameOf(AimAid aid)
        {
            switch (aid)
            {
                case AimAid.Off: return "No lines";
                case AimAid.Short: return "Short";
                case AimAid.Cushions: return "Cushions";
                default: return "Long";
            }
        }

        private static string NameOf(CallRule rule)
        {
            switch (rule)
            {
                case CallRule.Off: return "no calls";
                case CallRule.EightOnly: return "call the eight";
                default: return "call every shot";
            }
        }
    }
}
