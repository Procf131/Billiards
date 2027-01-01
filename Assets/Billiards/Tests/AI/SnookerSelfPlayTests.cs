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
            // A frame is long, so let it look at fewer shots than in the game.
            ComputerDifficulty hasty = ComputerDifficulty.Snooker;
            hasty.SimulatedCandidates = 4;
            new SelfPlay(GameMode.Snooker, hasty, false, 400).PlayRacks(0, 1);
        }
    }
}
