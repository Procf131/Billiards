using Billiards.Core;
using Billiards.Rules;
using NUnit.Framework;
using static Billiards.Tests.Rules.Shots;

namespace Billiards.Tests.Rules
{
    public class CloneTests
    {
        [Test]
        public void EightBallCloneCanBePlayedOnWithoutTouchingTheOriginal()
        {
            EightBallRules original = EightBallRacks.ShooterOnEight(calls: CallRule.EveryShot);
            IPoolRules clone = original.Clone();

            Assert.That(clone.Resolve(Pot(Eight)).End, Is.EqualTo(RackEnd.EightBallPotted));

            Assert.That(original.Snapshot.Phase, Is.EqualTo(MatchPhase.GroupsAssigned));
            Assert.That(original.Snapshot.IsPocketed(Eight), Is.False);
        }

        [TestCase(CallRule.EveryShot)]
        [TestCase(CallRule.Off)]
        public void EightBallCloneKeepsTheCallShotSetting(CallRule calls)
        {
            IPoolRules clone = EightBallRacks.ShooterOnSolids(calls: calls).Clone();

            Assert.That(clone.Resolve(Hit(2).AndDrop(2)).MissedCall, Is.EqualTo(calls == CallRule.EveryShot));
        }

        [Test]
        public void NineBallCloneCanBePlayedOnWithoutTouchingTheOriginal()
        {
            var original = new NineBallRules(0);
            original.Resolve(BreakSending(4));
            IPoolRules clone = original.Clone();

            clone.Resolve(HitNothing());

            Assert.That(clone.Snapshot.FoulsOf(1), Is.EqualTo(1));
            Assert.That(original.Snapshot.FoulsOf(1), Is.EqualTo(0));
            Assert.That(original.Snapshot.CurrentPlayer, Is.EqualTo(1));
            Assert.That(original.Snapshot.PushOutAvailable, Is.True);
        }

        [Test]
        public void NineBallCloneRemembersThatAWeakBreakAllowsAPushOut()
        {
            var original = new NineBallRules(0);
            original.Resolve(BreakSending(4).WithBallsPastHeadString(0));
            IPoolRules clone = original.Clone();

            clone.Choose(TurnChoice.PassBack);

            Assert.That(clone.Snapshot.PushOutAvailable, Is.True);
        }

        [Test]
        public void EightBallCloneHasItsOwnChoices()
        {
            var original = new EightBallRules(0, calls: CallRule.EveryShot);
            original.Resolve(BreakSending(3));

            AssertChoicesAreIndependent(original);
        }

        [Test]
        public void NineBallCloneHasItsOwnChoices()
        {
            var original = new NineBallRules(0);
            original.Resolve(BreakSending(4));
            original.Resolve(HitNothing().AsPushOut());

            AssertChoicesAreIndependent(original);
        }

        [Test]
        public void SnookerCloneCanBePlayedOnWithoutTouchingTheOriginal()
        {
            SnookerRules original = SnookerFrames.OnTheBlackSevenBehind(breakingPlayer: 1);
            IPoolRules clone = original.Clone();

            clone.Resolve(Pot(SnookerSet.Black));

            Assert.That(clone.Snapshot.CurrentPlayer, Is.EqualTo(0), "the clone still knows who broke off");
            Assert.That(clone.Snapshot.PointsOf(0), Is.EqualTo(18));
            Assert.That(original.Snapshot.PointsOf(0), Is.EqualTo(11));
        }

        [Test]
        public void SnookerCloneHasItsOwnChoices()
        {
            var original = new SnookerRules(0);
            original.Resolve(HitNothing());

            AssertChoicesAreIndependent(original);
        }

        private static void AssertChoicesAreIndependent(IPoolRules original)
        {
            IPoolRules clone = original.Clone();
            Assert.That(clone.Snapshot.Choices, Is.EqualTo(original.Snapshot.Choices));
            Assert.That(clone.Snapshot.Choices, Is.Not.SameAs(original.Snapshot.Choices));

            clone.Choose(TurnChoice.PlayOn);
            Assert.That(original.Snapshot.HasChoices, Is.True);
        }
    }
}
