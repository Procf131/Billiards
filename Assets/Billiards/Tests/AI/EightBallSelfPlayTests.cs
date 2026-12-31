using Billiards.AI;
using Billiards.Core;
using NUnit.Framework;

namespace Billiards.Tests.AI
{
    /// <summary>One fixture per game, so that they can run at the same time.</summary>
    public class EightBallSelfPlayTests
    {
        [Test]
        public void ComputerFinishesEveryRackAgainstItself()
        {
            new SelfPlay(GameMode.EightBall, ComputerDifficulty.Default).PlayRacks(0, 3);
        }
    }
}
