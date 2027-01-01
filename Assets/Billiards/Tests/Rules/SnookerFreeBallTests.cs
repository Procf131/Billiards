using Billiards.Core;
using Billiards.Rules;
using NUnit.Framework;
using static Billiards.Tests.Rules.Shots;
using static Billiards.Tests.Rules.SnookerFrames;

namespace Billiards.Tests.Rules
{
    /// <summary>
    /// Rules that need to know where the balls lie. One red is left at x = 1; yellow stands right between it and
    /// the cue ball whenever a test wants a snooker.
    /// </summary>
    public class SnookerFreeBallTests
    {
        private static readonly (int, float, float) RedAhead = (15, 1f, 0.6f);
        private static readonly (int, float, float) CueBallBehind = (Cue, -1f, 0.6f);
        private static readonly (int, float, float) YellowInBetween = (Yellow, 0f, 0.6f);

        private SnookerRules rules;

        [SetUp]
        public void PlayerZeroIsOnTheLastRed()
        {
            rules = OnTheLastRed();
        }

        [Test]
        public void SnookeredAfterAFoulMeansAnyBallMayBePlayed()
        {
            rules.Resolve(HitNothing().Leaving(RedAhead, CueBallBehind, YellowInBetween));

            Assert.That(rules.Snapshot.FreeBall, Is.True);
            Assert.That(rules.Snapshot.BallOn, Is.EqualTo(BallOn.Red));
            Assert.That(rules.IsLegalFirstContact(Yellow), Is.True);
            Assert.That(rules.IsLegalFirstContact(15), Is.True);
            Assert.That(rules.IsLegalFirstContact(Cue), Is.False);
        }

        [Test]
        public void NoFreeBallWhenTheBallOnIsInSight()
        {
            rules.Resolve(HitNothing().Leaving(RedAhead, CueBallBehind));

            Assert.That(rules.Snapshot.FreeBall, Is.False);
        }

        [Test]
        public void NoFreeBallWithoutAFoul()
        {
            rules.Resolve(Hit(15).Leaving(RedAhead, CueBallBehind, YellowInBetween));

            Assert.That(rules.Snapshot.FreeBall, Is.False);
        }

        [Test]
        public void ReturningColoursAreBackBeforeTheSnookerIsJudged()
        {
            // The blue dropped, so nothing is in the way until it returns to the centre spot.
            rules.Resolve(Hit(15).AndDrop(Blue).Leaving((15, 0.5f, 0f), (Cue, -0.5f, 0f), (Blue, 1.8f, 0.9f)));

            Assert.That(rules.Snapshot.FreeBall, Is.True);
        }

        [Test]
        public void ColoursWithAFreeSpotReturnBeforeColoursThatNeedAnotherOne()
        {
            // A red covers the black spot. If the black went first it would take the pink spot from the pink.
            TurnResult result = rules.Resolve(
                Hit(15).AndDrop(Black, Pink).Leaving((15, SnookerSet.SpotOf(Black).x, 0f), CueBallBehind));

            Assert.That(result.Respots, Is.EqualTo(new[] { Pink, Black }));
        }

        [Test]
        public void FreeBallScoresAsARedReturnsAndPutsAnyColourOn()
        {
            GiveFreeBallToPlayerOne();

            TurnResult result = rules.Resolve(Pot(Yellow));

            Assert.That(result.Foul, Is.EqualTo(Foul.None));
            Assert.That(result.Points, Is.EqualTo(1));
            Assert.That(result.Respots, Is.EqualTo(new[] { Yellow }));
            Assert.That(rules.Snapshot.FreeBall, Is.False);
            Assert.That(rules.Snapshot.BallOn, Is.EqualTo(BallOn.AnyColour));
            Assert.That(rules.Snapshot.IsPocketed(15), Is.False);
        }

        [Test]
        public void FreeBallAndRedTogetherScoreTwo()
        {
            GiveFreeBallToPlayerOne();

            Assert.That(rules.Resolve(Hit(Yellow).AndDrop(15, Yellow)).Points, Is.EqualTo(2));
        }

        [Test]
        public void RedOffTheFreeBallScoresAndStaysDown()
        {
            GiveFreeBallToPlayerOne();

            TurnResult result = rules.Resolve(Hit(Yellow).AndDrop(15));

            Assert.That(result.Foul, Is.EqualTo(Foul.None));
            Assert.That(result.Points, Is.EqualTo(1));
            Assert.That(rules.Snapshot.IsPocketed(15), Is.True);
        }

