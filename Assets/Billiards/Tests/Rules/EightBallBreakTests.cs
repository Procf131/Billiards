using System;
using Billiards.Core;
using Billiards.Rules;
using NUnit.Framework;
using static Billiards.Tests.Rules.Shots;

namespace Billiards.Tests.Rules
{
    public class EightBallBreakTests
    {
        private EightBallRules rules;

        [SetUp]
        public void PlayerZeroBreaks()
        {
            rules = new EightBallRules(0, calls: CallRule.EveryShot);
        }

        [TestCase(0)]
        [TestCase(1)]
        public void ChosenPlayerBreaksFromBehindTheHeadString(int breaker)
        {
            AssertFreshRack(new EightBallRules(breaker, calls: CallRule.EveryShot).Snapshot, breaker);
        }

        [TestCase(1, true)]
        [TestCase(Eight, true)]
        [TestCase(15, true)]
        [TestCase(Cue, false)]
        [TestCase(-1, false)]
        public void AnyObjectBallMayBeHitFirst(int ballId, bool legal)
        {
            Assert.That(rules.IsLegalFirstContact(ballId), Is.EqualTo(legal));
        }

        [Test]
        public void FourBallsToCushionIsLegalAndPassesTheTurn()
        {
            TurnResult result = rules.Resolve(BreakSending(4));

            Assert.That(result.Foul, Is.EqualTo(Foul.None));
            Assert.That(result.TurnContinues, Is.False);
            Assert.That(result.Respots, Is.Empty);
            Assert.That(result.Winner, Is.EqualTo(-1));
            AssertNext(player: 1, BallInHand.None);
            AssertChoices();
        }

        [Test]
        public void DroppingABallIsLegalWithoutFourCushionsAndKeepsTheTurnUncalled()
        {
            TurnResult result = rules.Resolve(BreakSending(1).AndDrop(5));

            Assert.That(result.Foul, Is.EqualTo(Foul.None));
            Assert.That(result.TurnContinues, Is.True);
            Assert.That(result.MissedCall, Is.False);
            Assert.That(rules.Snapshot.IsPocketed(5), Is.True);
            AssertNext(player: 0, BallInHand.None);
        }

        [Test]
        public void DroppedBallsDoNotAssignGroups()
        {
            TurnResult result = rules.Resolve(BreakSending(4).AndDrop(5, 6));

            Assert.That(result.GroupsJustAssigned, Is.False);
            Assert.That(rules.Snapshot.Player0Group, Is.EqualTo(BallGroup.None));
            Assert.That(rules.Snapshot.Player1Group, Is.EqualTo(BallGroup.None));
        }

        [Test]
        public void ScratchGivesTheOpponentTheCueBallBehindTheHeadString()
        {
            TurnResult result = rules.Resolve(BreakSending(4).AndDrop(5, Cue));

            Assert.That(result.Foul, Is.EqualTo(Foul.Scratch));
            Assert.That(result.TurnContinues, Is.False);
            Assert.That(rules.Snapshot.IsPocketed(5), Is.True, "dropped balls stay down");
            Assert.That(rules.Snapshot.IsPocketed(Cue), Is.False);
            AssertNext(player: 1, BallInHand.BehindHeadString);
            AssertChoices();
        }

        [Test]
        public void ThreeBallsToCushionIsIllegalAndTheOpponentChooses()
        {
            TurnResult result = rules.Resolve(BreakSending(3));

            Assert.That(result.Foul, Is.EqualTo(Foul.IllegalBreak));
            Assert.That(result.TurnContinues, Is.False);
            AssertNext(player: 1, BallInHand.None);
            AssertChoices(TurnChoice.PlayOn, TurnChoice.RerackAndBreak, TurnChoice.RerackOpponentBreaks);
        }

        [Test]
        public void MissingTheRackIsAnIllegalBreak()
        {
            Assert.That(rules.Resolve(HitNothing()).Foul, Is.EqualTo(Foul.IllegalBreak));
        }

        [Test]
        public void PlayingOnAfterAnIllegalBreakKeepsTheTableAsItLies()
        {
            rules.Resolve(BreakSending(3));

            Assert.That(rules.Choose(TurnChoice.PlayOn), Is.False);
            AssertNext(player: 1, BallInHand.None);
            AssertChoices();
        }

