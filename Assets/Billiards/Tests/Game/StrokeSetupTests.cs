using Billiards.Core;
using Billiards.Game;
using Billiards.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace Billiards.Tests.Game
{
    /// <summary>What comes out of the preparation is always a stroke that is possible from here.</summary>
    public class StrokeSetupTests
    {
        private StrokeSetup stroke;

        [SetUp]
        public void FullPowerAlongTheTable()
        {
            stroke = new StrokeSetup { Direction = Vector2.right, Power = 1f };
        }

        [Test]
        public void ABallBehindTheCueBallCostsPowerInRelaxedPlayToo()
        {
            stroke.Judge(WithBallBehind(), realistic: false, rightHanded: true);
            Assert.That(stroke.Elevation, Is.GreaterThan(20f));
            Assert.That(stroke.Power, Is.InRange(0.45f, 0.9f));
        }

        [Test]
        public void OnlyRealisticCueingMakesTheHandUnsteadyOverABall()
        {
            stroke.Judge(WithBallBehind(), realistic: false, rightHanded: true);
            Assert.That(stroke.Stance.Steadiness, Is.EqualTo(1f));
            stroke.Judge(WithBallBehind(), realistic: true, rightHanded: true);
            Assert.That(stroke.Stance.Steadiness, Is.LessThan(0.8f));
        }

        [Test]
        public void PowerComesBackWhenTheAimTurnsAwayFromTheBall()
        {
            TableSimulation table = WithBallBehind();
            stroke.Judge(table, realistic: false, rightHanded: true);
            stroke.Direction = Vector2.up;
            stroke.Judge(table, realistic: false, rightHanded: true);
            Assert.That(stroke.Power, Is.EqualTo(1f));
        }

        [Test]
        public void InRelaxedPlayOnlyAChosenAngleBendsAnOrdinaryShot()
        {
            stroke.Judge(EmptyTable(), realistic: false, rightHanded: true);
            Assert.That(stroke.Elevation, Is.GreaterThan(0f), "the cue is never quite level");
            Assert.That(stroke.ToStrike(1f).Elevation, Is.Zero);
            stroke.Raise(15f);
            Assert.That(stroke.ToStrike(1f).Elevation, Is.EqualTo(15f));
        }

        [Test]
        public void OverABallTheForcedAngleCountsInRelaxedPlayToo()
        {
            stroke.Judge(WithBallBehind(), realistic: false, rightHanded: true);
            Assert.That(stroke.ToStrike(1f).Elevation, Is.EqualTo(stroke.Elevation));
        }

        [Test]
        public void WithRealisticCueingTheWholeAngleCounts()
        {
            stroke.Judge(WithBallBehind(), realistic: true, rightHanded: true);
            Assert.That(stroke.ToStrike(1f).Elevation, Is.EqualTo(stroke.Elevation));
        }

        [Test]
        public void InRelaxedPlayTheTipStaysWhereItIsSafe()
        {
            stroke.Judge(EmptyTable(), realistic: false, rightHanded: true);
            stroke.Tip = new Vector2(5f, -5f);
            Assert.That(stroke.Tip.magnitude, Is.EqualTo(1f).Within(0.001f));
            Assert.That(CueImpact.IsMiscue(stroke.ToStrike(1f)), Is.False);
        }

        [TestCase(0f, 1f)]
        [TestCase(0f, -1f)]
        [TestCase(1f, 0f)]
        [TestCase(-0.7f, 0.7f)]
        public void WithRealisticCueingTheTipGoesAnywhereAndSlipsWhenItIsTooFar(float side, float follow)
        {
            foreach (Bridge bridge in new[] { Bridge.Open, Bridge.HighOpen, Bridge.Closed })
            {
                var direction = new Vector2(side, follow).normalized;
                stroke.Bridge = bridge;
                stroke.Judge(EmptyTable(), realistic: true, rightHanded: true);
                float grip = stroke.Stance.GripTowards(direction);

                stroke.Tip = direction * grip;
                Assert.That(CueImpact.IsMiscue(stroke.ToStrike(1f)), Is.False, $"{bridge}, at the limit");
                stroke.Tip = direction * (grip + 0.05f);
                Assert.That(CueImpact.IsMiscue(stroke.ToStrike(1f)), Is.True, $"{bridge}, just past it");
                stroke.Tip = direction * 5f;
                Assert.That(stroke.Tip.magnitude, Is.GreaterThan(1.4f), "nearly the edge of the ball");
            }
        }

        [Test]
        public void ACentreHitNeverSlipsEvenWhereTheHandCannotGetLow()
        {
            stroke.Judge(WithBallBehind(), realistic: true, rightHanded: true);
            stroke.TipWander = new Vector2(0f, -0.2f);
            Assert.That(CueImpact.IsMiscue(stroke.ToStrike(1f)), Is.False);
            stroke.Tip = new Vector2(0f, -0.8f);
            Assert.That(CueImpact.IsMiscue(stroke.ToStrike(1f)), Is.True, "draw over a ball is asking too much");
        }

        [Test]
        public void ASteadyHandKeepsTheTipOnTheBall()
        {
            stroke.Judge(EmptyTable(), realistic: true, rightHanded: true);
            stroke.Tip = new Vector2(0f, -5f);
            Assert.That(CueImpact.IsMiscue(stroke.ToStrike(1f)), Is.True);
            stroke.NeverSlips = true;
            Assert.That(CueImpact.IsMiscue(stroke.ToStrike(1f)), Is.False);
        }

        [Test]
        public void NextBridgeOnlyOffersWhatIsPossible()
        {
            for (int i = 0; i < 6; i++)
            {
                stroke.Judge(WithBallBehind(), realistic: true, rightHanded: true);
                Assert.That(stroke.Stance.IsAvailable(stroke.Stance.Bridge), Is.True);
                stroke.NextBridge();
            }
        }

        private static TableSimulation EmptyTable()
        {
            return Tables.With((BallSet.Cue, 0f, 0f));
        }

        private static TableSimulation WithBallBehind()
        {
            return Tables.With((BallSet.Cue, 0f, 0f), (5, -0.08f, 0f));
        }
    }
}