        [Test]
        public void AnotherColourOffTheFreeBallIsStillAFoul()
        {
            GiveFreeBallToPlayerOne();

            TurnResult result = rules.Resolve(Hit(Yellow).AndDrop(Black));

            Assert.That(result.Foul, Is.EqualTo(Foul.WrongBallPotted));
            Assert.That(result.PenaltyPoints, Is.EqualTo(7));
        }

        [Test]
        public void FreeBallInTheColoursScoresTheBallOnWhichStaysOn()
        {
            GiveFreeBallOnBrown();

            TurnResult result = rules.Resolve(Pot(Black));

            Assert.That(result.Points, Is.EqualTo(4));
            Assert.That(result.Respots, Is.EqualTo(new[] { Black }));
            Assert.That(rules.Snapshot.BallOn, Is.EqualTo(BallOn.Brown));
        }

        [Test]
        public void FreeBallAndColourOnTogetherScoreOnceAndOnlyTheFreeBallReturns()
        {
            GiveFreeBallOnBrown();

            TurnResult result = rules.Resolve(Hit(Black).AndDrop(Black, Brown));

            Assert.That(result.Points, Is.EqualTo(4));
            Assert.That(result.Respots, Is.EqualTo(new[] { Black }));
            Assert.That(rules.Snapshot.BallOn, Is.EqualTo(BallOn.Blue));
        }

        [Test]
        public void FreeBallIsVoidWhenTheOffenderPlaysAgain()
        {
            rules.Resolve(HitNothing().Leaving(RedAhead, CueBallBehind, YellowInBetween));

            rules.Choose(TurnChoice.OffenderPlaysAgain);

            Assert.That(rules.Snapshot.FreeBall, Is.False);
            Assert.That(rules.IsLegalFirstContact(Yellow), Is.False);
        }

        [Test]
        public void HidingBehindTheFreeBallIsAFoulAndGivesAFreeBallBack()
        {
            GiveFreeBallToPlayerOne();

            TurnResult result = rules.Resolve(Hit(Yellow).Leaving(RedAhead, CueBallBehind, YellowInBetween));

            Assert.That(result.Foul, Is.EqualTo(Foul.SnookeredByFreeBall));
            Assert.That(result.PenaltyPoints, Is.EqualTo(4));
            Assert.That(rules.Snapshot.FreeBall, Is.True);
        }

        [Test]
        public void HidingBehindAnotherBallIsNoFoul()
        {
            GiveFreeBallToPlayerOne();

            TurnResult result = rules.Resolve(
                Hit(Yellow).Leaving(RedAhead, CueBallBehind, (Blue, 0f, 0.6f), (Yellow, 0f, -0.6f)));

            Assert.That(result.Foul, Is.EqualTo(Foul.None));
        }

        [Test]
        public void HidingBehindTheFreeBallIsFineWithOnlyPinkAndBlackLeft()
        {
            rules = OnColour(Pink);
            (int, float, float)[] snooker = { (Pink, 1f, 0.6f), CueBallBehind, (Black, 0f, 0.6f) };
            rules.Resolve(HitNothing().Leaving(snooker));
            rules.Choose(TurnChoice.PlayOn);
            Assert.That(rules.Snapshot.FreeBall, Is.True);

            Assert.That(rules.Resolve(Hit(Black).Leaving(snooker)).Foul, Is.EqualTo(Foul.None));
        }

        [Test]
        public void WithoutPositionsThereIsNoFreeBall()
        {
            rules.Resolve(HitNothing());

            Assert.That(rules.Snapshot.FreeBall, Is.False);
            Assert.That(rules.Snapshot.TouchingBall, Is.EqualTo(-1));
        }

        private void GiveFreeBallToPlayerOne()
        {
            rules.Resolve(HitNothing().Leaving(RedAhead, CueBallBehind, YellowInBetween));
            rules.Choose(TurnChoice.PlayOn);
            Assert.That(rules.Snapshot.FreeBall, Is.True);
        }

        private void GiveFreeBallOnBrown()
        {
            rules = OnColour(Brown);
            rules.Resolve(HitNothing().Leaving((Brown, 1f, 0.6f), CueBallBehind, (Black, 0f, 0.6f)));
            rules.Choose(TurnChoice.PlayOn);
            Assert.That(rules.Snapshot.FreeBall, Is.True);
        }
    }
}
