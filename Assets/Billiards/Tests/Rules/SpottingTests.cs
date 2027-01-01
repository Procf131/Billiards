using System;
using System.Linq;
using Billiards.Core;
using Billiards.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Billiards.Tests.Rules
{
    public class SpottingTests
    {
        private static readonly Vector2 FootSpot = TableSpec.Pool.FootSpot;

        // Finer than anybody can see, coarser than the step of the search.
        private const float Tolerance = 0.0003f;

        [TestCase(GameMode.EightBall, BallSet.Eight)]
        [TestCase(GameMode.NineBall, BallSet.Nine)]
        public void PoolBallsGoToTheFootSpot(GameMode mode, int ball)
        {
            Assert.That(Spotting.FindSpot(ball, mode, With(), null), Is.EqualTo(FootSpot));
        }

        [Test]
        public void PoolBallGoesRightBehindABallOnTheFootSpot()
        {
            Vector2 spot = Spotting.FindSpot(BallSet.Eight, GameMode.EightBall, With(FootSpot), null);

            AssertClose(spot, FootSpot + Vector2.right * TableSpec.Pool.BallDiameter);
        }

        [Test]
        public void PoolBallGoesInFrontWhenEverythingBehindIsFull()
        {
            Func<Vector2, bool> onlyInFront = spot => spot.x < FootSpot.x - 0.1f;

            Vector2 found = Spotting.FindSpot(BallSet.Eight, GameMode.EightBall, onlyInFront, null);

            AssertClose(found, FootSpot + Vector2.left * 0.1f);
        }

        [Test]
        public void SpottedBallNeverTouchesTheCueBall()
        {
            Vector2 spot = Spotting.FindSpot(BallSet.Eight, GameMode.EightBall, With(), FootSpot);

            Assert.That(Vector2.Distance(spot, FootSpot), Is.InRange(TableSpec.Pool.BallDiameter + 0.001f, TableSpec.Pool.BallDiameter + 0.004f));
        }

        [TestCase(SnookerSet.Yellow)]
        [TestCase(SnookerSet.Blue)]
        [TestCase(SnookerSet.Black)]
        public void SnookerColourGoesToItsOwnSpot(int colour)
        {
            Assert.That(Spotting.FindSpot(colour, GameMode.Snooker, With(), null), Is.EqualTo(SnookerSet.SpotOf(colour)));
        }

        [Test]
        public void SnookerColourWithoutItsSpotGoesToTheMostValuableFreeOne()
        {
            Vector2 yellowSpot = SnookerSet.SpotOf(SnookerSet.Yellow);
            Vector2 blackSpot = SnookerSet.SpotOf(SnookerSet.Black);

            Assert.That(FindYellow(yellowSpot), Is.EqualTo(blackSpot));
            Assert.That(FindYellow(yellowSpot, blackSpot), Is.EqualTo(SnookerSet.SpotOf(SnookerSet.Pink)));
        }

        [Test]
        public void SnookerColourWithEverySpotTakenGoesTowardsTheTopCushion()
        {
            Vector2 yellowSpot = SnookerSet.SpotOf(SnookerSet.Yellow);

            AssertClose(FindYellow(AllSpots()), yellowSpot + Vector2.right * TableSpec.Snooker.BallDiameter);
        }

        [Test]
        public void SnookerBlackWithoutRoomTowardsTheTopCushionGoesTheOtherWay()
        {
            Vector2 blackSpot = SnookerSet.SpotOf(SnookerSet.Black);
            Func<Vector2, bool> noRoomAbove = spot => spot.x < blackSpot.x && With(AllSpots())(spot);

            Vector2 found = Spotting.FindSpot(SnookerSet.Black, GameMode.Snooker, noRoomAbove, null);

            AssertClose(found, blackSpot + Vector2.left * TableSpec.Snooker.BallDiameter);
        }

        private static Vector2 FindYellow(params Vector2[] balls)
        {
            return Spotting.FindSpot(SnookerSet.Yellow, GameMode.Snooker, With(balls), null);
        }

        private static Vector2[] AllSpots()
        {
            return Enumerable.Range(SnookerSet.Yellow, 6).Select(SnookerSet.SpotOf).ToArray();
        }

        /// <summary>A table with balls at these places. Works for both sizes because the pool balls are larger.</summary>
        private static Func<Vector2, bool> With(params Vector2[] balls)
        {
            bool isPool = balls.Length == 1 && balls[0] == FootSpot;
            float diameter = isPool ? TableSpec.Pool.BallDiameter : TableSpec.Snooker.BallDiameter;
            return spot => balls.All(ball => Vector2.Distance(ball, spot) > diameter);
        }

        private static void AssertClose(Vector2 actual, Vector2 expected)
        {
            Assert.That(Vector2.Distance(actual, expected), Is.LessThan(Tolerance), actual.ToString("F4"));
        }
    }
}
