using Billiards.Progress;

namespace Billiards.Presentation
{
    /// <summary>Which help comes for free after how many good shots in a row.</summary>
    public static class StreakRewards
    {
        public const int Longest = 7;

        public static Perk? At(int streak)
        {
            switch (streak)
            {
                case 3: return Perk.LongLines;
                case 5: return Perk.MagnetPocket;
                case 7: return Perk.TrickPlay;
                default: return null;
            }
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
