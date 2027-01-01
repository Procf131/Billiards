using Billiards.Core;

namespace Billiards.Presentation
{
    /// <summary>Words and sums that only snooker needs.</summary>
    public static class SnookerText
    {
        private const int AllColours = 2 + 3 + 4 + 5 + 6 + 7;
        private const int BestColour = 7;

        /// <summary>The most a player can still score in this frame, fouls aside.</summary>
        public static int PointsLeft(MatchSnapshot match)
        {
            if (match.Phase == MatchPhase.RackOver) return 0;
            if (match.Phase == MatchPhase.Colours) return ColoursOnTable(match);

            // Every red brings a black with it, and a colour that is on right now belongs to a red already gone.
            int points = RedsOnTable(match) * (1 + BestColour) + AllColours;
            return match.BallOn == BallOn.AnyColour ? points + BestColour : points;
        }

        /// <summary>A ball that shows the colour of the ball on, or 0 when there is no single one.</summary>
        public static int BallIdOf(BallOn ballOn)
        {
            if (ballOn == BallOn.Red) return 1;
            return ballOn >= BallOn.Yellow ? SnookerSet.Yellow + (ballOn - BallOn.Yellow) : 0;
        }

        public static string BallOnName(MatchSnapshot match)
        {
            if (match.FreeBall) return "Free ball";
            switch (match.BallOn)
            {
                case BallOn.Red: return "Red";
                case BallOn.AnyColour: return "Any colour";
                case BallOn.Yellow: return "Yellow";
                case BallOn.Green: return "Green";
                case BallOn.Brown: return "Brown";
                case BallOn.Blue: return "Blue";
                case BallOn.Pink: return "Pink";
                case BallOn.Black: return "Black";
                default: return "";
            }
        }

        /// <summary>For the middle of a sentence: "a red", "the pink".</summary>
        public static string NameOf(int ballId)
        {
            switch (ballId)
            {
                case SnookerSet.Yellow: return "the yellow";
                case SnookerSet.Green: return "the green";
                case SnookerSet.Brown: return "the brown";
                case SnookerSet.Blue: return "the blue";
                case SnookerSet.Pink: return "the pink";
                case SnookerSet.Black: return "the black";
                default: return "a red";
            }
        }

        private static int RedsOnTable(MatchSnapshot match)
        {
            int reds = 0;
            for (int id = 1; id <= SnookerSet.Reds; id++)
            {
                if (!match.IsPocketed(id)) reds++;
            }
            return reds;
        }

        private static int ColoursOnTable(MatchSnapshot match)
        {
            int points = 0;
            for (int id = SnookerSet.Yellow; id <= SnookerSet.Black; id++)
            {
                if (!match.IsPocketed(id)) points += SnookerSet.ValueOf(id);
            }
            return points;
        }
    }
}
