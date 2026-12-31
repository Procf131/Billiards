namespace Billiards.Core
{
    public enum BallGroup
    {
        None,
        Solids,
        Stripes
    }

    /// <summary>
    /// Ball numbering in pool: 0 = cue ball, 1-7 solids, 8 = eight ball, 9-15 stripes. Snooker has its own set,
    /// see <see cref="SnookerSet"/>. The cue ball is 0 everywhere.
    /// </summary>
    public static class BallSet
    {
        /// <summary>Size of every array indexed by ball. Balls the current game doesn't use are never in play.</summary>
        public const int Count = SnookerSet.Count;

        /// <summary>Balls in a pool set, cue ball included.</summary>
        public const int PoolCount = 16;
        public const int Cue = 0;
        public const int Eight = 8;
        public const int Nine = 9;

        public static BallGroup GroupOf(int ballId)
        {
            if (ballId >= 1 && ballId <= 7) return BallGroup.Solids;
            if (ballId >= 9 && ballId <= 15) return BallGroup.Stripes;
            return BallGroup.None;
        }

        public static BallGroup Opposite(BallGroup group)
        {
            switch (group)
            {
                case BallGroup.Solids: return BallGroup.Stripes;
                case BallGroup.Stripes: return BallGroup.Solids;
                default: return BallGroup.None;
            }
        }
    }
}
