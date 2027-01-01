using System.Collections.Generic;
using Billiards.Core;
using UnityEngine;

namespace Billiards.Progress
{
    /// <summary>Help a player can buy with points for the next shot.</summary>
    public enum Perk
    {
        /// <summary>Shows the complete paths of all balls, cushions included.</summary>
        LongLines,

        /// <summary>The computer finds up to three trick shots on this table and helps to play the chosen one.</summary>
        TrickPlay,

        /// <summary>The called pocket catches balls generously. Without calls every pocket does.</summary>
        MagnetPocket,

        /// <summary>If the shot misses or is a foul, everything goes back and the player shoots again. Once.</summary>
        SecondChance,

        /// <summary>No sway and no miscue. Only exists with realistic cueing, where it does something.</summary>
        SteadyHand
    }

    /// <summary>What one shot did to the points and the help of its shooter.</summary>
    public struct ShotEarnings
    {
        /// <summary>Everything that was booked, streak and doubled tricks included.</summary>
        public int Points;

        /// <summary>The shot was played with TrickPlay, so its tricks counted double.</summary>
        public bool TricksCountDouble;

        /// <summary>Help won with a streak. It is active right away, for the next own shot.</summary>
        public Perk? FreePerk;

        /// <summary>The shot has to be undone: the caller puts balls and rules back and the player shoots again.</summary>
        public bool UsedSecondChance;
    }

    /// <summary>
    /// Points, streaks and bought help of both players during a match.
    ///
    /// Every successful shot earns a few points plus whatever the tricks in it were worth, times the streak
    /// multiplier: x1, x1.5, x2, x2.5, then x3 for every further shot. The 3rd, 5th and 7th shot of a streak also
    /// win a perk. A miss, a safety or a foul ends the streak but never costs points, so a player can save up over
    /// several visits.
    /// A perk is used up by the buyer's next shot, whether it helped or not. Only SecondChance waits until it is
    /// needed. When it is, the shot never happened: streak, points and the other perks stay as they were.
    /// </summary>
    public sealed class PerkBank
    {
        private const int PointsPerShot = 20;
        private const float MultiplierStep = 0.5f;
        private const int LongestCountedStreak = 4;

        // Indexed by Perk. With one small trick per shot, a streak of two buys the cheapest ones and a streak of
        // four buys any.
        private static readonly int[] Prices = { 120, 200, 150, 250, 80 };

        private static readonly Dictionary<int, Perk> StreakRewards = new Dictionary<int, Perk>
        {
            { 3, Perk.LongLines },
            { 5, Perk.MagnetPocket },
            { 7, Perk.TrickPlay }
        };

        private bool realisticCue;
        private readonly int[] points = new int[2];
        private readonly int[] streaks = new int[2];
        private readonly HashSet<Perk>[] active = { new HashSet<Perk>(), new HashSet<Perk>() };

        /// <param name="isFree">Help costs nothing and can't be won either: for the sandbox.</param>
        public PerkBank(bool realisticCue, bool isFree = false)
        {
            this.realisticCue = realisticCue;
            IsFree = isFree;
        }

        public bool IsFree { get; }

        /// <summary>The steady hand is only for sale with realistic cueing. Points and streaks stay.</summary>
        public void ChangeCueing(bool realistic)
        {
            realisticCue = realistic;
        }

        public static int PriceOf(Perk perk)
        {
            return Prices[(int)perk];
        }

        /// <summary>The perk a player wins with this many successful shots in a row, if any.</summary>
        public static Perk? RewardAt(int streak)
        {
            return StreakRewards.TryGetValue(streak, out Perk reward) ? reward : (Perk?)null;
        }

        /// <summary>False for help that would do nothing in this match.</summary>
        public bool IsOffered(Perk perk)
        {
            if (perk == Perk.SecondChance && IsFree) return false; // nothing is a miss there, and any shot can be repeated
            return perk != Perk.SteadyHand || realisticCue;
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
            return IsOffered(perk) && (IsFree || points[player] >= PriceOf(perk)) && !IsActive(player, perk);
        }

        /// <summary>Returns false if the player can't afford it or already has it.</summary>
        public bool Buy(int player, Perk perk)
        {
            if (!CanBuy(player, perk)) return false;
            if (!IsFree) points[player] -= PriceOf(perk);
            active[player].Add(perk);
            return true;
        }

        /// <summary>Takes back help that turned out to be useless. The player gets its price, also if it was won.</summary>
        public void Refund(int player, Perk perk)
        {
            if (active[player].Remove(perk) && !IsFree) points[player] += PriceOf(perk);
        }

        /// <summary>Bought or won, and not used up yet.</summary>
        public bool IsActive(int player, Perk perk)
        {
            return active[player].Contains(perk);
        }

        /// <summary>
        /// The one place where a shot is booked. Call it after every shot and before the verdict is announced,
        /// because the shot may have to be undone.
        /// </summary>
        public ShotEarnings EndShot(TurnResult result, ShotCall call, IReadOnlyList<TrickAward> awards)
        {
            int shooter = result.Shooter;
            bool succeeded = Succeeded(result);
            bool deservesAnother = !succeeded && result.Winner != shooter && !WasMeantToPass(result, call);
            if (deservesAnother && active[shooter].Remove(Perk.SecondChance))
            {
                return new ShotEarnings { UsedSecondChance = true };
            }

            var earnings = new ShotEarnings { TricksCountDouble = IsActive(shooter, Perk.TrickPlay) };
            active[shooter].RemoveWhere(perk => perk != Perk.SecondChance);
            if (!succeeded)
            {
                streaks[shooter] = 0;
                return earnings;
            }

            earnings.Points = Mathf.RoundToInt(WorthOf(awards, earnings.TricksCountDouble) * MultiplierOf(shooter));
            points[shooter] += earnings.Points;
            streaks[shooter]++;
            if (!IsFree) earnings.FreePerk = RewardAt(streaks[shooter]);
            if (earnings.FreePerk.HasValue) active[shooter].Add(earnings.FreePerk.Value);
            return earnings;
        }

        private static int WorthOf(IReadOnlyList<TrickAward> awards, bool tricksCountDouble)
        {
            int tricks = 0;
            foreach (TrickAward award in awards) tricks += award.Points;
            return PointsPerShot + (tricksCountDouble ? 2 * tricks : tricks);
        }

        private static bool Succeeded(TurnResult result)
        {
            // The last ball of a rack doesn't keep the turn: in pool it wins, in snooker it only has to score.
            // In snooker a foul can win the frame too, for a player who is far enough ahead, but it earns nothing.
            bool isLegal = result.Foul == Foul.None;
            return isLegal && (result.TurnContinues || result.Winner == result.Shooter || result.Points > 0);
        }

        /// <summary>A legal shot that was not supposed to keep the turn. Nobody wants to repeat that.</summary>
        private static bool WasMeantToPass(TurnResult result, ShotCall call)
        {
            return result.Foul == Foul.None && (call.Safety || result.WasPushOut || result.WasBreak);
        }
    }
}
