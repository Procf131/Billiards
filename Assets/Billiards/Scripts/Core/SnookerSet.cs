using UnityEngine;

namespace Billiards.Core
{
    /// <summary>Ball numbering in snooker: 0 = cue ball, 1-15 reds, 16-21 the colours in ascending value.</summary>
    public static class SnookerSet
    {
        public const int Count = 22;
        public const int Reds = 15;
        public const int Yellow = 16;
        public const int Green = 17;
        public const int Brown = 18;
        public const int Blue = 19;
        public const int Pink = 20;
        public const int Black = 21;

        private const float BlackToTopCushion = 0.324f;

        public static bool IsRed(int ballId)
        {
            return ballId >= 1 && ballId <= Reds;
        }

        public static bool IsColour(int ballId)
        {
            return ballId >= Yellow && ballId <= Black;
        }

        /// <summary>1 for a red, 2 for yellow up to 7 for black, 0 for the cue ball.</summary>
        public static int ValueOf(int ballId)
        {
            if (IsRed(ballId)) return 1;
            return IsColour(ballId) ? ballId - Yellow + 2 : 0;
        }

        /// <summary>Where a colour starts and returns to. Seen from the baulk end, yellow is on the right.</summary>
        public static Vector2 SpotOf(int colour)
        {
            TableSpec table = TableSpec.Snooker;
            switch (colour)
            {
                case Yellow: return new Vector2(table.HeadStringX, -table.DRadius);
                case Green: return new Vector2(table.HeadStringX, table.DRadius);
                case Brown: return new Vector2(table.HeadStringX, 0f);
                case Blue: return Vector2.zero;
                case Pink: return table.FootSpot;
                default: return new Vector2(table.HalfLength - BlackToTopCushion, 0f);
            }
        }
    }
}
