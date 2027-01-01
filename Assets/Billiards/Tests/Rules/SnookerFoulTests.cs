using System;
using Billiards.Core;
using Billiards.Rules;
using NUnit.Framework;
using static Billiards.Tests.Rules.Shots;
using static Billiards.Tests.Rules.SnookerFrames;

namespace Billiards.Tests.Rules
{
    public class SnookerFoulTests
    {
        [Test]
        public void FoulsWithRedOnCostAtLeastFourOrTheHighestBallInvolved()
        {
            AssertFoul(new SnookerRules(0), HitNothing(), Foul.NoContact, 4);
            AssertFoul(new SnookerRules(0), Hit(1).AndDrop(Cue), Foul.Scratch, 4);
            AssertFoul(new SnookerRules(0), Hit(Yellow), Foul.WrongBallFirst, 4);
            AssertFoul(new SnookerRules(0), Hit(Blue), Foul.WrongBallFirst, 5);
            AssertFoul(new SnookerRules(0), Hit(1).AndDrop(Black), Foul.WrongBallPotted, 7);
            AssertFoul(new SnookerRules(0), Hit(Yellow).AndDrop(Pink), Foul.WrongBallFirst, 6);
            AssertFoul(new SnookerRules(0), Hit(1).AndDrop(Pink, Cue), Foul.Scratch, 6);
        }

        [Test]
        public void AfterARedTheColourHitFirstCountsAsNominated()
        {
            AssertFoul(AfterARed(), Hit(Blue).AndDrop(Cue), Foul.Scratch, 5);
            AssertFoul(AfterARed(), Hit(Yellow).AndDrop(Black), Foul.WrongBallPotted, 7);
            AssertFoul(AfterARed(), Hit(Pink).AndDrop(2), Foul.WrongBallPotted, 6);
        }

        [Test]
        public void AfterARedAFoulBeforeAnyColourWasHitCostsSeven()
        {
            AssertFoul(AfterARed(), HitNothing(), Foul.NoContact, 7);
            AssertFoul(AfterARed(), Hit(2), Foul.WrongBallFirst, 7);
            AssertFoul(AfterARed(), HitNothing().AndDrop(Cue), Foul.Scratch, 7);
        }

        [Test]
        public void WithTheColoursInOrderTheBallOnSetsTheMinimum()
        {
            AssertFoul(OnColour(Green), HitNothing(), Foul.NoContact, 4);
            AssertFoul(OnColour(Pink), HitNothing(), Foul.NoContact, 6);
            AssertFoul(OnColour(Blue), Hit(Black), Foul.WrongBallFirst, 7);
            AssertFoul(OnColour(Pink), Hit(Pink).AndDrop(Pink, Cue), Foul.Scratch, 6);
        }

        [Test]
        public void RedsDroppedOnAFoulStayDownAndColoursReturn()
        {
            var rules = new SnookerRules(0);

            TurnResult result = rules.Resolve(Hit(1).AndDrop(1, Yellow, Black));

            Assert.That(result.Respots, Is.EqualTo(new[] { Black, Yellow }), "the most valuable one first");
            Assert.That(rules.Snapshot.IsPocketed(1), Is.True);
            Assert.That(rules.Snapshot.IsPocketed(Yellow), Is.False);
            Assert.That(rules.Snapshot.IsPocketed(Black), Is.False);
        }

        [Test]
        public void ColourOnDroppedOnAFoulReturnsAndStaysOn()
        {
            SnookerRules rules = OnColour(Green);

            TurnResult result = rules.Resolve(Pot(Green).AndDrop(Cue));

            Assert.That(result.Respots, Is.EqualTo(new[] { Green }));
            Assert.That(rules.Snapshot.BallOn, Is.EqualTo(BallOn.Green));
        }

        [Test]
        public void FoulEndsTheBreakAndPutsTheOpponentOnRed()
        {
            SnookerRules rules = AfterARed();

            rules.Resolve(HitNothing());

            Assert.That(rules.Snapshot.CurrentPlayer, Is.EqualTo(1));
            Assert.That(rules.Snapshot.BallOn, Is.EqualTo(BallOn.Red));
            Assert.That(rules.Snapshot.BreakPoints, Is.EqualTo(0));
            Assert.That(rules.Snapshot.PointsOf(0), Is.EqualTo(1), "points from before the foul stay");
        }

        [Test]
        public void ScratchLetsTheNextPlayerStartFromTheD()
        {
            var rules = new SnookerRules(0);

            rules.Resolve(Hit(1).AndDrop(Cue));
            rules.Choose(TurnChoice.PlayOn);
            Assert.That(rules.Snapshot.CurrentPlayer, Is.EqualTo(1));
            Assert.That(rules.Snapshot.BallInHand, Is.EqualTo(BallInHand.InTheD));

            rules.Resolve(Hit(1));
            Assert.That(rules.Snapshot.BallInHand, Is.EqualTo(BallInHand.None));
        }

        [Test]
        public void OtherFoulsLeaveTheCueBallWhereItIs()
        {
            var rules = new SnookerRules(0);

            rules.Resolve(HitNothing());

            Assert.That(rules.Snapshot.BallInHand, Is.EqualTo(BallInHand.None));
        }

        [Test]
        public void OpponentMayMakeTheOffenderPlayAgain()
        {
            var rules = new SnookerRules(0);
            rules.Resolve(Hit(1).AndDrop(Cue));

            Assert.That(rules.Snapshot.Choices, Is.EqualTo(new[] { TurnChoice.PlayOn, TurnChoice.OffenderPlaysAgain }));
            Assert.Throws<InvalidOperationException>(() => rules.Resolve(Hit(1)));

            Assert.That(rules.Choose(TurnChoice.OffenderPlaysAgain), Is.False, "never a new rack");
            Assert.That(rules.Snapshot.CurrentPlayer, Is.EqualTo(0));
            Assert.That(rules.Snapshot.BallInHand, Is.EqualTo(BallInHand.InTheD));
            Assert.That(rules.Snapshot.HasChoices, Is.False);
        }

        private static void AssertFoul(SnookerRules rules, ShotReport shot, Foul foul, int penalty)
        {
            int before = rules.Snapshot.PointsOf(1);

            TurnResult result = rules.Resolve(shot);

            Assert.That(result.Foul, Is.EqualTo(foul));
            Assert.That(result.PenaltyPoints, Is.EqualTo(penalty));
            Assert.That(result.Points, Is.EqualTo(0));
            Assert.That(result.TurnContinues, Is.False);
            Assert.That(rules.Snapshot.PointsOf(1), Is.EqualTo(before + penalty));
        }
    }
}
