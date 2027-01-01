using System;
using Billiards.Core;
using Billiards.Rules;
using NUnit.Framework;
using static Billiards.Tests.Rules.Shots;
using static Billiards.Tests.Rules.SnookerFrames;

namespace Billiards.Tests.Rules
{
    /// <summary>Only the black is left. Player 1 shoots and is 7 points behind, player 0 broke off.</summary>
    public class SnookerEndTests
    {
        private SnookerRules rules;

        [SetUp]
        public void PlayerOneIsOnTheBlackSevenBehind()
        {
            rules = OnTheBlackSevenBehind();
            Assert.That(rules.Snapshot.PointsOf(0), Is.EqualTo(18));
            Assert.That(rules.Snapshot.PointsOf(1), Is.EqualTo(11));
            Assert.That(rules.Snapshot.CurrentPlayer, Is.EqualTo(1));
            Assert.That(rules.Snapshot.BallOn, Is.EqualTo(BallOn.Black));
        }

        [Test]
        public void PottingTheBlackEndsTheFrameForThePlayerWithMorePoints()
        {
            rules.Resolve(Hit(Black));

            AssertFrameOver(rules.Resolve(Pot(Black)), winner: 0);
            Assert.That(rules.Snapshot.PointsOf(0), Is.EqualTo(25));
        }

        [Test]
        public void ThePlayerWhoFoulsOnTheBlackCanLoseByIt()
        {
            TurnResult result = rules.Resolve(HitNothing());

            Assert.That(result.PenaltyPoints, Is.EqualTo(7));
            AssertFrameOver(result, winner: 0);
        }

        [Test]
        public void MissingTheBlackGoesOn()
        {
            TurnResult result = rules.Resolve(Hit(Black));

            Assert.That(result.End, Is.EqualTo(RackEnd.None));
            Assert.That(rules.Snapshot.CurrentPlayer, Is.EqualTo(0));
            Assert.That(rules.Snapshot.BallOn, Is.EqualTo(BallOn.Black));
        }

        [Test]
        public void EqualPointsAfterThePotBringTheBlackBack()
        {
            AssertRespottedBlack(rules.Resolve(Pot(Black)));
        }

        [Test]
        public void EqualPointsAfterAFoulBringTheBlackBackToo()
        {
            rules.Resolve(Hit(Black));

            AssertRespottedBlack(rules.Resolve(HitNothing()));
        }

        [Test]
        public void FirstPotOfTheRespottedBlackDecides()
        {
            rules.Resolve(Pot(Black));

            AssertFrameOver(rules.Resolve(Pot(Black)), winner: 1);
        }

        [Test]
        public void FirstFoulOnTheRespottedBlackDecides()
        {
            rules.Resolve(Pot(Black));

            AssertFrameOver(rules.Resolve(Hit(Black).AndDrop(Cue)), winner: 0);
        }

        [Test]
        public void NothingCanBePlayedAfterTheFrame()
        {
            rules.Resolve(HitNothing());

            Assert.That(rules.IsLegalFirstContact(Black), Is.False);
            Assert.Throws<InvalidOperationException>(() => rules.Resolve(Hit(Black)));
        }

        private void AssertRespottedBlack(TurnResult result)
        {
            MatchSnapshot frame = rules.Snapshot;
            Assert.That(result.End, Is.EqualTo(RackEnd.None));
            Assert.That(result.TurnContinues, Is.False);
            Assert.That(result.Respots, Is.EqualTo(new[] { Black }));
            Assert.That(frame.PointsOf(0), Is.EqualTo(frame.PointsOf(1)));
            Assert.That(frame.IsPocketed(Black), Is.False);
            Assert.That(frame.CurrentPlayer, Is.EqualTo(1), "the player who did not break off, whoever shot last");
            Assert.That(frame.BallInHand, Is.EqualTo(BallInHand.InTheD));
            Assert.That(frame.HasChoices, Is.False);
            Assert.That(frame.BreakPoints, Is.EqualTo(0));
        }

        private void AssertFrameOver(TurnResult result, int winner)
        {
            Assert.That(result.End, Is.EqualTo(RackEnd.MorePoints));
            Assert.That(result.Winner, Is.EqualTo(winner));
            Assert.That(result.TurnContinues, Is.False);
            Assert.That(rules.Snapshot.Phase, Is.EqualTo(MatchPhase.RackOver));
            Assert.That(rules.Snapshot.Winner, Is.EqualTo(winner));
        }
    }
}
