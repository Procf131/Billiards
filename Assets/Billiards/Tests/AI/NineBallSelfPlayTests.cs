using Billiards.AI;
using Billiards.Core;
using NUnit.Framework;

namespace Billiards.Tests.AI
{
    /// <summary>One fixture per game, so that they can run at the same time.</summary>
    public class NineBallSelfPlayTests
    {
        [Test]
        public void ComputerFinishesEveryRackAgainstItself()
        {
            new SelfPlay(GameMode.NineBall, ComputerDifficulty.Default).PlayRacks(0, 5);
        }
    }
}
