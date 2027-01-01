using Billiards.Core;

namespace Billiards.Presentation
{
    /// <summary>Why the shot from here is awkward, in a few words.</summary>
    public static class StanceText
    {
        public const string TipMightSlip = "Far off centre, the tip might slip";
        public const string TipWillSlip = "Too far off centre, the tip will slip";

        /// <summary>The most important problem, or an empty string.</summary>
        public static string Describe(StanceProblem problems, int ballInTheWay, GameMode mode)
        {
            if ((problems & StanceProblem.OverBall) != 0) return "Cue raised over " + BallNames.Of(ballInTheWay, mode);
            if ((problems & StanceProblem.OutOfReach) != 0) return "Out of reach: you take the rest";
            if ((problems & StanceProblem.LongReach) != 0) return "Long reach: your hand shakes";
            if ((problems & StanceProblem.WrongHand) != 0) return "Awkward side for your hand";
            if ((problems & StanceProblem.OverRail) != 0) return "Cue raised over the rail";
            return "";
        }

        /// <summary>Before a stroke at something so close that the cue would touch the cue ball twice.</summary>
        /// <param name="closeBall">-1 for a cushion.</param>
        public static string DoubleHitWarning(int closeBall, GameMode mode)
        {
            string obstacle = closeBall < 0 ? "the cushion" : BallNames.Of(closeBall, mode);
            return $"Double hit: too close to {obstacle}. Raise the cue, aim past it or play softly";
        }
    }
}
