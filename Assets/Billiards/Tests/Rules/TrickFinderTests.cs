using Billiards.Core;
using NUnit.Framework;
using UnityEngine;
using static Billiards.Tests.Rules.TrickShot;

namespace Billiards.Tests.Rules
{
    /// <summary>
    /// The top right pocket of the pool table is at about (0.99, 0.51) and the top middle one at (0, 0.53).
    /// The cushions are at x = 0.965 and y = 0.4825.
    /// </summary>
    public class TrickFinderTests
    {
        [Test]
        public void SimplePotIsNothingSpecial()
        {
            Assert.That(SimplePot().Tricks(), Is.EqualTo(Trick.None));
        }

        [Test]
        public void BankShotGoesOffACushionFirst()
        {
            var shot = new TrickShot().CueHits(3, 0.2f, 0f).HitsCushion(3, 0.1f, -0.4825f).Drops(3, TopMiddle);

            Assert.That(Has(shot, Trick.Bank), Is.True);
        }

        [Test]
        public void TwoCushionsMakeADoubleBank()
        {
            var shot = new TrickShot().CueHits(3, 0.5f, -0.2f).HitsCushion(3, 0.3f, -0.4825f)
                .HitsCushion(3, -0.965f, -0.2f).Drops(3, TopMiddle);

            Assert.That(Has(shot, Trick.DoubleBank), Is.True);
            Assert.That(Has(shot, Trick.Bank), Is.False);
        }

        [Test]
        public void RattlingInTheJawsIsNoBank()
        {
            var shot = new TrickShot().CueHits(3, 0.5f, 0.1f).HitsCushion(3, 0.9f, 0.4825f)
                .HitsCushion(3, 0.965f, 0.42f).Drops(3, TopRight);

            Assert.That(shot.Tricks(), Is.EqualTo(Trick.None));
        }

        [Test]
        public void KickShotGoesOffACushionBeforeAnyBall()
        {
            var shot = new TrickShot().HitsCushion(0, 0.3f, -0.4825f).CueHits(3, 0.5f, 0.1f).Drops(3, TopRight);

            Assert.That(shot.Tricks(), Is.EqualTo(Trick.Kick));
        }

        [Test]
        public void GrazingACushionOnTheWayIsNoKick()
        {
            var shot = new TrickShot().HitsCushion(0, 0.3f, -0.4825f).CueHits(3, 0.5f, 0.1f).Drops(3, TopRight);
            shot.Strike.Speed = 10f; // the cushion is hit at 1 m/s

            Assert.That(shot.Tricks(), Is.EqualTo(Trick.None));
        }

        [Test]
        public void CueBallOffACushionAfterwardsIsNoKick()
        {
            var shot = new TrickShot().CueHits(3, 0.5f, 0.1f).HitsCushion(0, 0.965f, 0f).Drops(3, TopRight);

            Assert.That(shot.Tricks(), Is.EqualTo(Trick.None));
        }

        [Test]
        public void CombinationIsPottedByAnotherBall()
        {
            var shot = new TrickShot().CueHits(5, 0.2f, 0f).BallHits(5, 3, 0.5f, 0.1f).Drops(3, TopRight);

            Assert.That(shot.Tricks(), Is.EqualTo(Trick.Combination));
        }

        [Test]
        public void CaromIsPottedByTheCueBallAfterItHitAnotherBall()
        {
            var shot = new TrickShot().CueHits(5, 0.2f, 0f).CueHits(3, 0.5f, 0.1f).Drops(3, TopRight);

            Assert.That(shot.Tricks(), Is.EqualTo(Trick.Carom));
        }

        [TestCase(-0.2f, true)]
        [TestCase(-0.1f, false)]
        public void LongPotCoversMostOfTheTable(float startX, bool isLong)
        {
            var shot = new TrickShot().CueHits(3, startX, 0.4f).Drops(3, TopRight);

            Assert.That(Has(shot, Trick.LongPot), Is.EqualTo(isLong));
        }

        [Test]
        public void KissOnTheWayDoesNotShortenALongPot()
        {
            var shot = new TrickShot().CueHits(3, -0.2f, 0.4f).BallHits(3, 4, 0.7f, 0.45f).Drops(3, TopRight);

            Assert.That(Has(shot, Trick.LongPot), Is.True);
        }

        [TestCase(75f, true)]
        [TestCase(45f, false)]
        public void ThinCutTurnsTheBallFarAwayFromTheStroke(float cutDegrees, bool isThin)
        {
            TrickShot shot = SimplePot();
            shot.Strike.Direction = DirectionOfSimplePot(cutDegrees);

            Assert.That(Has(shot, Trick.ThinCut), Is.EqualTo(isThin));
        }

