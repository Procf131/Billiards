using Billiards.Core;

namespace Billiards.Presentation
{
    /// <summary>Balls in the middle of a sentence: "the 11", "the pink", "a red".</summary>
    public static class BallNames
    {
        public static string Of(int ballId, GameMode mode)
        {
            if (ballId <= 0) return "a ball";
            return mode == GameMode.Snooker ? SnookerText.NameOf(ballId) : "the " + ballId;
        }
    }
}
