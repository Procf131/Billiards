using Billiards.Core;
using Billiards.Rules;
using NUnit.Framework;
using static Billiards.Tests.Rules.Shots;

namespace Billiards.Tests.Rules
{
    /// <summary>Which shots need a called pocket, and what a call without a ball means.</summary>
    public class EightBallCallRuleTests
    {
        private const int NoBall = -1;
        private const int NoPocket = -1;

        [TestCase(CallRule.Off, false, false)]
        [TestCase(CallRule.EightOnly, false, true)]
        [TestCase(CallRule.EveryShot, true, true)]
        public void PocketMustBeCalledForTheShotsTheRuleNames(CallRule calls, bool forGroupBalls, bool forTheEight)
        {
            Assert.That(new EightBallRules(0, calls).Snapshot.MustCallPocket, Is.False, "never on the break");
            Assert.That(EightBallRacks.OpenTable(calls: calls).Snapshot.MustCallPocket, Is.EqualTo(forGroupBalls));
            Assert.That(EightBallRacks.ShooterOnSolids(calls: calls).Snapshot.MustCallPocket, Is.EqualTo(forGroupBalls));
            Assert.That(EightBallRacks.ShooterOnEight(calls: calls).Snapshot.MustCallPocket, Is.EqualTo(forTheEight));
        }

        [Test]
        public void NothingHasToBeCalledAfterTheRack()
        {
            EightBallRules rules = EightBallRacks.ShooterOnEight(calls: CallRule.EveryShot);
            rules.Resolve(Pot(Eight));

            Assert.That(rules.Snapshot.MustCallPocket, Is.False);
        }

        [Test]
        public void MustCallPocketFollowsThePlayerWhoIsOnTheEight()
        {
            EightBallRules rules = EightBallRacks.ShooterOnEight(calls: CallRule.EightOnly);

            rules.Resolve(Hit(Eight));

            Assert.That(rules.Snapshot.MustCallPocket, Is.False, "the opponent still has stripes to pot");
        }

        [Test]
        public void EightOnlyLetsUncalledGroupBallsCount()
        {
            EightBallRules rules = EightBallRacks.OpenTable(calls: CallRule.EightOnly);

            TurnResult result = rules.Resolve(Hit(3).AndDrop(3));

            Assert.That(result.TurnContinues, Is.True);
            Assert.That(result.GroupsJustAssigned, Is.True);
            Assert.That(result.MissedCall, Is.False);
        }

        [Test]
        public void EightOnlyWinsWithTheEightInTheCalledPocket()
        {
            AssertEnd(CallRule.EightOnly, Hit(Eight).Calling(NoBall, UsualPocket), RackEnd.EightBallPotted, winner: 0);
        }

        [Test]
        public void EightOnlyLosesWithTheEightInAnotherPocketOrUncalled()
        {
            AssertEnd(CallRule.EightOnly, Hit(Eight).Calling(NoBall, OtherPocket), RackEnd.EightBallWrongPocket, winner: 1);
            AssertEnd(CallRule.EightOnly, Hit(Eight), RackEnd.EightBallWrongPocket, winner: 1);
        }

        [Test]
        public void CallingJustThePocketIsEnoughForAnyOwnBall()
        {
            EightBallRules rules = EightBallRacks.ShooterOnSolids(calls: CallRule.EveryShot);

            Assert.That(rules.Resolve(Hit(2).Calling(NoBall, UsualPocket).AndDrop(3)).TurnContinues, Is.True);
        }

        [Test]
        public void CallingJustThePocketWorksForTheEightToo()
        {
            AssertEnd(CallRule.EveryShot, Hit(Eight).Calling(NoBall, UsualPocket), RackEnd.EightBallPotted, winner: 0);
        }

        [Test]
        public void OwnBallInAnotherPocketThanTheCalledOneIsAMissedCall()
        {
            AssertMissedCall(Hit(2).Calling(NoBall, OtherPocket).AndDrop(2));
        }

        [Test]
        public void OwnBallWithoutAnyCallIsAMissedCall()
        {
            AssertMissedCall(Hit(2).Calling(NoBall, NoPocket).AndDrop(2));
        }

        [Test]
        public void OpponentBallInTheCalledPocketDoesNotKeepTheTurn()
        {
            EightBallRules rules = EightBallRacks.ShooterOnSolids(calls: CallRule.EveryShot);

            TurnResult result = rules.Resolve(Hit(2).Calling(NoBall, UsualPocket).AndDrop(9));

            Assert.That(result.TurnContinues, Is.False);
            Assert.That(result.MissedCall, Is.False, "no own ball dropped");
        }

        [Test]
        public void OnAnOpenTableTheFirstBallInTheCalledPocketDecidesTheGroups()
        {
            EightBallRules rules = EightBallRacks.OpenTable(calls: CallRule.EveryShot);
            ShotReport shot = Hit(3).Calling(NoBall, OtherPocket).AndDrop(3);
            shot.Pocketed.Add(10);
            shot.PocketedIn.Add(OtherPocket);

            rules.Resolve(shot);

            Assert.That(rules.Snapshot.Player0Group, Is.EqualTo(BallGroup.Stripes));
        }

        private static void AssertMissedCall(ShotReport shot)
        {
            TurnResult result = EightBallRacks.ShooterOnSolids(calls: CallRule.EveryShot).Resolve(shot);

            Assert.That(result.MissedCall, Is.True);
            Assert.That(result.TurnContinues, Is.False);
            Assert.That(result.Foul, Is.EqualTo(Foul.None));
        }

        private static void AssertEnd(CallRule calls, ShotReport shot, RackEnd end, int winner)
        {
            TurnResult result = EightBallRacks.ShooterOnEight(calls: calls).Resolve(shot.AndDrop(Eight));

            Assert.That(result.End, Is.EqualTo(end));
            Assert.That(result.Winner, Is.EqualTo(winner));
        }
    }
}
