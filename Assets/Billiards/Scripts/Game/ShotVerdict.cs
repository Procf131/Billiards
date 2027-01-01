using System.Collections.Generic;
using Billiards.Core;
using Billiards.Progress;

namespace Billiards.Game
{
    /// <summary>Everything that follows from one finished shot.</summary>
    internal struct ShotVerdict
    {
        public TurnResult Result;

        /// <summary>Empty without trick points.</summary>
        public IReadOnlyList<TrickAward> Awards;
        public ShotEarnings Earnings;

        /// <summary>A second chance was used: the shot never happened and the same player shoots again.</summary>
        public bool IsUndone => Earnings.UsedSecondChance;
    }
}
