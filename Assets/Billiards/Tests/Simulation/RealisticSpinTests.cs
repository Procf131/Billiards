using Billiards.Core;
using Billiards.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace Billiards.Tests.Simulation
{
    /// <summary>Checks PhysicsParams.Realistic against numbers published by David Alciatore (drdavepoolinfo.com).</summary>
    public class RealisticSpinTests : TableTests
    {
        // "Maximum throw is about 5 degrees", at a half-ball hit (30 degrees) with a slow stun shot.
        [Test]
        public void Throw_PeaksAroundFiveDegrees_WhenSlowAndStunned()
        {
            Assert.That(ThrowDegrees(30f, 0.5f, 0f), Is.InRange(4f, 6f));
            Assert.That(ThrowDegrees(30f, 4f, 0f), Is.LessThan(2f));
            Assert.That(ThrowDegrees(30f, 0.7f, 0.8f), Is.InRange(1.5f, 3f), "a rolling ball throws about half as much");
            Assert.That(ThrowDegrees(10f, 0.5f, 0f), Is.EqualTo(ThrowDegrees(10f, 3f, 0f)).Within(0.3f), "thin throw ignores speed");
        }

        // Right side drags the object ball to the left. Half the maximum side throws most.
        [Test]
        public void SideSpin_ThrowsAStraightShotAwayFromTheSpin()
        {
            float half = StraightShotDegrees(PhysicsParams.Realistic, 0.5f);
            float full = StraightShotDegrees(PhysicsParams.Realistic, 1f);

            Assert.That(half, Is.InRange(3f, 6f));
            Assert.That(full, Is.InRange(2f, half));
            Assert.That(StraightShotDegrees(PhysicsParams.Realistic, -0.5f), Is.EqualTo(-half).Within(0.1f));
            Assert.That(StraightShotDegrees(PhysicsParams.Default, 0.5f), Is.EqualTo(0f).Within(0.05f), "relaxed play stays exact");
        }

        [Test]
        public void Squirt_SendsTheCueBallAwayFromTheSideThatWasHit()
        {
            var table = new TestTable(PhysicsParams.Realistic);
            table.Shoot(Vector2.zero, Vector2.right, 3f, new Vector2(1f, 0f));

            Assert.That(Vector2.SignedAngle(Vector2.right, table.Cue.Velocity), Is.EqualTo(2f).Within(0.01f));
        }

        // The 30 degree rule: 33.7 degrees at a half-ball hit, 27.3 at a quarter and three-quarter ball.
        [TestCase(30f, 33.7f)]
        [TestCase(14.5f, 27.3f)]
        [TestCase(48.6f, 27.3f)]
        public void RollingCueBall_TurnsByTheThirtyDegreeRule(float cutDegrees, float expectedDegrees)
        {
            TestTable table = Cut(PhysicsParams.Realistic, cutDegrees, 1f, new Vector2(0f, 0.8f));
            table.Simulation.RemoveBall(1);
            table.RunUntil(() => TestTable.Slip(table.Cue).magnitude < 1e-3f);

            Assert.That(Vector2.Angle(table.Cue.Velocity, Vector2.right), Is.EqualTo(expectedDegrees).Within(2f));
        }

        // Over a long distance the slower ball of an extreme hit loses more backspin than it had extra (May 2009 article).
        [Test]
        public void LongPowerDraw_WorksBestALittleAboveTheMiscueLimit()
        {
            float high = BackspinAfter(1.5f, -0.4f);
            float best = BackspinAfter(1.5f, -0.75f);
            float limit = BackspinAfter(1.5f, -1f);

            Assert.That(best, Is.GreaterThan(high));
            Assert.That(best, Is.GreaterThan(limit));
        }

        [Test]
        public void TipBeyondTheLimit_SlipsIntoAWeakSkewedHit()
        {
            var good = new CueStrike { Direction = Vector2.right, Speed = 4f, TipOffset = new Vector2(1f, 0f) };
            var bad = new CueStrike { Direction = Vector2.right, Speed = 4f, TipOffset = new Vector2(1.1f, 0f) };
            Assert.That(CueImpact.IsMiscue(good), Is.False);
            Assert.That(CueImpact.IsMiscue(bad), Is.True);

            var table = new TestTable();
            table.Shoot(Vector2.zero, bad.Direction, bad.Speed, bad.TipOffset);
            Assert.That(table.Cue.Velocity.magnitude, Is.InRange(0.8f, 2f));
            Assert.That(Vector2.SignedAngle(Vector2.right, table.Cue.Velocity), Is.InRange(10f, 25f));
        }

        private static float ThrowDegrees(float cutDegrees, float speed, float tipHeight)
        {
            TestTable table = Cut(PhysicsParams.Realistic, cutDegrees, speed, new Vector2(0f, tipHeight));
            float angle = Vector2.SignedAngle(table.Simulation.GetBall(1).Velocity, LineOfCentres(cutDegrees));
            Assert.That(angle, Is.GreaterThan(0f), "a cut throws the object ball towards the cue ball's direction");
            return angle;
        }

        private static float StraightShotDegrees(PhysicsParams physics, float side)
        {
            TestTable table = Cut(physics, 0f, 0.8f, new Vector2(side, 0f));
            return Vector2.SignedAngle(Vector2.right, table.Simulation.GetBall(1).Velocity);
        }

        private static float BackspinAfter(float distance, float tipHeight)
        {
            var table = new TestTable(PhysicsParams.Realistic);
            table.Shoot(Vector2.left * 0.8f, Vector2.right, 5f, new Vector2(0f, tipHeight));
            table.RunUntil(() => table.Cue.Position.x > distance - 0.8f);
            return table.Cue.AngularVelocity.z;
        }

        /// <summary>Hits ball 1 from so close that the cue ball arrives with the spin and speed it was given.</summary>
        private static TestTable Cut(PhysicsParams physics, float cutDegrees, float speed, Vector2 tip)
        {
            // Squirt is tested on its own; here it would only change the cut angle.
            physics.Squirt = 0f;
            var table = new TestTable(physics);
            table.Simulation.PlaceBall(1, Vector2.zero);
            Vector2 contact = -LineOfCentres(cutDegrees) * Table.Spec.BallDiameter;
            table.Shoot(contact + Vector2.left * 0.0002f, Vector2.right, speed, tip);
            table.RunUntilFirst(SimEventType.BallHitBall);
            return table;
        }

        private static Vector2 LineOfCentres(float cutDegrees)
        {
            float cut = cutDegrees * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(cut), Mathf.Sin(cut));
        }
    }
}
