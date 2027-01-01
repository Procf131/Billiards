using Billiards.Core;
using Billiards.Rules;
using NUnit.Framework;
using static Billiards.Tests.Rules.Shots;

namespace Billiards.Tests.Rules
{
    /// <summary>The cue ball hit twice, and balls that fly off the table: a foul everywhere, with different results.</summary>
    public class StrokeFoulTests
    {
        private const int Blue = SnookerSet.Blue;
        private const int Black = SnookerSet.Black;

        // --- 8-ball ---

        [Test]
        public void EightBallDoubleHitGivesBallInHandEvenIfAnOwnBallDrops()
        {
            EightBallRules rules = EightBallRacks.ShooterOnSolids();

            TurnResult result = rules.Resolve(Pot(2).HittingTheCueBallTwice());

            AssertFoul(rules, result, Foul.DoubleHit, BallInHand.Anywhere);
            Assert.That(rules.Snapshot.IsPocketed(2), Is.True);
        }

        [Test]
        public void EightBallLostBallStaysOut()
        {
            EightBallRules rules = EightBallRacks.ShooterOnSolids();

            TurnResult result = rules.Resolve(Hit(2).AndLose(9));

            AssertFoul(rules, result, Foul.BallOffTable, BallInHand.Anywhere);
            Assert.That(result.Respots, Is.Empty);
            Assert.That(rules.Snapshot.Remaining(1), Is.EqualTo(6));
        }

        [Test]
        public void EightBallLostCueBallIsBallInHand()
        {
            EightBallRules rules = EightBallRacks.ShooterOnSolids();

            TurnResult result = rules.Resolve(Hit(2).AndLose(Cue));

            AssertFoul(rules, result, Foul.BallOffTable, BallInHand.Anywhere);
            Assert.That(rules.Snapshot.IsPocketed(Cue), Is.False);
        }

        [Test]
        public void EightOffTheTableLosesTheRack()
        {
            AssertLoses(EightBallRacks.ShooterOnEight());
            AssertLoses(EightBallRacks.ShooterOnSolids());
            AssertLoses(EightBallRacks.OpenTable());
        }

        [Test]
        public void EightBallBreakThatLosesABallIsAFoulFromBehindTheHeadString()
        {
            var rules = new EightBallRules(0, CallRule.Off);

            TurnResult result = rules.Resolve(BreakSending(4).AndDrop(3).AndLose(5));

            AssertFoul(rules, result, Foul.BallOffTable, BallInHand.BehindHeadString);
            Assert.That(rules.Snapshot.HasChoices, Is.False);
            Assert.That(rules.Snapshot.IsPocketed(5), Is.True);
        }

        [Test]
        public void EightOffTheTableOnTheBreakIsRespottedAndTheOpponentChooses()
        {
            var rules = new EightBallRules(0, CallRule.Off);

            TurnResult result = rules.Resolve(BreakSending(4).AndLose(Eight));

            AssertFoul(rules, result, Foul.BallOffTable, BallInHand.BehindHeadString);
            AssertEightIsBack(rules, result);
            Assert.That(rules.Snapshot.Choices, Is.EqualTo(new[] { TurnChoice.PlayOn, TurnChoice.RerackAndBreak }));
        }

        [Test]
        public void EightOffTheTableOnAnIllegalBreakIsRespottedToo()
        {
            var rules = new EightBallRules(0, CallRule.Off);

            TurnResult result = rules.Resolve(BreakSending(1).AndLose(Eight));

            AssertFoul(rules, result, Foul.IllegalBreak, BallInHand.BehindHeadString);
            AssertEightIsBack(rules, result);
            Assert.That(rules.Snapshot.Choices, Does.Contain(TurnChoice.RerackOpponentBreaks));
        }

        // --- 9-ball ---

