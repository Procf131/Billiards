using System;
using System.Linq;
using Billiards.Core;
using Billiards.Rules;
using NUnit.Framework;
using static Billiards.Tests.Rules.Shots;

namespace Billiards.Tests.Rules
{
    public class NineBallTests
    {
        private NineBallRules rules;

        [SetUp]
        public void PlayerZeroBreaks()
        {
            rules = new NineBallRules(0);
        }

        [Test]
        public void RackStartsWithNineBallsBehindTheHeadString()
        {
            MatchSnapshot start = rules.Snapshot;

            Assert.That(start.Mode, Is.EqualTo(GameMode.NineBall));
            Assert.That(start.Phase, Is.EqualTo(MatchPhase.Break));
            Assert.That(start.BallInHand, Is.EqualTo(BallInHand.BehindHeadString));
            Assert.That(start.Winner, Is.EqualTo(-1));
            for (int id = 0; id < BallSet.Count; id++)
            {
                Assert.That(start.IsPocketed(id), Is.EqualTo(id > Nine), "ball " + id);
            }
        }

        [Test]
        public void OnlyTheLowestBallMayBeHitFirst()
        {
            Assert.That(rules.IsLegalFirstContact(1), Is.True);
            Assert.That(rules.IsLegalFirstContact(2), Is.False);

            rules.Resolve(BreakSending(4).AndDrop(1, 2));

            Assert.That(rules.IsLegalFirstContact(3), Is.True);
            Assert.That(rules.IsLegalFirstContact(Nine), Is.False);
        }

        [Test]
        public void FourBallsToCushionIsALegalBreakAndPassesTheTurn()
        {
            TurnResult result = rules.Resolve(BreakSending(4));

            Assert.That(result.Foul, Is.EqualTo(Foul.None));
            Assert.That(rules.Snapshot.Phase, Is.EqualTo(MatchPhase.Rotation));
            AssertNext(player: 1, BallInHand.None);
        }

        [Test]
        public void DroppingABallOnTheBreakKeepsTheTurn()
        {
            Assert.That(rules.Resolve(BreakSending(1).AndDrop(5)).TurnContinues, Is.True);
            AssertNext(player: 0, BallInHand.None);
        }

        [Test]
        public void WeakBreakIsAFoulWithBallInHandAndNoChoices()
        {
            AssertBreakFoul(BreakSending(3), Foul.IllegalBreak);
        }

        [Test]
        public void BreakMustHitTheOneFirst()
        {
            AssertBreakFoul(Hit(2).AndDrop(5), Foul.IllegalBreak);
        }

        [Test]
        public void ScratchOnTheBreakGivesBallInHandAnywhere()
        {
            AssertBreakFoul(BreakSending(4).AndDrop(Cue), Foul.Scratch);
        }

        [Test]
        public void NineOnTheBreakWins()
        {
            AssertRackOver(rules.Resolve(BreakSending(4).AndDrop(Nine)), winner: 0, RackEnd.NineBallPotted);
        }

        [TestCase(0, 3, false)]
        [TestCase(0, 2, true)]
        [TestCase(1, 2, false)]
        [TestCase(1, 1, true)]
        [TestCase(3, 0, false)]
        public void BreakIsWeakUnlessThreeBallsDropOrCrossTheHeadString(int dropped, int crossed, bool weak)
        {
            int[] droppedBalls = new[] { 5, 6, 7 }.Take(dropped).ToArray();

            TurnResult result = rules.Resolve(
                BreakSending(4).AndDrop(droppedBalls).WithBallsPastHeadString(crossed));

            Assert.That(result.WasWeakBreak, Is.EqualTo(weak));
            Assert.That(result.Foul, Is.EqualTo(Foul.None));
        }

        [Test]
        public void WeakBreakPassesTheTurnEvenWithADropAndTheOpponentChooses()
        {
            TurnResult result = rules.Resolve(WeakBreak().AndDrop(5));

            Assert.That(result.TurnContinues, Is.False);
            Assert.That(rules.Snapshot.IsPocketed(5), Is.True);
            Assert.That(rules.Snapshot.Choices, Is.EqualTo(new[] { TurnChoice.PlayOn, TurnChoice.PassBack }));
            Assert.That(rules.Snapshot.PushOutAvailable, Is.False);
            AssertNext(player: 1, BallInHand.None);
        }

        [TestCase(TurnChoice.PlayOn, 1, false)]
        [TestCase(TurnChoice.PassBack, 0, true)]
        public void AfterAWeakBreakOnlyTheBreakerMayPushOut(TurnChoice choice, int nextShooter, bool pushOut)
        {
            rules.Resolve(WeakBreak());

            Assert.That(rules.Choose(choice), Is.False, "never a new rack");
            Assert.That(rules.Snapshot.PushOutAvailable, Is.EqualTo(pushOut));
            AssertNext(nextShooter, BallInHand.None);
        }

        [Test]
        public void NineOnAWeakBreakIsRespotted()
        {
            AssertNineRespotted(rules.Resolve(WeakBreak().AndDrop(Nine)));
        }

        [Test]
        public void ScratchOnAWeakBreakIsJustAFoul()
        {
            AssertBreakFoul(WeakBreak().AndDrop(Cue), Foul.Scratch);
        }

        [Test]
        public void NineOnTheBreakWithAScratchIsRespotted()
        {
            AssertNineRespotted(rules.Resolve(BreakSending(4).AndDrop(Nine, Cue)));
            AssertNext(player: 1, BallInHand.Anywhere);
        }

        [Test]
        public void AnyLegallyDroppedBallKeepsTheTurn()
        {
            LegalBreakThenPlayer1Shoots();

            Assert.That(rules.Resolve(Hit(1).AndDrop(6)).TurnContinues, Is.True);
            AssertNext(player: 1, BallInHand.None);
        }

