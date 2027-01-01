using System.Linq;
using Billiards.Core;
using Billiards.Progress;
using NUnit.Framework;
using UnityEngine;
using static Billiards.Tests.Progress.TrickShot;

namespace Billiards.Tests.Progress
{
    /// <summary>
    /// The top right pocket of the pool table is at about (0.99, 0.51) and the top middle one at (0, 0.53).
    /// The cushions are at x = 0.965 and y = 0.4825.
    /// </summary>
    public class TrickScorerTests
    {
        [Test]
        public void SimplePotEarnsNothing()
        {
            Assert.That(SimplePot().Awards(), Is.Empty);
        }

        [Test]
        public void BankShotGoesOffACushionFirst()
        {
            var shot = new TrickShot().CueHits(3, 0.2f, 0f).HitsCushion(3, 0.1f, -0.4825f).Drops(3, TopMiddle);

            Assert.That(shot.Awards(), Does.Contain("Bank shot"));
        }

        [Test]
        public void TwoCushionsMakeADoubleBank()
        {
            var shot = new TrickShot().CueHits(3, 0.5f, -0.2f).HitsCushion(3, 0.3f, -0.4825f)
                .HitsCushion(3, -0.965f, -0.2f).Drops(3, TopMiddle);

            Assert.That(shot.Awards(), Does.Contain("Double bank"));
            Assert.That(shot.Awards(), Does.Not.Contain("Bank shot"));
        }

        [Test]
        public void RattlingInTheJawsIsNoBank()
        {
            var shot = new TrickShot().CueHits(3, 0.5f, 0.1f).HitsCushion(3, 0.9f, 0.4825f)
                .HitsCushion(3, 0.965f, 0.42f).Drops(3, TopRight);

            Assert.That(shot.Awards(), Is.Empty);
        }

        [Test]
        public void KickShotGoesOffACushionBeforeAnyBall()
        {
            var shot = new TrickShot().HitsCushion(0, 0.3f, -0.4825f).CueHits(3, 0.5f, 0.1f).Drops(3, TopRight);

            Assert.That(shot.Awards(), Is.EqualTo(new[] { "Kick shot" }));
        }

        [Test]
        public void GrazingACushionOnTheWayIsNoKick()
        {
            var shot = new TrickShot().HitsCushion(0, 0.3f, -0.4825f).CueHits(3, 0.5f, 0.1f).Drops(3, TopRight);
            shot.Strike.Speed = 10f; // the cushion is hit at 1 m/s

            Assert.That(shot.Awards(), Is.Empty);
        }

        [Test]
        public void CueBallOffACushionAfterwardsIsNoKick()
        {
            var shot = new TrickShot().CueHits(3, 0.5f, 0.1f).HitsCushion(0, 0.965f, 0f).Drops(3, TopRight);

            Assert.That(shot.Awards(), Is.Empty);
        }

        [Test]
        public void CombinationIsPottedByAnotherBall()
        {
            var shot = new TrickShot().CueHits(5, 0.2f, 0f).BallHits(5, 3, 0.5f, 0.1f).Drops(3, TopRight);

            Assert.That(shot.Awards(), Is.EqualTo(new[] { "Combination" }));
        }

        [Test]
        public void CaromIsPottedByTheCueBallAfterItHitAnotherBall()
        {
            var shot = new TrickShot().CueHits(5, 0.2f, 0f).CueHits(3, 0.5f, 0.1f).Drops(3, TopRight);

            Assert.That(shot.Awards(), Is.EqualTo(new[] { "Carom" }));
        }

        [TestCase(-0.2f, true)]
        [TestCase(-0.1f, false)]
        public void LongPotCoversMostOfTheTable(float startX, bool isLong)
        {
            var shot = new TrickShot().CueHits(3, startX, 0.4f).Drops(3, TopRight);

            Assert.That(shot.Awards().Contains("Long pot"), Is.EqualTo(isLong));
        }

