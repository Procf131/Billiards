using System.Collections.Generic;
using Billiards.Core;

namespace Billiards.Progress
{
    /// <summary>One thing about a shot that earned points, for example "Bank shot".</summary>
    public struct TrickAward
    {
        public string Name;
        public int Points;
    }

    /// <summary>Recognises difficult shots from what happened on the table.</summary>
    public static class TrickScorer
    {
        /// <param name="events">Everything that happened in the shot, in time order.</param>
        /// <param name="strike">The stroke that was played.</param>
        /// <returns>Empty unless the shot was legal and potted something that counts.</returns>
        public static List<TrickAward> Score(IReadOnlyList<SimEvent> events, CueStrike strike, ShotReport report, TurnResult result)
        {
            return new List<TrickAward>();
        }
    }
}
