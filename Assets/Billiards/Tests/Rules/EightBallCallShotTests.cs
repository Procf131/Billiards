using Billiards.Core;
using Billiards.Rules;
using NUnit.Framework;
using static Billiards.Tests.Rules.Shots;

namespace Billiards.Tests.Rules
{
    public class EightBallCallShotTests
    {
        private EightBallRules rules;

        [SetUp]
        public void PlayerZeroShootsSolids()
        {
            rules = EightBallRacks.ShooterOnSolids(calls: CallRule.EveryShot);
        }

        [Test]
        public void CalledBallInTheCalledPocketKeepsTheTurn()
        {
            TurnResult result = rules.Resolve(Hit(2).Calling(3, UsualPocket).AndDrop(3));

            Assert.That(result.TurnContinues, Is.True);
            Assert.That(result.MissedCall, Is.False);
            Assert.That(rules.Snapshot.CurrentPlayer, Is.EqualTo(0));
        }

        [Test]
        public void WithoutCallingAnyOwnBallCounts_AlsoIfThatChangesDuringTheRack()
        {
            Assert.That(rules.Snapshot.MustCallPocket, Is.True);
            rules.ChangeCalls(CallRule.Off);
            Assert.That(rules.Snapshot.MustCallPocket, Is.False);
            Assert.That(rules.Resolve(Hit(2).AndDrop(3)).TurnContinues, Is.True);
        }

        [Test]
        public void CalledBallInAnotherPocketIsAMissedCall()
        {
            AssertMissedCall(rules.Resolve(Hit(2).Calling(2, OtherPocket).AndDrop(2)));

            Assert.That(rules.Snapshot.IsPocketed(2), Is.True, "the ball stays down");
        }

        [Test]
        public void AnotherOwnBallIsAMissedCall()
        {
            AssertMissedCall(rules.Resolve(Hit(2).Calling(3, UsualPocket).AndDrop(2)));
        }

        [Test]
        public void DroppingAnOwnBallWithoutCallingIsAMissedCall()
        {
            AssertMissedCall(rules.Resolve(Hit(2).AndDrop(2)));
        }

        [Test]
        public void ExtraBallsNextToTheCalledOneStayDownAndKeepTheTurn()
        {
            TurnResult result = rules.Resolve(Hit(2).Calling(2, UsualPocket).AndDrop(9, 3, 2));

            Assert.That(result.TurnContinues, Is.True);
            Assert.That(rules.Snapshot.IsPocketed(3), Is.True);
            Assert.That(rules.Snapshot.IsPocketed(9), Is.True);
        }

        [Test]
        public void CallingAnOpponentBallDoesNotKeepTheTurn()
        {
            TurnResult result = rules.Resolve(Hit(2).Calling(9, UsualPocket).AndDrop(9));

            Assert.That(result.Foul, Is.EqualTo(Foul.None));
            Assert.That(result.TurnContinues, Is.False);
            Assert.That(result.MissedCall, Is.False, "no own ball dropped");
        }

        [Test]
        public void MissingEverythingIsNotAMissedCall()
        {
            Assert.That(rules.Resolve(Hit(2).Calling(2, UsualPocket)).MissedCall, Is.False);
        }

        [Test]
        public void AFoulIsNeverAMissedCall()
        {
            TurnResult result = rules.Resolve(Hit(2).Calling(3, UsualPocket).AndDrop(2, Cue));

            Assert.That(result.Foul, Is.EqualTo(Foul.Scratch));
            Assert.That(result.MissedCall, Is.False);
        }

        [Test]
        public void SafetyPassesTheTurnEvenWhenTheCalledBallDrops()
        {
            TurnResult result = rules.Resolve(Pot(2).AsSafety());

            Assert.That(result.Foul, Is.EqualTo(Foul.None));
            Assert.That(result.TurnContinues, Is.False);
            Assert.That(result.MissedCall, Is.False);
            Assert.That(rules.Snapshot.IsPocketed(2), Is.True);
            Assert.That(rules.Snapshot.CurrentPlayer, Is.EqualTo(1));
            Assert.That(rules.Snapshot.BallInHand, Is.EqualTo(BallInHand.None));
        }

        [Test]
        public void OnAnOpenTableTheCalledBallDecidesGroupsNotTheFirstOneDown()
        {
            rules = EightBallRacks.OpenTable(calls: CallRule.EveryShot);

            TurnResult result = rules.Resolve(Hit(3).Calling(10, UsualPocket).AndDrop(3, 10));

            Assert.That(result.GroupsJustAssigned, Is.True);
            Assert.That(result.TurnContinues, Is.True);
            Assert.That(rules.Snapshot.Player0Group, Is.EqualTo(BallGroup.Stripes));
            Assert.That(rules.Snapshot.Player1Group, Is.EqualTo(BallGroup.Solids));
        }

        [TestCase(3)]
        [TestCase(10)]
        public void OnAnOpenTableAnUncalledBallIsAMissedCallAndGroupsStayOpen(int droppedBall)
        {
            rules = EightBallRacks.OpenTable(calls: CallRule.EveryShot);

            AssertMissedCall(rules.Resolve(Hit(3).Calling(4, UsualPocket).AndDrop(droppedBall)));

            Assert.That(rules.Snapshot.Phase, Is.EqualTo(MatchPhase.OpenTable));
        }

        [Test]
        public void OnAnOpenTableASafetyLeavesGroupsOpen()
        {
            rules = EightBallRacks.OpenTable(calls: CallRule.EveryShot);

            TurnResult result = rules.Resolve(Pot(3).AsSafety());

            Assert.That(result.GroupsJustAssigned, Is.False);
            Assert.That(result.TurnContinues, Is.False);
            Assert.That(rules.Snapshot.Phase, Is.EqualTo(MatchPhase.OpenTable));
        }

        [Test]
        public void WithoutCalledShotsEveryCallIsIgnored()
        {
            rules = EightBallRacks.ShooterOnSolids(calls: CallRule.Off);

            TurnResult result = rules.Resolve(Hit(2).Calling(3, OtherPocket).AsSafety().AndDrop(2));

            Assert.That(result.TurnContinues, Is.True);
            Assert.That(result.MissedCall, Is.False);
        }

        private void AssertMissedCall(TurnResult result)
        {
            Assert.That(result.MissedCall, Is.True);
            Assert.That(result.Foul, Is.EqualTo(Foul.None));
            Assert.That(result.TurnContinues, Is.False);
            Assert.That(result.GroupsJustAssigned, Is.False);
            Assert.That(rules.Snapshot.CurrentPlayer, Is.EqualTo(1));
            Assert.That(rules.Snapshot.BallInHand, Is.EqualTo(BallInHand.None));
        }
    }
}
