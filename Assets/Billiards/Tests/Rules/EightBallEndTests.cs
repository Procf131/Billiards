using System;
using Billiards.Core;
using Billiards.Rules;
using NUnit.Framework;
using static Billiards.Tests.Rules.Shots;

namespace Billiards.Tests.Rules
{
    /// <summary>What happens around the eight ball. Shots are called unless a test says otherwise.</summary>
    public class EightBallEndTests
    {
        [TestCase(Eight, true)]
        [TestCase(9, false)]
        public void OnlyTheEightMayBeHitFirstOnceTheGroupIsCleared(int ballId, bool legal)
        {
            Assert.That(ShooterOnEight().IsLegalFirstContact(ballId), Is.EqualTo(legal));
        }

        [TestCase(0)]
        [TestCase(1)]
        public void MakingItAsCalledWins(int shooter)
        {
            EightBallRules rules = ShooterOnEight(shooter);

            TurnResult result = rules.Resolve(Pot(Eight));

            Assert.That(result.Foul, Is.EqualTo(Foul.None));
            Assert.That(result.TurnContinues, Is.False);
            AssertRackOver(rules, result, shooter, RackEnd.EightBallPotted);
        }

        [Test]
        public void AnyPocketWinsWithoutCalledShots()
        {
            EightBallRules rules = EightBallRacks.ShooterOnEight(calls: CallRule.Off);

            TurnResult result = rules.Resolve(Hit(Eight).AndDrop(Eight));

            AssertRackOver(rules, result, winner: 0, RackEnd.EightBallPotted);
        }

        [Test]
        public void DroppingItInAnotherPocketLoses()
        {
            EightBallRules rules = ShooterOnEight();

            TurnResult result = rules.Resolve(Hit(Eight).Calling(Eight, OtherPocket).AndDrop(Eight));

            Assert.That(result.Foul, Is.EqualTo(Foul.None));
            AssertRackOver(rules, result, winner: 1, RackEnd.EightBallWrongPocket);
        }

        [Test]
        public void DroppingItWithoutCallingLoses()
        {
            EightBallRules rules = ShooterOnEight();

            TurnResult result = rules.Resolve(Hit(Eight).AndDrop(Eight));

            AssertRackOver(rules, result, winner: 1, RackEnd.EightBallWrongPocket);
        }

        [Test]
        public void DroppingItNextToACalledOpponentBallLoses()
        {
            EightBallRules rules = ShooterOnEight();

            TurnResult result = rules.Resolve(Hit(Eight).Calling(9, UsualPocket).AndDrop(9, Eight));

            AssertRackOver(rules, result, winner: 1, RackEnd.EightBallWrongPocket);
        }

        [Test]
        public void DroppingItOnASafetyLoses()
        {
            EightBallRules rules = ShooterOnEight();

            TurnResult result = rules.Resolve(Pot(Eight).AsSafety());

            AssertRackOver(rules, result, winner: 1, RackEnd.EightBallWrongPocket);
        }

        [TestCase(0)]
        [TestCase(1)]
        public void DroppingItBeforeClearingTheGroupLoses(int shooter)
        {
            EightBallRules rules = EightBallRacks.ShooterOnSolids(shooter, calls: CallRule.EveryShot);

            TurnResult result = rules.Resolve(Hit(2).Calling(Eight, UsualPocket).AndDrop(Eight));

            AssertRackOver(rules, result, 1 - shooter, RackEnd.EightBallTooEarly);
        }

        [Test]
        public void DroppingItOnAnOpenTableLoses()
        {
            EightBallRules rules = EightBallRacks.OpenTable(calls: CallRule.EveryShot);

            TurnResult result = rules.Resolve(Pot(3).AndDrop(Eight));

            Assert.That(result.GroupsJustAssigned, Is.False);
            AssertRackOver(rules, result, winner: 1, RackEnd.EightBallTooEarly);
        }

        [TestCase(CallRule.EveryShot)]
        [TestCase(CallRule.EightOnly)]
        [TestCase(CallRule.Off)]
        public void ClaimingAClearedGroupOnAnOpenTableWins(CallRule calls)
        {
            EightBallRules rules = EightBallRacks.OpenTableWithoutSolids(calls);

            AssertRackOver(rules, rules.Resolve(Pot(Eight)), winner: 0, RackEnd.EightBallPotted);
        }

        [Test]
        public void ClaimingAClearedGroupStillNeedsTheCalledPocket()
        {
            EightBallRules rules = EightBallRacks.OpenTableWithoutSolids(calls: CallRule.EveryShot);

            TurnResult result = rules.Resolve(Hit(Eight).Calling(Eight, OtherPocket).AndDrop(Eight));

            AssertRackOver(rules, result, winner: 1, RackEnd.EightBallWrongPocket);
        }

        [Test]
        public void ClaimingAClearedGroupWithAScratchLoses()
        {
            EightBallRules rules = EightBallRacks.OpenTableWithoutSolids(calls: CallRule.EveryShot);

            AssertRackOver(rules, rules.Resolve(Pot(Eight).AndDrop(Cue)), winner: 1, RackEnd.FoulOnEightBall);
        }

