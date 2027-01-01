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
        public void TheSameShotIsHarderWithRealisticCueing()
        {
            stroke.Judge(WithBallBehind(), realistic: false, rightHanded: true);
            float relaxed = stroke.Power;
            stroke.Judge(WithBallBehind(), realistic: true, rightHanded: true);
            Assert.That(stroke.Power, Is.LessThan(relaxed));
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
        public void TheTipStaysInsideTheReachableEllipse()
        {
            stroke.Judge(EmptyTable(), realistic: true, rightHanded: true);
            stroke.Tip = new Vector2(5f, -5f);
            Stance stance = stroke.Stance;
            float share = new Vector2(stroke.Tip.x / stance.MaxSide, stroke.Tip.y / stance.MaxDraw).magnitude;
            Assert.That(share, Is.EqualTo(1f).Within(0.001f));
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
