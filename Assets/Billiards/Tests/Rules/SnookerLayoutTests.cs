using Billiards.Core;
using Billiards.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Billiards.Tests.Rules
{
    /// <summary>Red 1 is the ball on, the black is in the way, no other ball is on the table.</summary>
    public class SnookerLayoutTests
    {
        private const int CueBit = 1 << BallSet.Cue;
        private static readonly int OnlyRedAndBlack = ~(CueBit | 1 << 1 | 1 << SnookerSet.Black);
        private static readonly float Diameter = TableSpec.Snooker.BallDiameter;

        [Test]
        public void ClearPathIsNoSnooker()
        {
            Assert.That(IsSnookered(black: new Vector2(0f, 0.5f)), Is.False);
        }

        [Test]
        public void BallRightInFrontIsASnooker()
        {
            Assert.That(IsSnookered(black: Vector2.zero), Is.True);
        }

        // The red is 1 m to the right. Half way, the paths to its two edges are half a ball above and below the
        // straight line, so a ball there is clear of both only from one and a half diameters on.
        [TestCase(1.55f, false)]
        [TestCase(1.4f, true)]
        [TestCase(0.9f, true)]
        public void HidingJustOneEdgeIsAlreadyASnooker(float diametersBeside, bool snookered)
        {
            Assert.That(IsSnookered(new Vector2(0f, diametersBeside * Diameter)), Is.EqualTo(snookered));
            Assert.That(IsSnookered(new Vector2(0f, -diametersBeside * Diameter)), Is.EqualTo(snookered));
        }

        [Test]
        public void BallsBehindTheCueBallOrTheRedDoNotMatter()
        {
            Assert.That(IsSnookered(new Vector2(-0.5f - Diameter, 0f)), Is.False);
            Assert.That(IsSnookered(new Vector2(0.5f + Diameter, 0f)), Is.False);
        }

        [Test]
        public void RedsDoNotHideEachOther()
        {
            // The black covers one edge of the front red only. The red behind it is covered by nothing but the front red.
            Vector2[] positions = Positions(black: new Vector2(-0.16f, 0.085f));
            positions[2] = new Vector2(0f, 0.02f);

            var layout = new SnookerLayout(positions, OnlyRedAndBlack & ~(1 << 2));

            Assert.That(layout.IsSnookered(SnookerSet.IsRed), Is.False);
            Assert.That(layout.IsSnookered(id => id == 1), Is.True, "red 2 is in the way when only red 1 is on");
            Assert.That(layout.IsSnookered(id => id == 2), Is.True, "the black covers one edge");
        }

        [Test]
        public void IgnoredBallIsNotInTheWay()
        {
            var layout = new SnookerLayout(Positions(Vector2.zero), OnlyRedAndBlack);

            Assert.That(layout.IsSnookered(SnookerSet.IsRed, SnookerSet.Black), Is.False);
        }

        [Test]
        public void CueBallInHandIsOnlySnookeredIfNoPlaceInTheDSeesTheRed()
        {
            Vector2[] positions = Positions(Vector2.zero);
            Assert.That(IsSnookeredInHand(positions, OnlyRedAndBlack), Is.False, "the D is wide enough to look past one ball");

            // The red in the corner behind a wall of colours.
            int offTheTable = ~(CueBit | 1 << 1);
            positions[1] = new Vector2(1.7f, 0.8f);
            for (int i = 0; i < 6; i++)
            {
                int colour = SnookerSet.Yellow + i;
                offTheTable &= ~(1 << colour);
                positions[colour] = positions[1] + (Vector2)(new Vector3(-0.08f, 0.09f - i * 0.05f));
            }
            Assert.That(IsSnookeredInHand(positions, offTheTable), Is.True);
        }

        [TestCase(0f, 1)]
        [TestCase(0.00005f, 1)]
        [TestCase(0.0005f, -1)]
        public void TouchingMeansNoVisibleGap(float gap, int expected)
        {
            Vector2[] positions = Positions(black: Vector2.zero);
            positions[1] = positions[BallSet.Cue] + Vector2.up * (Diameter + gap);

            var layout = new SnookerLayout(positions, OnlyRedAndBlack);

            Assert.That(layout.FindTouchingBall(SnookerSet.IsRed), Is.EqualTo(expected));
        }

        private static bool IsSnookered(Vector2 black)
        {
            return new SnookerLayout(Positions(black), OnlyRedAndBlack).IsSnookered(SnookerSet.IsRed);
        }

        private static bool IsSnookeredInHand(Vector2[] positions, int offTheTable)
        {
            return new SnookerLayout(positions, offTheTable | CueBit).IsSnookered(SnookerSet.IsRed);
        }

        private static Vector2[] Positions(Vector2 black)
        {
            var positions = new Vector2[SnookerSet.Count];
            positions[BallSet.Cue] = new Vector2(-0.5f, 0f);
            positions[1] = new Vector2(0.5f, 0f);
            positions[SnookerSet.Black] = black;
            return positions;
        }
    }
}
