using System.Collections.Generic;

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

    /// <summary>Points, streaks and bought help of both players during a match.</summary>
    public sealed class PerkBank
    {
        public int PointsOf(int player) { return 0; }

        /// <summary>Successful shots in a row. Raises the points of the next one.</summary>
        public int StreakOf(int player) { return 0; }

        public static int PriceOf(Perk perk) { return 0; }

        public bool CanBuy(int player, Perk perk) { return false; }

        /// <summary>Returns false if the player can't afford it or already has it.</summary>
        public bool Buy(int player, Perk perk) { return false; }

        /// <summary>Bought and not used up yet.</summary>
        public bool IsActive(int player, Perk perk) { return false; }

        /// <summary>Call after every shot: uses up perks, moves the streak on and books the points. Returns points gained.</summary>
        public int EndShot(int shooter, bool keptTheTurn, IReadOnlyList<TrickAward> awards) { return 0; }
    }
}
