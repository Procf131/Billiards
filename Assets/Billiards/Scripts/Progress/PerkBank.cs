using System.Collections.Generic;
using UnityEngine;

namespace Billiards.Progress
{
    /// <summary>Help a player can buy with points for the next shot.</summary>
    public enum Perk
    {
        /// <summary>Shows the complete paths of all balls, cushions included.</summary>
        LongLines,

        /// <summary>The computer finds a spectacular shot on this table and shows how to play it.</summary>
        TrickSpotter,

        /// <summary>No sway and no miscue.</summary>
        SteadyHand
    }

    /// <summary>
    /// Points, streaks and bought help of both players during a match.
    ///
    /// Every successful shot earns a few points plus whatever the tricks in it were worth, times the streak
    /// multiplier: x1, x1.5, x2, x2.5, then x3 for every further shot. A miss, a safety or a foul ends the
    /// streak but never costs points, so a player can save up over several visits.
    /// A perk is used up by the buyer's next shot, whether it helped or not.
    /// </summary>
    public sealed class PerkBank
    {
        private const int PointsPerShot = 20;
        private const float MultiplierStep = 0.5f;
        private const int LongestCountedStreak = 4;

        // Indexed by Perk. A shot with one small trick is worth about 50 points, so three or four of them in a
        // row buy one perk.
        private static readonly int[] Prices = { 200, 300, 150 };

        private readonly int[] points = new int[2];
        private readonly int[] streaks = new int[2];
        private readonly HashSet<Perk>[] active = { new HashSet<Perk>(), new HashSet<Perk>() };

        public static int PriceOf(Perk perk)
        {
            return Prices[(int)perk];
        }

        public int PointsOf(int player)
        {
            return points[player];
        }

        /// <summary>Successful shots in a row. Raises the points of the next one.</summary>
        public int StreakOf(int player)
        {
            return streaks[player];
        }

        /// <summary>What the points of the next successful shot are multiplied by.</summary>
        public float MultiplierOf(int player)
        {
            return 1f + MultiplierStep * Mathf.Min(streaks[player], LongestCountedStreak);
        }

        public bool CanBuy(int player, Perk perk)
        {
            return points[player] >= PriceOf(perk) && !IsActive(player, perk);
        }

        /// <summary>Returns false if the player can't afford it or already has it.</summary>
        public bool Buy(int player, Perk perk)
        {
            if (!CanBuy(player, perk)) return false;
            points[player] -= PriceOf(perk);
            active[player].Add(perk);
            return true;
        }

        /// <summary>Bought and not used up yet.</summary>
        public bool IsActive(int player, Perk perk)
        {
            return active[player].Contains(perk);
        }

        /// <summary>Call after every shot: uses up perks, moves the streak on and books the points. Returns points gained.</summary>
        public int EndShot(int shooter, bool keptTheTurn, IReadOnlyList<TrickAward> awards)
        {
            active[shooter].Clear();

            // The shot that wins the rack doesn't keep the turn, but its tricks count.
            bool wasSuccessful = keptTheTurn || awards.Count > 0;
            if (!wasSuccessful)
            {
                streaks[shooter] = 0;
                return 0;
            }

            int worth = PointsPerShot;
            foreach (TrickAward award in awards) worth += award.Points;

            int gained = Mathf.RoundToInt(worth * MultiplierOf(shooter));
            points[shooter] += gained;
            streaks[shooter]++;
            return gained;
        }
    }
}