        [Test]
        public void KissOnTheWayDoesNotShortenALongPot()
        {
            var shot = new TrickShot().CueHits(3, -0.2f, 0.4f).BallHits(3, 4, 0.7f, 0.45f).Drops(3, TopRight);

            Assert.That(shot.Awards(), Does.Contain("Long pot"));
        }

        [TestCase(75f, true)]
        [TestCase(45f, false)]
        public void ThinCutTurnsTheBallFarAwayFromTheStroke(float cutDegrees, bool isThin)
        {
            TrickShot shot = SimplePot();
            shot.Strike.Direction = DirectionOfSimplePot(cutDegrees);

            Assert.That(shot.Awards().Contains("Thin cut"), Is.EqualTo(isThin));
        }

        [Test]
        public void CutIsNotJudgedAfterACushionBecauseTheDirectionIsUnknown()
        {
            var shot = new TrickShot().HitsCushion(0, 0.3f, -0.4825f).CueHits(3, 0.5f, 0.1f).Drops(3, TopRight);
            shot.Strike.Direction = DirectionOfSimplePot(75f);

            Assert.That(shot.Awards(), Does.Not.Contain("Thin cut"));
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

            Assert.That(shot.Awards().Contains("Swerve"), Is.EqualTo(isSwerve));
        }

        [Test]
        public void JumpShotLandsBeforeOrAfterTheFirstBall()
        {
            var before = new TrickShot().LandsFrom(0, 2f).CueHits(3, 0.5f, 0.1f).Drops(3, TopRight);
            var after = new TrickShot().CueHits(3, 0.5f, 0.1f).LandsFrom(0, 2f).Drops(3, TopRight);
            before.Strike.Elevation = 40f;
            after.Strike.Elevation = 40f;

            Assert.That(before.Awards(), Is.EqualTo(new[] { "Jump shot" }));
            Assert.That(after.Awards(), Is.EqualTo(new[] { "Jump shot" }));
        }

        [Test]
        public void SmallHopsAndOtherFlyingBallsAreNoJumpShot()
        {
            var hop = new TrickShot().LandsFrom(0, 0.5f).CueHits(3, 0.5f, 0.1f).Drops(3, TopRight);
            var objectBall = new TrickShot().CueHits(3, 0.5f, 0.1f).LandsFrom(3, 2f).Drops(3, TopRight);
            hop.Strike.Elevation = 40f;
            objectBall.Strike.Elevation = 40f;

            Assert.That(hop.Awards(), Is.Empty);
            Assert.That(objectBall.Awards(), Is.Empty);
        }

        [Test]
        public void CueBallThrownUpByAnotherBallIsNoJumpShot()
        {
            var shot = new TrickShot().CueHits(3, 0.5f, 0.1f).LandsFrom(0, 2f).Drops(3, TopRight);
            shot.Strike.Elevation = 5f;

            Assert.That(shot.Awards(), Is.Empty);
        }

        [Test]
        public void MasseThatHopsCountsAsSwerveOnly()
        {
            var shot = new TrickShot().LandsFrom(0, 2f).CueHits(3, 0.5f, 0.1f).Drops(3, TopRight);
            shot.Strike.Elevation = 60f;
            shot.Strike.TipOffset = new Vector2(0.8f, 0f);

            Assert.That(shot.Awards(), Is.EqualTo(new[] { "Swerve" }));
        }

        [Test]
        public void RailRunnerFollowsTheCushionIntoTheCornerEvenIfItBrushesIt()
        {
            var shot = new TrickShot().CueHits(3, 0.2f, 0.45f).HitsCushion(3, 0.5f, 0.4825f).Drops(3, TopRight);

            Assert.That(shot.Awards(), Is.EqualTo(new[] { "Rail runner" }));
        }

        [TestCase(0.35f)]
        [TestCase(-0.45f)]
        public void PotFromAwayFromTheRailIsNoRailRunner(float startY)
        {
            var shot = new TrickShot().CueHits(3, 0.2f, startY).Drops(3, TopRight);

            Assert.That(shot.Awards(), Does.Not.Contain("Rail runner"));
        }