        [Test]
        public void PlayingOnAfterAnIllegalBreakWithAScratchStartsBehindTheHeadString()
        {
            TurnResult result = rules.Resolve(BreakSending(3).AndDrop(Cue));
            Assert.That(result.Foul, Is.EqualTo(Foul.IllegalBreak));

            rules.Choose(TurnChoice.PlayOn);
            AssertNext(player: 1, BallInHand.BehindHeadString);

            rules.Resolve(Hit(3));
            AssertNext(player: 0, BallInHand.None);
        }

        [TestCase(TurnChoice.RerackAndBreak, 1)]
        [TestCase(TurnChoice.RerackOpponentBreaks, 0)]
        public void RerackingAfterAnIllegalBreakStartsAFreshRack(TurnChoice choice, int nextBreaker)
        {
            rules.Resolve(BreakSending(3));

            Assert.That(rules.Choose(choice), Is.True);
            AssertFreshRack(rules.Snapshot, nextBreaker);
        }

        [Test]
        public void EightIsRespottedAndTheBreakerChooses()
        {
            TurnResult result = rules.Resolve(BreakSending(1).AndDrop(Eight, 5));

            Assert.That(result.Foul, Is.EqualTo(Foul.None));
            Assert.That(result.Respots, Is.EqualTo(new[] { Eight }));
            Assert.That(result.TurnContinues, Is.True);
            Assert.That(result.End, Is.EqualTo(RackEnd.None));
            Assert.That(rules.Snapshot.IsPocketed(Eight), Is.False);
            Assert.That(rules.Snapshot.IsPocketed(5), Is.True);
            AssertNext(player: 0, BallInHand.None);
            AssertChoices(TurnChoice.PlayOn, TurnChoice.RerackAndBreak);
        }

        [Test]
        public void EightWithAScratchIsRespottedAndTheOpponentChooses()
        {
            TurnResult result = rules.Resolve(BreakSending(4).AndDrop(Eight, Cue));

            Assert.That(result.Foul, Is.EqualTo(Foul.Scratch));
            Assert.That(result.Respots, Is.EqualTo(new[] { Eight }));
            Assert.That(result.End, Is.EqualTo(RackEnd.None));
            Assert.That(rules.Snapshot.PocketedMask & 0xFFFF, Is.EqualTo(0));
            AssertChoices(TurnChoice.PlayOn, TurnChoice.RerackAndBreak);

            rules.Choose(TurnChoice.PlayOn);
            AssertNext(player: 1, BallInHand.BehindHeadString);
        }

        [Test]
        public void RerackingAfterAnEightOnTheBreakPutsEveryBallBack()
        {
            rules.Resolve(BreakSending(4).AndDrop(Eight, 5));

            Assert.That(rules.Choose(TurnChoice.RerackAndBreak), Is.True);
            AssertFreshRack(rules.Snapshot, breaker: 0);
        }

        [Test]
        public void NoShotIsPossibleWhileAChoiceIsPending()
        {
            rules.Resolve(BreakSending(3));

            Assert.Throws<InvalidOperationException>(() => rules.Resolve(Hit(3)));
        }

        [Test]
        public void OnlyOfferedChoicesAreAccepted()
        {
            Assert.Throws<InvalidOperationException>(() => rules.Choose(TurnChoice.PlayOn));

            rules.Resolve(BreakSending(4).AndDrop(Eight));
            Assert.Throws<InvalidOperationException>(() => rules.Choose(TurnChoice.RerackOpponentBreaks));
        }

        private static void AssertFreshRack(MatchSnapshot rack, int breaker)
        {
            Assert.That(rack.Mode, Is.EqualTo(GameMode.EightBall));
            Assert.That(rack.Phase, Is.EqualTo(MatchPhase.Break));
            Assert.That(rack.CurrentPlayer, Is.EqualTo(breaker));
            Assert.That(rack.BallInHand, Is.EqualTo(BallInHand.BehindHeadString));
            Assert.That(rack.HasChoices, Is.False);
            Assert.That(rack.Winner, Is.EqualTo(-1));
            Assert.That(rack.PocketedMask & 0xFFFF, Is.EqualTo(0));
        }

        private void AssertNext(int player, BallInHand ballInHand)
        {
            Assert.That(rules.Snapshot.Phase, Is.EqualTo(MatchPhase.OpenTable));
            Assert.That(rules.Snapshot.CurrentPlayer, Is.EqualTo(player));
            Assert.That(rules.Snapshot.BallInHand, Is.EqualTo(ballInHand));
        }

        private void AssertChoices(params TurnChoice[] expected)
        {
            Assert.That(rules.Snapshot.Choices ?? new TurnChoice[0], Is.EqualTo(expected));
        }
    }
}
