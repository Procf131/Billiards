using System.Collections.Generic;
using Billiards.Core;
using Billiards.Progress;

namespace Billiards.Game
{
    /// <summary>Trick points and bought help in one match, seen from the game loop. Without trick points nothing is ever active.</summary>
    internal sealed class PerkDesk
    {
        public PerkDesk(bool hasTrickPoints)
        {
            Bank = hasTrickPoints ? new PerkBank() : null;
        }

        /// <summary>Null when the match is played without trick points.</summary>
        public PerkBank Bank { get; }

        public bool Buy(int player, Perk perk)
        {
            return Bank != null && Bank.Buy(player, perk);
        }

        public bool IsActive(int player, Perk perk)
        {
            return Bank != null && Bank.IsActive(player, perk);
        }

        /// <summary>Scores a finished shot and uses up the help that was bought for it. Returns the points gained.</summary>
        public int EndShot(ShotRunner shot, ShotReport report, TurnResult result, out IReadOnlyList<TrickAward> awards)
        {
            awards = TrickScorer.Score(shot.Events, shot.Strike, report, result);
            return Bank.EndShot(result.Shooter, result.TurnContinues, awards);
        }
    }
}
