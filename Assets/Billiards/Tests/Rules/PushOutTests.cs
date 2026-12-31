using System;
using Billiards.Core;
using Billiards.Rules;
using NUnit.Framework;
using static Billiards.Tests.Rules.Shots;

namespace Billiards.Tests.Rules
{
    /// <summary>9-ball push-outs. Player 0 breaks without dropping anything, so player 1 may push out.</summary>
    public class PushOutTests
    {
        private NineBallRules rules;

        [SetUp]
        public void PlayerOneShootsRightAfterTheBreak()
        {
            rules = new NineBallRules(0);
            rules.Resolve(BreakSending(4));
        }

        [Test]
        public void OfferedToTheOpponentAfterADryBreak()
        {
            Assert.That(rules.Snapshot.CurrentPlayer, Is.EqualTo(1));
            Assert.That(rules.Snapshot.PushOutAvailable, Is.True);
        }

        [Test]
        public void OfferedToTheBreakerWhoDroppedABall()
        {
            rules = new NineBallRules(0);
            Assert.That(rules.Snapshot.PushOutAvailable, Is.False, "not on the break itself");

            rules.Resolve(BreakSending(4).AndDrop(5));

            Assert.That(rules.Snapshot.CurrentPlayer, Is.EqualTo(0));
            Assert.That(rules.Snapshot.PushOutAvailable, Is.True);
        }

        [Test]
        public void ContactAndCushionRulesAreSuspended()
        {
            TurnResult result = rules.Resolve(HitNothing().AsPushOut());

            Assert.That(result.WasPushOut, Is.True);
            Assert.That(result.Foul, Is.EqualTo(Foul.None));
            Assert.That(rules.Snapshot.FoulsOf(1), Is.EqualTo(0));
        }

        [Test]
        public void TurnPassesAndTheOpponentChoosesEvenWhenABallDrops()
        {
            TurnResult result = rules.Resolve(Hit(3).AsPushOut().AndDrop(3));

            Assert.That(result.TurnContinues, Is.False);
            Assert.That(rules.Snapshot.IsPocketed(3), Is.True, "the ball stays down");
            Assert.That(rules.Snapshot.CurrentPlayer, Is.EqualTo(0));
            Assert.That(rules.Snapshot.BallInHand, Is.EqualTo(BallInHand.None));
            Assert.That(rules.Snapshot.Choices, Is.EqualTo(new[] { TurnChoice.PlayOn, TurnChoice.PassBack }));
            Assert.Throws<InvalidOperationException>(() => rules.Resolve(Hit(1)));
        }

        [TestCase(TurnChoice.PlayOn, 0)]
        [TestCase(TurnChoice.PassBack, 1)]
        public void ChoiceDecidesWhoShootsWithoutAnotherPushOut(TurnChoice choice, int nextShooter)
        {
            rules.Resolve(HitNothing().AsPushOut());

            Assert.That(rules.Choose(choice), Is.False, "never a new rack");
            Assert.That(rules.Snapshot.CurrentPlayer, Is.EqualTo(nextShooter));
            Assert.That(rules.Snapshot.HasChoices, Is.False);
            Assert.That(rules.Snapshot.PushOutAvailable, Is.False);
        }

        [Test]
        public void PushOutAfterAWeakBreakCannotBePassedBackIntoAnotherOne()
        {
            rules = new NineBallRules(0);
            rules.Resolve(BreakSending(4).WithBallsPastHeadString(0));
            rules.Choose(TurnChoice.PassBack);

            Assert.That(rules.Resolve(HitNothing().AsPushOut()).WasPushOut, Is.True);
            rules.Choose(TurnChoice.PassBack);

            Assert.That(rules.Snapshot.CurrentPlayer, Is.EqualTo(0));
            Assert.That(rules.Snapshot.PushOutAvailable, Is.False);
        }

        [Test]
        public void NineIsRespottedInsteadOfWinning()
        {
            TurnResult result = rules.Resolve(Hit(1).AsPushOut().AndDrop(Nine));

            Assert.That(result.End, Is.EqualTo(RackEnd.None));
            Assert.That(result.Respots, Is.EqualTo(new[] { Nine }));
            Assert.That(rules.Snapshot.IsPocketed(Nine), Is.False);
        }

        [Test]
        public void ScratchIsStillAFoulAndLeavesNothingToChoose()
        {
            TurnResult result = rules.Resolve(Hit(1).AsPushOut().AndDrop(Cue));

            Assert.That(result.Foul, Is.EqualTo(Foul.Scratch));
            Assert.That(rules.Snapshot.FoulsOf(1), Is.EqualTo(1));
            Assert.That(rules.Snapshot.CurrentPlayer, Is.EqualTo(0));
            Assert.That(rules.Snapshot.BallInHand, Is.EqualTo(BallInHand.Anywhere));
            Assert.That(rules.Snapshot.HasChoices, Is.False);
        }

        [Test]
        public void WindowClosesAfterOneShot()
        {
            rules.Resolve(Hit(1));
            Assert.That(rules.Snapshot.PushOutAvailable, Is.False);

            TurnResult result = rules.Resolve(HitNothing().AsPushOut());

            Assert.That(result.WasPushOut, Is.False);
            Assert.That(result.Foul, Is.EqualTo(Foul.NoContact));
        }

        [Test]
        public void CallingItOnTheBreakIsIgnored()
        {
            rules = new NineBallRules(0);

            TurnResult result = rules.Resolve(BreakSending(3).AsPushOut());

            Assert.That(result.WasPushOut, Is.False);
            Assert.That(result.Foul, Is.EqualTo(Foul.IllegalBreak));
        }
    }
}