        [Test]
        public void ClearedGroupIsNotClaimedByHittingTheOtherGroupFirst()
        {
            EightBallRules rules = EightBallRacks.OpenTableWithoutSolids(calls: CallRule.EveryShot);

            TurnResult result = rules.Resolve(Hit(9).Calling(Eight, UsualPocket).AndDrop(Eight));

            AssertRackOver(rules, result, winner: 1, RackEnd.EightBallTooEarly);
        }

        [Test]
        public void ClearingTheGroupAndDroppingTheEightInOneShotLoses()
        {
            EightBallRules rules = EightBallRacks.ShooterOnLastSolid(calls: CallRule.EveryShot);

            TurnResult result = rules.Resolve(Pot(7).AndDrop(Eight));

            AssertRackOver(rules, result, winner: 1, RackEnd.EightBallTooEarly);
        }

        [Test]
        public void TooEarlyOutranksAScratch()
        {
            EightBallRules rules = EightBallRacks.ShooterOnSolids(calls: CallRule.EveryShot);

            TurnResult result = rules.Resolve(Hit(2).AndDrop(Eight, Cue));

            Assert.That(result.Foul, Is.EqualTo(Foul.Scratch));
            AssertRackOver(rules, result, winner: 1, RackEnd.EightBallTooEarly);
        }

        [Test]
        public void DroppingItWithAScratchLoses()
        {
            EightBallRules rules = ShooterOnEight();

            TurnResult result = rules.Resolve(Pot(Eight).AndDrop(Cue));

            Assert.That(result.Foul, Is.EqualTo(Foul.Scratch));
            Assert.That(rules.Snapshot.IsPocketed(Cue), Is.False);
            AssertRackOver(rules, result, winner: 1, RackEnd.FoulOnEightBall);
        }

        [Test]
        public void DroppingItAfterHittingTheWrongBallFirstLoses()
        {
            EightBallRules rules = ShooterOnEight();

            TurnResult result = rules.Resolve(Hit(9).Calling(Eight, UsualPocket).AndDrop(Eight));

            Assert.That(result.Foul, Is.EqualTo(Foul.WrongBallFirst));
            AssertRackOver(rules, result, winner: 1, RackEnd.FoulOnEightBall);
        }

        [Test]
        public void MissingItOnlyPassesTheTurn()
        {
            EightBallRules rules = ShooterOnEight();

            TurnResult result = rules.Resolve(Hit(Eight).Calling(Eight, UsualPocket));

            Assert.That(result.Foul, Is.EqualTo(Foul.None));
            Assert.That(result.End, Is.EqualTo(RackEnd.None));
            Assert.That(rules.Snapshot.Phase, Is.EqualTo(MatchPhase.GroupsAssigned));
            Assert.That(rules.Snapshot.CurrentPlayer, Is.EqualTo(1));
        }

        [Test]
        public void ScratchWithoutDroppingItIsAnOrdinaryFoul()
        {
            EightBallRules rules = ShooterOnEight();

            TurnResult result = rules.Resolve(Hit(Eight).AndDrop(Cue));

            Assert.That(result.Foul, Is.EqualTo(Foul.Scratch));
            Assert.That(result.End, Is.EqualTo(RackEnd.None));
            Assert.That(rules.Snapshot.BallInHand, Is.EqualTo(BallInHand.Anywhere));
        }

        [Test]
        public void WinningWithBallInHandLeavesNoBallInHandBehind()
        {
            EightBallRules rules = ShooterOnEight();
            rules.Resolve(Hit(Eight));
            rules.Resolve(HitNothing());
            Assert.That(rules.Snapshot.BallInHand, Is.EqualTo(BallInHand.Anywhere));

            AssertRackOver(rules, rules.Resolve(Pot(Eight)), winner: 0, RackEnd.EightBallPotted);
        }

        [Test]
        public void NothingCanBePlayedAfterTheRackIsOver()
        {
            EightBallRules rules = ShooterOnEight();
            rules.Resolve(Pot(Eight));

            Assert.That(rules.IsLegalFirstContact(9), Is.False);
            Assert.Throws<InvalidOperationException>(() => rules.Resolve(Hit(9)));
        }

        private static EightBallRules ShooterOnEight(int shooter = 0)
        {
            return EightBallRacks.ShooterOnEight(shooter, calls: CallRule.EveryShot);
        }

        private static void AssertRackOver(EightBallRules rules, TurnResult result, int winner, RackEnd end)
        {
            Assert.That(result.Winner, Is.EqualTo(winner));
            Assert.That(result.End, Is.EqualTo(end));
            Assert.That(result.Respots, Is.Empty);
            Assert.That(rules.Snapshot.Winner, Is.EqualTo(winner));
            Assert.That(rules.Snapshot.End, Is.EqualTo(end));
            Assert.That(rules.Snapshot.Phase, Is.EqualTo(MatchPhase.RackOver));
            Assert.That(rules.Snapshot.BallInHand, Is.EqualTo(BallInHand.None));
            Assert.That(rules.Snapshot.IsPocketed(Eight), Is.True);
        }
    }
}
