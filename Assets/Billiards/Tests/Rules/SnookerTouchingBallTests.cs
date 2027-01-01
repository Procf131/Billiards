using Billiards.Core;
using Billiards.Rules;
using NUnit.Framework;
using static Billiards.Tests.Rules.Shots;
using static Billiards.Tests.Rules.SnookerFrames;

namespace Billiards.Tests.Rules
{
    public class SnookerTouchingBallTests
    {
        private static readonly float Touching = TableSpec.Snooker.BallDiameter;

        [Test]
        public void PlayingAwayFromATouchingRedIsLegalEvenIfNothingElseIsHit()
        {
            SnookerRules rules = PlayerOneTouchesRedTwo();

            Assert.That(rules.Snapshot.TouchingBall, Is.EqualTo(2));
            Assert.That(rules.Resolve(HitNothing()).Foul, Is.EqualTo(Foul.None));
        }

        [Test]
        public void PlayingAwayFromATouchingRedMayHitAColourFirst()
        {
            SnookerRules rules = PlayerOneTouchesRedTwo();

            Assert.That(rules.IsLegalFirstContact(Black), Is.True);
            Assert.That(rules.Resolve(Hit(Black).AndDrop(5)).Points, Is.EqualTo(1));
        }

        [Test]
        public void DroppingThatColourIsStillAFoul()
        {
            SnookerRules rules = PlayerOneTouchesRedTwo();

            Assert.That(rules.Resolve(Hit(Black).AndDrop(Black)).Foul, Is.EqualTo(Foul.WrongBallPotted));
        }

        [Test]
        public void TouchingBallThatIsNotOnMeansNothing()
        {
            var rules = new SnookerRules(0);

            rules.Resolve(Hit(1).Leaving((Cue, 0f, 0.5f), (Black, Touching, 0.5f)));

            Assert.That(rules.Snapshot.TouchingBall, Is.EqualTo(-1));
            Assert.That(rules.Resolve(Hit(Black)).Foul, Is.EqualTo(Foul.WrongBallFirst));
        }

        [Test]
        public void AfterARedATouchingColourCountsAsNominatedUnlessAnotherOneIsHit()
        {
            SnookerRules rules = PlayerZeroTouchesPinkAfterARed();
            Assert.That(rules.Resolve(HitNothing().AndDrop(Cue)).PenaltyPoints, Is.EqualTo(6));

            rules = PlayerZeroTouchesPinkAfterARed();
            Assert.That(rules.Resolve(Pot(Blue)).Points, Is.EqualTo(5));
        }

        [Test]
        public void TouchingBallOnIsNeverASnooker()
        {
            SnookerRules rules = OnTheLastRed();

            rules.Resolve(HitNothing().Leaving((Cue, 0f, 0.6f), (15, Touching, 0.6f), (Yellow, 0f, 0.6f + Touching)));

            Assert.That(rules.Snapshot.FreeBall, Is.False);
            Assert.That(rules.Snapshot.TouchingBall, Is.EqualTo(15));
        }

        [Test]
        public void ItLastsForOneShot()
        {
            SnookerRules rules = PlayerOneTouchesRedTwo();

            rules.Resolve(HitNothing().Leaving((Cue, 0f, 0.5f)));

            Assert.That(rules.Snapshot.TouchingBall, Is.EqualTo(-1));
        }

        private static SnookerRules PlayerOneTouchesRedTwo()
        {
            var rules = new SnookerRules(0);
            rules.Resolve(Hit(1).Leaving((Cue, 0f, 0.5f), (2, Touching, 0.5f)));
            return rules;
        }

        private static SnookerRules PlayerZeroTouchesPinkAfterARed()
        {
            var rules = new SnookerRules(0);
            rules.Resolve(Pot(1).Leaving((Cue, 0f, 0.5f), (Pink, Touching, 0.5f)));
            return rules;
        }
    }
}
