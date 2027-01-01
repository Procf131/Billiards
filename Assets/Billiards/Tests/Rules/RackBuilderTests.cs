using System.Linq;
using Billiards.Core;
using Billiards.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Billiards.Tests.Rules
{
    public class RackBuilderTests
    {
        private const int SeedsToTry = 200;

        // Comfortably larger than the jitter, far smaller than a ball.
        private const float PositionTolerance = 0.0005f;

        private static readonly float RowDepth = TableSpec.Pool.BallDiameter * Mathf.Sqrt(3f) * 0.5f;
        private static readonly Vector2 TwoRows = new Vector2(2f * RowDepth, 0f);
        private static readonly Vector2 FootSpot = TableSpec.Pool.FootSpot;

        [TestCase(GameMode.EightBall, 16)]
        [TestCase(GameMode.NineBall, 10)]
        [TestCase(GameMode.Snooker, 22)]
        public void EveryBallOfTheGameGetsAPosition(GameMode mode, int expectedLength)
        {
            Assert.That(RackBuilder.Build(mode, 1).Length, Is.EqualTo(expectedLength));
        }

        [TestCase(GameMode.EightBall)]
        [TestCase(GameMode.NineBall)]
        [TestCase(GameMode.Snooker)]
        public void SameSeedGivesTheSameRack(GameMode mode)
        {
            Assert.That(RackBuilder.Build(mode, 7), Is.EqualTo(RackBuilder.Build(mode, 7)));
        }

        [TestCase(GameMode.EightBall)]
        [TestCase(GameMode.NineBall)]
        [TestCase(GameMode.Snooker)]
        public void CueBallStartsOnItsSpot(GameMode mode)
        {
            Assert.That(RackBuilder.Build(mode, 1)[BallSet.Cue], Is.EqualTo(TableSpec.For(mode).CueSpot));
        }

        [Test]
        public void EightBallApexIsOnTheFootSpotAndCanBeAnyBallButTheEight()
        {
            Assert.That(BallsSeenAt(GameMode.EightBall, FootSpot), Is.EqualTo(new[] { 1, 2, 3, 4, 5, 6, 7, 9, 10, 11, 12, 13, 14, 15 }));
        }

        [Test]
        public void EightSitsInTheMiddleOfTheThirdRow()
        {
            Assert.That(BallsSeenAt(GameMode.EightBall, FootSpot + TwoRows), Is.EqualTo(new[] { BallSet.Eight }));
        }

        [Test]
        public void EightBallBackCornersHoldOneSolidAndOneStripe()
        {
            Vector2 back = FootSpot + 2f * TwoRows;
            Vector2 toCorner = new Vector2(0f, 2f * TableSpec.Pool.BallDiameter);

            for (int seed = 0; seed < SeedsToTry; seed++)
            {
                Vector2[] rack = RackBuilder.Build(GameMode.EightBall, seed);
                BallGroup left = BallSet.GroupOf(BallAt(rack, back + toCorner));
                BallGroup right = BallSet.GroupOf(BallAt(rack, back - toCorner));

                Assert.That(left, Is.Not.EqualTo(BallGroup.None));
                Assert.That(right, Is.EqualTo(BallSet.Opposite(left)));
            }
        }

        [Test]
        public void NineBallHasTheNineOnTheFootSpotTheOneInFrontAndTheRestRandom()
        {
            Assert.That(BallsSeenAt(GameMode.NineBall, FootSpot), Is.EqualTo(new[] { BallSet.Nine }));
            Assert.That(BallsSeenAt(GameMode.NineBall, FootSpot - TwoRows), Is.EqualTo(new[] { 1 }));
            Assert.That(BallsSeenAt(GameMode.NineBall, FootSpot + TwoRows), Is.EqualTo(new[] { 2, 3, 4, 5, 6, 7, 8 }));
        }

        [Test]
        public void SnookerColoursAreOnTheirSpotsAndTheRedsRightBehindThePink()
        {
            Vector2[] rack = RackBuilder.Build(GameMode.Snooker, 1);

            for (int colour = SnookerSet.Yellow; colour <= SnookerSet.Black; colour++)
            {
                Assert.That(rack[colour], Is.EqualTo(SnookerSet.SpotOf(colour)));
            }

            Vector2 frontRed = rack[1];
            float gapToPink = Vector2.Distance(frontRed, rack[SnookerSet.Pink]) - TableSpec.Snooker.BallDiameter;
            Assert.That(gapToPink, Is.InRange(0.0005f, 0.002f));
            for (int red = 2; red <= SnookerSet.Reds; red++) Assert.That(rack[red].x, Is.GreaterThan(frontRed.x));
        }

        // A tight triangle of 15 has 30 touching pairs, a diamond of 9 has 16.
        [TestCase(GameMode.EightBall, 30)]
        [TestCase(GameMode.NineBall, 16)]
        [TestCase(GameMode.Snooker, 30)]
        public void RackIsTightButNothingOverlaps(GameMode mode, int touchingPairs)
        {
            float diameter = TableSpec.For(mode).BallDiameter;
            for (int seed = 0; seed < SeedsToTry; seed++)
            {
                Vector2[] rack = RackBuilder.Build(mode, seed);
                int neighbours = 0;

                for (int a = 0; a < rack.Length; a++)
                {
                    for (int b = a + 1; b < rack.Length; b++)
                    {
                        float distance = Vector2.Distance(rack[a], rack[b]) / diameter;
                        Assert.That(distance, Is.GreaterThan(1.0002f));
                        if (distance < 1.001f) neighbours++;
                    }
                }

                Assert.That(neighbours, Is.EqualTo(touchingPairs));
            }
        }

        [TestCase(GameMode.EightBall)]
        [TestCase(GameMode.NineBall)]
        [TestCase(GameMode.Snooker)]
        public void EveryBallStartsInsideTheCushions(GameMode mode)
        {
            TableSpec table = TableSpec.For(mode);
            foreach (Vector2 position in RackBuilder.Build(mode, 3))
            {
                Assert.That(Mathf.Abs(position.x), Is.LessThan(table.HalfLength - table.BallRadius));
                Assert.That(Mathf.Abs(position.y), Is.LessThan(table.HalfWidth - table.BallRadius));
            }
        }

        private static int[] BallsSeenAt(GameMode mode, Vector2 position)
        {
            return Enumerable.Range(0, SeedsToTry)
                .Select(seed => BallAt(RackBuilder.Build(mode, seed), position))
                .Distinct()
                .OrderBy(id => id)
                .ToArray();
        }

        private static int BallAt(Vector2[] rack, Vector2 position)
        {
            return System.Array.FindIndex(rack, ball => Vector2.Distance(ball, position) < PositionTolerance);
        }
    }
}