        [Test]
        public void LegalShotWithoutADropPassesTheTurn()
        {
            LegalBreakThenPlayer1Shoots();

            Assert.That(rules.Resolve(Hit(1)).Foul, Is.EqualTo(Foul.None));
            AssertNext(player: 0, BallInHand.None);
        }

        [Test]
        public void EveryFoulGivesBallInHandAnywhere()
        {
            AssertFoulAfterBreak(HitNothing(), Foul.NoContact);
            AssertFoulAfterBreak(Hit(2), Foul.WrongBallFirst);
            AssertFoulAfterBreak(Hit(1).WithoutCushion(), Foul.NoCushionAfterContact);
            AssertFoulAfterBreak(Hit(1).AndDrop(Cue), Foul.Scratch);
        }

        [Test]
        public void NineOffTheLowestBallWins()
        {
            LegalBreakThenPlayer1Shoots();

            AssertRackOver(rules.Resolve(Hit(1).AndDrop(Nine)), winner: 1, RackEnd.NineBallPotted);
            Assert.Throws<InvalidOperationException>(() => rules.Resolve(Hit(1)));
            Assert.That(rules.IsLegalFirstContact(1), Is.False);
        }

        [Test]
        public void NineOnAFoulIsRespottedWhileOtherBallsStayDown()
        {
            LegalBreakThenPlayer1Shoots();

            AssertNineRespotted(rules.Resolve(Hit(2).AndDrop(4, Nine)));
            Assert.That(rules.Snapshot.IsPocketed(4), Is.True);
        }

        [Test]
        public void SafetyIsIgnored()
        {
            LegalBreakThenPlayer1Shoots();

            Assert.That(rules.Resolve(Hit(1).AsSafety().AndDrop(1)).TurnContinues, Is.True);
        }

        [Test]
        public void ThirdFoulInARowLoses()
        {
            LegalBreakThenPlayer1Shoots();

            rules.Resolve(HitNothing());
            rules.Resolve(Hit(1));
            rules.Resolve(HitNothing());
            Assert.That(rules.Snapshot.FoulsOf(1), Is.EqualTo(2));
            Assert.That(rules.Snapshot.FoulsOf(0), Is.EqualTo(0));

            rules.Resolve(Hit(1));
            AssertRackOver(rules.Resolve(HitNothing()), winner: 0, RackEnd.ThreeFouls);
        }

        [Test]
        public void OwnLegalShotResetsTheFoulCount()
        {
            LegalBreakThenPlayer1Shoots();

            rules.Resolve(HitNothing());
            rules.Resolve(Hit(1));
            rules.Resolve(HitNothing());
            rules.Resolve(Hit(1));
            rules.Resolve(Hit(1));
            Assert.That(rules.Snapshot.FoulsOf(1), Is.EqualTo(0));

            rules.Resolve(Hit(1));
            Assert.That(rules.Resolve(HitNothing()).End, Is.EqualTo(RackEnd.None));
            Assert.That(rules.Snapshot.FoulsOf(1), Is.EqualTo(1));
        }

        [Test]
        public void FoulOnTheBreakCountsTowardsThree()
        {
            rules.Resolve(BreakSending(3));

            Assert.That(rules.Snapshot.FoulsOf(0), Is.EqualTo(1));
        }

        private void LegalBreakThenPlayer1Shoots()
        {
            rules.Resolve(BreakSending(4));
        }

        private static ShotReport WeakBreak()
        {
            return BreakSending(4).WithBallsPastHeadString(0);
        }

        private void AssertBreakFoul(ShotReport shot, Foul expected)
        {
            TurnResult result = rules.Resolve(shot);

            Assert.That(result.Foul, Is.EqualTo(expected));
            Assert.That(result.WasWeakBreak, Is.False);
            Assert.That(rules.Snapshot.HasChoices, Is.False);
            Assert.That(rules.Snapshot.PushOutAvailable, Is.False);
            AssertNext(player: 1, BallInHand.Anywhere);
        }

        private void AssertFoulAfterBreak(ShotReport shot, Foul expected)
        {
            rules = new NineBallRules(0);
            LegalBreakThenPlayer1Shoots();

            TurnResult result = rules.Resolve(shot);

            Assert.That(result.Foul, Is.EqualTo(expected));
            Assert.That(result.TurnContinues, Is.False);
            AssertNext(player: 0, BallInHand.Anywhere);
        }

        private void AssertNext(int player, BallInHand ballInHand)
        {
            Assert.That(rules.Snapshot.CurrentPlayer, Is.EqualTo(player));
            Assert.That(rules.Snapshot.BallInHand, Is.EqualTo(ballInHand));
        }

        private void AssertNineRespotted(TurnResult result)
        {
            Assert.That(result.Respots, Is.EqualTo(new[] { Nine }));
            Assert.That(result.End, Is.EqualTo(RackEnd.None));
            Assert.That(rules.Snapshot.IsPocketed(Nine), Is.False);
        }

        private void AssertRackOver(TurnResult result, int winner, RackEnd end)
        {
            Assert.That(result.Winner, Is.EqualTo(winner));
            Assert.That(result.End, Is.EqualTo(end));
            Assert.That(result.TurnContinues, Is.False);
            Assert.That(rules.Snapshot.Winner, Is.EqualTo(winner));
            Assert.That(rules.Snapshot.End, Is.EqualTo(end));
            Assert.That(rules.Snapshot.Phase, Is.EqualTo(MatchPhase.RackOver));
            Assert.That(rules.Snapshot.PushOutAvailable, Is.False);
        }
    }
}