        [Test]
        public void SeveralBallsAtOnce()
        {
            Assert.That(SimplePot().Drops(4, TopLeft).Awards(), Does.Contain("Two balls"));
            Assert.That(SimplePot().Drops(4, TopLeft).Drops(5, TopLeft).Awards(), Does.Contain("Three balls"));
        }

        [Test]
        public void SameTrickCountsOnce()
        {
            var shot = new TrickShot().CueHits(5, 0.2f, 0f).BallHits(5, 3, 0.5f, 0.1f).BallHits(5, 4, 0.5f, 0.2f)
                .Drops(3, TopRight).Drops(4, TopRight);

            Assert.That(shot.Awards().Count(name => name == "Combination"), Is.EqualTo(1));
        }

        [Test]
        public void OnlyTheCalledPocketIsLookedAt()
        {
            // Ball 4 drops by luck as a combination somewhere else.
            TrickShot shot = SimplePot().Calling(TopRight).BallHits(3, 4, 0.6f, 0.2f).Drops(4, TopLeft);

            Assert.That(shot.Awards(), Is.EqualTo(new[] { "Two balls" }));
        }

        [TestCase(SnookerSet.Yellow, 2, "Yellow", 25)]
        [TestCase(SnookerSet.Black, 7, "Black", 50)]
        public void SnookerColoursEarnByValue(int colour, int points, string name, int reward)
        {
            var shot = new TrickShot().CueHits(colour, 0.5f, 0.1f).Drops(colour, TopRight);
            shot.Result.Points = points;

            TrickAward award = shot.Score().Single();

            Assert.That(award.Name, Is.EqualTo(name));
            Assert.That(award.Points, Is.EqualTo(reward));
        }

        [Test]
        public void SnookerRedsAndFreeBallsEarnNothingForTheirValue()
        {
            TrickShot red = SimplePot();
            red.Result.Points = 1;
            Assert.That(red.Awards(), Is.Empty);

            var blackAsFreeBall = new TrickShot().CueHits(SnookerSet.Black, 0.5f, 0.1f).Drops(SnookerSet.Black, TopRight);
            blackAsFreeBall.Result.Points = 1;
            Assert.That(blackAsFreeBall.Awards(), Is.Empty);
        }

        [Test]
        public void FoulsMissesPushOutsAndBreaksEarnNothing()
        {
            Assert.That(CombinationWith(new TurnResult { Foul = Foul.Scratch }), Is.Empty);
            Assert.That(CombinationWith(new TurnResult { TurnContinues = false }), Is.Empty);
            Assert.That(CombinationWith(new TurnResult { WasPushOut = true }), Is.Empty);
            Assert.That(CombinationWith(new TurnResult { TurnContinues = true, WasBreak = true }), Is.Empty);
        }

        [Test]
        public void TheLastBallCountsAlthoughTheTurnIsOver()
        {
            Assert.That(CombinationWith(new TurnResult { Shooter = 1, Winner = 1 }), Is.Not.Empty);
            Assert.That(CombinationWith(new TurnResult { Points = 7 }), Is.Not.Empty, "snooker, even if the frame is lost");
        }

        [Test]
        public void EveryRewardIsWorthHavingButNoneIsHuge()
        {
            int[] rewards = typeof(TrickScorer)
                .GetFields(System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)
                .Where(field => field.FieldType == typeof(TrickAward))
                .Select(field => ((TrickAward)field.GetValue(null)).Points)
                .ToArray();

            Assert.That(rewards, Is.Not.Empty);
            Assert.That(rewards, Is.All.InRange(25, 150));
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

        private static string[] CombinationWith(TurnResult result)
        {
            // A winner of 0 would mean player 0 won, so "nobody" has to be said explicitly.
            if (result.Winner == 0) result.Winner = -1;
            var shot = new TrickShot().CueHits(5, 0.2f, 0f).BallHits(5, 3, 0.5f, 0.1f).Drops(3, TopRight);
            shot.Result = result;
            return shot.Awards();
        }
    }
}