        [Test]
        public void NineBallOnlyTheNineComesBack()
        {
            NineBallRules rules = AfterNineBallBreak();

            TurnResult result = rules.Resolve(Hit(1).AndLose(4, Nine));

            AssertFoul(rules, result, Foul.BallOffTable, BallInHand.Anywhere);
            Assert.That(result.Respots, Is.EqualTo(new[] { Nine }));
            Assert.That(rules.Snapshot.IsPocketed(4), Is.True);
            Assert.That(rules.Snapshot.IsPocketed(Nine), Is.False);
            Assert.That(rules.Snapshot.FoulsOf(1), Is.EqualTo(1));
        }

        [Test]
        public void NineBallLosingTheLowestBallPutsTheNextOneOn()
        {
            NineBallRules rules = AfterNineBallBreak();

            rules.Resolve(Hit(1).AndLose(1));

            Assert.That(rules.IsLegalFirstContact(2), Is.True);
        }

        [Test]
        public void NineBallPushOutForgivesNeitherADoubleHitNorALostBall()
        {
            NineBallRules rules = AfterNineBallBreak();
            AssertFoul(rules, rules.Resolve(Hit(1).AsPushOut().HittingTheCueBallTwice()), Foul.DoubleHit, BallInHand.Anywhere);

            rules = AfterNineBallBreak();
            AssertFoul(rules, rules.Resolve(Hit(1).AsPushOut().AndLose(3)), Foul.BallOffTable, BallInHand.Anywhere);
            Assert.That(rules.Snapshot.HasChoices, Is.False);
        }

        // --- Snooker ---

        [Test]
        public void SnookerDoubleHitCostsTheBallOnButAtLeastFour()
        {
            AssertPenalty(new SnookerRules(0), Hit(1).HittingTheCueBallTwice(), Foul.DoubleHit, 4);
            AssertPenalty(SnookerFrames.OnColour(Black), Hit(Black).HittingTheCueBallTwice(), Foul.DoubleHit, 7);
        }

        [Test]
        public void JumpingOverABallIsAFoulInSnookerOnly()
        {
            ShotReport jump = Hit(1);
            jump.Tricks = Trick.Jump;

            AssertPenalty(new SnookerRules(0), jump, Foul.JumpShot, 4);
            Assert.That(EightBallRacks.OpenTable().Resolve(jump).Foul, Is.EqualTo(Foul.None));
        }

        [Test]
        public void SnookerLostColourReturnsAndCostsItsValue()
        {
            var rules = new SnookerRules(0);

            TurnResult result = AssertPenalty(rules, Hit(1).AndLose(Blue), Foul.BallOffTable, 5);

            Assert.That(result.Respots, Is.EqualTo(new[] { Blue }));
            Assert.That(rules.Snapshot.IsPocketed(Blue), Is.False);
        }

        [Test]
        public void SnookerLostAndDroppedColoursReturnMostValuableFirst()
        {
            TurnResult result = new SnookerRules(0).Resolve(Hit(1).AndDrop(Blue).AndLose(Black));

            Assert.That(result.Respots, Is.EqualTo(new[] { Black, Blue }));
        }

        [Test]
        public void SnookerLostRedStaysOut()
        {
            var rules = new SnookerRules(0);

            TurnResult result = AssertPenalty(rules, Hit(1).AndLose(2), Foul.BallOffTable, 4);

            Assert.That(result.Respots, Is.Empty);
            Assert.That(rules.Snapshot.IsPocketed(2), Is.True);
        }

        [Test]
        public void SnookerLostCueBallIsPlayedFromTheD()
        {
            var rules = new SnookerRules(0);

            AssertPenalty(rules, Hit(1).AndLose(Cue), Foul.BallOffTable, 4);

            Assert.That(rules.Snapshot.BallInHand, Is.EqualTo(BallInHand.InTheD));
        }

        [Test]
        public void SnookerLostBallCountsAsGoneWhenTheFreeBallIsJudged()
        {
            SnookerRules rules = SnookerFrames.OnTheLastRed();

            // The yellow flew off, so its last position between cue ball and red means nothing.
            ShotReport shot = Hit(15).AndLose(SnookerSet.Yellow);
            shot.RestPositions = Hit(15).Leaving((15, 1f, 0.6f), (Cue, -1f, 0.6f), (SnookerSet.Yellow, 0f, 0.6f)).RestPositions;
            rules.Resolve(shot);

            Assert.That(rules.Snapshot.FreeBall, Is.False);
        }