        [Test]
        public void CutIsNotJudgedWhenTheDirectionIsUnknown()
        {
            var kick = new TrickShot().HitsCushion(0, 0.3f, -0.4825f).CueHits(3, 0.5f, 0.1f).Drops(3, TopRight);
            kick.Strike.Direction = DirectionOfSimplePot(75f);
            Assert.That(Has(kick, Trick.ThinCut), Is.False, "after a cushion");

            TrickShot unknownStroke = SimplePot();
            unknownStroke.Strike = default;
            Assert.That(unknownStroke.Tricks(), Is.EqualTo(Trick.None), "the recorder was not told the stroke");
        }

        [TestCase(30f, 0.6f, true)]
        [TestCase(30f, -0.6f, true)]
        [TestCase(5f, 0.6f, false)]
        [TestCase(30f, 0.1f, false)]
        public void SwerveNeedsARaisedCueAndSide(float elevation, float side, bool isSwerve)
        {
            TrickShot shot = SimplePot();
            shot.Strike.Elevation = elevation;
            shot.Strike.TipOffset = new Vector2(side, 0f);

            Assert.That(Has(shot, Trick.Swerve), Is.EqualTo(isSwerve));
        }

        [Test]
        public void JumpShotFliesOverABallBeforeItHitsOne()
        {
            var shot = new TrickShot().FliesOver(0, 7).CueHits(3, 0.5f, 0.1f).Drops(3, TopRight);

            Assert.That(shot.Tricks(), Is.EqualTo(Trick.Jump));
        }

        [Test]
        public void FlyingOverABallAfterTheFirstHitIsNoJumpShot()
        {
            var shot = new TrickShot().CueHits(3, 0.5f, 0.1f).FliesOver(0, 7).Drops(3, TopRight);

            Assert.That(shot.Tricks(), Is.EqualTo(Trick.None));
        }

        [Test]
        public void JumpWithSideIsNotASwerveToo()
        {
            var shot = new TrickShot().FliesOver(0, 7).CueHits(3, 0.5f, 0.1f).Drops(3, TopRight);
            shot.Strike.Elevation = 60f;
            shot.Strike.TipOffset = new Vector2(0.8f, 0f);

            Assert.That(shot.Tricks(), Is.EqualTo(Trick.Jump));
        }

        [Test]
        public void StrokeIsDescribedEvenIfNothingDrops()
        {
            Assert.That(new TrickShot().FliesOver(0, 7).CueHits(3, 0.5f, 0.1f).Tricks(), Is.EqualTo(Trick.Jump));
        }

        [Test]
        public void RailRunnerFollowsTheCushionIntoTheCornerEvenIfItBrushesIt()
        {
            var shot = new TrickShot().CueHits(3, 0.2f, 0.45f).HitsCushion(3, 0.5f, 0.4825f).Drops(3, TopRight);

            Assert.That(shot.Tricks(), Is.EqualTo(Trick.RailRunner));
        }

        [TestCase(0.35f)]
        [TestCase(-0.45f)]
        public void PotFromAwayFromTheRailIsNoRailRunner(float startY)
        {
            var shot = new TrickShot().CueHits(3, 0.2f, startY).Drops(3, TopRight);

            Assert.That(Has(shot, Trick.RailRunner), Is.False);
        }

        [Test]
        public void OnlyTheCalledPocketIsLookedAt()
        {
            // Ball 4 drops by luck as a combination somewhere else.
            TrickShot shot = SimplePot().Calling(TopRight).BallHits(3, 4, 0.6f, 0.2f).Drops(4, TopLeft);

            Assert.That(shot.Tricks(), Is.EqualTo(Trick.None));
        }

        [Test]
        public void ScratchIsNoTrick()
        {
            Assert.That(new TrickShot().CueHits(3, 0.5f, 0.1f).Drops(0, TopLeft).Tricks(), Is.EqualTo(Trick.None));
        }

        /// <summary>Medium distance, moderate cut, straight into the top right corner.</summary>
        private static TrickShot SimplePot()
        {
            return new TrickShot().CueHits(3, 0.5f, 0.1f).Drops(3, TopRight);
        }

        private static Vector2 DirectionOfSimplePot(float cutDegrees)
        {
            Vector2 pot = (PocketAt(TopRight) - new Vector2(0.5f, 0.1f)).normalized;
            float angle = Mathf.Atan2(pot.y, pot.x) - cutDegrees * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        }

        private static bool Has(TrickShot shot, Trick trick)
        {
            return (shot.Tricks() & trick) != 0;
        }
    }
}
