namespace Billiards.Core
{
    public enum BallGroup
    {
        None,
        Solids,
        Stripes
    }

    /// <summary>Ball numbering used everywhere: 0 = cue ball, 1-7 solids, 8 = eight ball, 9-15 stripes.</summary>
    public static class BallSet
    {
        public const int Count = 16;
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
