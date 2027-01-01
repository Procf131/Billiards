using Billiards.Core;

namespace Billiards.Presentation
{
    /// <summary>Why the shot from here is awkward, in a few words.</summary>
    public static class StanceText
    {
        public const string TipMightSlip = "Far off centre, the tip might slip";

        /// <summary>The most important problem, or an empty string.</summary>
        public static string Describe(StanceProblem problems, int ballInTheWay, GameMode mode)
        {
            if ((problems & StanceProblem.OverBall) != 0) return "Cue raised over " + NameOf(ballInTheWay, mode);
            if ((problems & StanceProblem.LongReach) != 0) return "Out of reach, use the rest";
            if ((problems & StanceProblem.WrongHand) != 0) return "Awkward side for your hand";
            if ((problems & StanceProblem.OverRail) != 0) return "Cue raised over the rail";
            return "";
        }

        private static string NameOf(int ballId, GameMode mode)
        {
            if (ballId <= 0) return "a ball";
            return mode == GameMode.Snooker ? SnookerText.NameOf(ballId) : "the " + ballId;
        }
    }
}
