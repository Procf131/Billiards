using Billiards.AI;
using Billiards.Core;
using NUnit.Framework;

namespace Billiards.Tests.AI
{
    /// <summary>One fixture per game, so that they can run at the same time.</summary>
    public class SnookerSelfPlayTests
    {
        [Test]
        public void ComputerFinishesAFrameAgainstItself()
        {
            new SelfPlay(GameMode.Snooker, ComputerDifficulty.Snooker, false, 400).PlayRacks(0, 1);
        }
    }
}
