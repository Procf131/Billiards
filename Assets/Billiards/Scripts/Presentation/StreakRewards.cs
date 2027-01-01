using Billiards.Progress;

namespace Billiards.Presentation
{
    /// <summary>Which help comes for free after how many good shots in a row, as the streak meter needs it.</summary>
    public static class StreakRewards
    {
        public const int Longest = 7;

        public static Perk? At(int streak)
        {
            return PerkBank.RewardAt(streak);
        }

        /// <summary>The streak that brings the next reward, or 0 when there is none left.</summary>
        public static int NextAfter(int streak)
        {
            for (int next = streak + 1; next <= Longest; next++)
            {
                if (At(next).HasValue) return next;
            }
            return 0;
        }
    }
}
