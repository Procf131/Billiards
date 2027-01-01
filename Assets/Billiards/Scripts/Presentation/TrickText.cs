using System.Collections.Generic;
using System.Globalization;
using Billiards.Core;
using Billiards.Game;
using Billiards.Progress;
using UnityEngine;

namespace Billiards.Presentation
{
    /// <summary>Words for trick points and the help they buy.</summary>
    public static class TrickText
    {
        private const float NoSpin = 0.12f;
        private const float LittleSpin = 0.4f;
        private const float MuchSpin = 0.75f;
        private const float RaisedCue = 10f;

        public static string NameOf(Perk perk)
        {
            switch (perk)
            {
                case Perk.LongLines: return "Long lines";
                case Perk.TrickPlay: return "Trick play";
                case Perk.MagnetPocket: return "Magnet pocket";
                case Perk.SecondChance: return "Second chance";
                case Perk.SteadyHand: return "Steady hand";
                default: return perk.ToString();
            }
        }

        /// <summary>For the row above the power bar, which must not grow into the middle of the screen.</summary>
        public static string ShortNameOf(Perk perk)
        {
            switch (perk)
            {
                case Perk.MagnetPocket: return "Magnet";
                case Perk.SecondChance: return "2nd chance";
                case Perk.SteadyHand: return "Steady";
                default: return NameOf(perk);
            }
        }

        public static string ExplanationOf(Perk perk)
        {
            switch (perk)
            {
                case Perk.LongLines: return "Shows the complete paths for one shot. Without aim lines: where to aim on the cushions.";
                case Perk.TrickPlay: return "Finds tricks on this table. Pick one, follow the line, let go in the green.";
                case Perk.MagnetPocket: return "For one shot the called pocket pulls balls in.";
                case Perk.SecondChance: return "If your next shot misses or fouls, it is taken back and you shoot again.";
                case Perk.SteadyHand: return "For one shot your hand does not shake and the tip cannot slip.";
                default: return "";
            }
        }

        /// <summary>"350 pts  x1.5": the multiplier is for the next good shot.</summary>
        public static string Balance(int points, float multiplier)
        {
            string text = points + " pts";
            return multiplier > 1f ? text + "  x" + multiplier.ToString("0.#", CultureInfo.InvariantCulture) : text;
        }

        /// <summary>"5: free magnet", or an empty string after the last reward.</summary>
        public static string NextReward(int streak)
        {
            int next = StreakRewards.NextAfter(streak);
            return next == 0 ? "" : $"Next: {ShortNameOf(StreakRewards.At(next).Value).ToLowerInvariant()}";
        }

        public static string FreeHelp(Perk perk)
        {
            return "Free: " + NameOf(perk).ToLowerInvariant();
        }

        /// <summary>The headline for a shot: its best trick, or the best two.</summary>
        public static string Headline(IReadOnlyList<TrickAward> awards)
        {
            TrickAward best = default;
            TrickAward second = default;
            foreach (TrickAward award in awards)
            {
                if (award.Points > best.Points)
                {
                    second = best;
                    best = award;
                }
                else if (award.Points > second.Points) second = award;
            }
            return second.Name == null ? best.Name : best.Name + " + " + second.Name.ToLowerInvariant();
        }

        /// <summary>"the 6 to the top middle, 50% power, a little left spin"</summary>
        public static string Describe(SuggestedShot shot, GameMode mode)
        {
            string text = $"{Mathf.RoundToInt(shot.Power01 * 100f)}% power, {DescribeSpin(shot.Strike.TipOffset)}";
            if (shot.PocketIndex >= 0)
            {
                text = $"{BallNames.Of(shot.BallId, mode)} to the {HudText.PocketName(shot.PocketIndex)}, {text}";
            }
            return shot.Strike.Elevation > RaisedCue ? $"{text}, cue up {shot.Strike.Elevation:0}\u00B0" : text;
        }

        private static string DescribeSpin(Vector2 tip)
        {
            float amount = tip.magnitude;
            if (amount < NoSpin) return "no spin";

            bool isSide = Mathf.Abs(tip.x) > Mathf.Abs(tip.y);
            string kind = isSide
                ? (tip.x > 0f ? "right spin" : "left spin")
                : (tip.y > 0f ? "follow" : "draw");
            if (amount < LittleSpin) return "a little " + kind;
            return amount > MuchSpin ? "a lot of " + kind : kind;
        }
    }
}