        [Test]
        public void SnookerLostCueBallIsJudgedFromTheDNotFromWhereItLeftTheTable()
        {
            SnookerRules rules = SnookerFrames.OnTheLastRed();

            // The yellow hides the red from the last position of the cue ball, but not from the D.
            ShotReport shot = Hit(15).AndLose(Cue);
            shot.RestPositions = Hit(15).Leaving((15, 1f, 0.6f), (Cue, 1.6f, 0.6f), (SnookerSet.Yellow, 1.3f, 0.6f)).RestPositions;
            rules.Resolve(shot);

            Assert.That(rules.Snapshot.FreeBall, Is.False);
        }

        [Test]
        public void SnookerLosingTheLastBlackEndsTheFrame()
        {
            TurnResult result = SnookerFrames.OnTheBlackSevenBehind().Resolve(Hit(Black).AndLose(Black));

            Assert.That(result.End, Is.EqualTo(RackEnd.MorePoints));
            Assert.That(result.Winner, Is.EqualTo(0));
        }

        // --- Order of importance ---

        [Test]
        public void ScratchThenLostBallThenDoubleHitThenWhatWasHit()
        {
            Assert.That(FoulOf(Hit(9).AndDrop(Cue).AndLose(3).HittingTheCueBallTwice()), Is.EqualTo(Foul.Scratch));
            Assert.That(FoulOf(Hit(9).AndLose(3).HittingTheCueBallTwice()), Is.EqualTo(Foul.BallOffTable));
            Assert.That(FoulOf(Hit(9).HittingTheCueBallTwice()), Is.EqualTo(Foul.DoubleHit));
            Assert.That(FoulOf(Hit(9)), Is.EqualTo(Foul.WrongBallFirst));
        }

        private static Foul FoulOf(ShotReport shot)
        {
            return EightBallRacks.ShooterOnSolids().Resolve(shot).Foul;
        }

        private static NineBallRules AfterNineBallBreak()
        {
            var rules = new NineBallRules(0);
            rules.Resolve(BreakSending(4));
            return rules;
        }

        private static void AssertFoul(IPoolRules rules, TurnResult result, Foul foul, BallInHand ballInHand)
        {
            Assert.That(result.Foul, Is.EqualTo(foul));
            Assert.That(result.TurnContinues, Is.False);
            Assert.That(result.End, Is.EqualTo(RackEnd.None));
            Assert.That(rules.Snapshot.CurrentPlayer, Is.EqualTo(1 - result.Shooter));
            Assert.That(rules.Snapshot.BallInHand, Is.EqualTo(ballInHand));
        }

        private static TurnResult AssertPenalty(SnookerRules rules, ShotReport shot, Foul foul, int penalty)
        {
            TurnResult result = rules.Resolve(shot);
            Assert.That(result.Foul, Is.EqualTo(foul));
            Assert.That(result.PenaltyPoints, Is.EqualTo(penalty));
            return result;
        }

        private static void AssertLoses(EightBallRules rules)
        {
            TurnResult result = rules.Resolve(Hit(rules.IsLegalFirstContact(2) ? 2 : Eight).AndLose(Eight));

            Assert.That(result.Foul, Is.EqualTo(Foul.BallOffTable));
            Assert.That(result.End, Is.EqualTo(RackEnd.FoulOnEightBall));
            Assert.That(result.Winner, Is.EqualTo(1));
            Assert.That(result.Respots, Is.Empty);
        }

        private static void AssertEightIsBack(EightBallRules rules, TurnResult result)
        {
            Assert.That(result.Respots, Is.EqualTo(new[] { Eight }));
            Assert.That(rules.Snapshot.IsPocketed(Eight), Is.False);
        }
    }
}
