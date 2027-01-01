using Billiards.Core;
using Billiards.Rules;
using NUnit.Framework;

namespace Billiards.Tests.Rules
{
    public class SandboxRulesTests
    {
        [Test]
        public void AScratchIsNoFoulAndTheSamePlayerGoesOn()
        {
            var rules = new SandboxRules();
            var report = new ShotReport();
            report.Pocketed.Add(BallSet.Cue);
            report.PocketedIn.Add(0);

            TurnResult result = rules.Resolve(report);
            Assert.That(result.Foul, Is.EqualTo(Foul.None));
            Assert.That(result.TurnContinues, Is.True);
            Assert.That(rules.Snapshot.CurrentPlayer, Is.Zero);
            Assert.That(rules.Snapshot.BallInHand, Is.EqualTo(BallInHand.Anywhere));
        }

        [Test]
        public void EveryBallMayBeHitFirst()
        {
            for (int id = 1; id < BallSet.PoolCount; id++) Assert.That(new SandboxRules().IsLegalFirstContact(id), Is.True);
        }
    }
}
