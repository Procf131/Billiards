using Billiards.Core;
using NUnit.Framework;
using UnityEngine;

namespace Billiards.Tests.Simulation
{
    public class ClothTests : TableTests
    {
        private static readonly Vector2 NaturalRoll = new Vector2(0f, 0.8f);

        [TestCase(1f, 0f)]
        [TestCase(0f, 1f)]
        [TestCase(-0.6f, 0.8f)]
        public void Follow_AtFourTenthsOfTheRadius_RollsWithoutSlipping(float x, float y)
        {
            var table = new TestTable();
            table.Shoot(Vector2.zero, new Vector2(x, y), 2f, NaturalRoll);

            Assert.That(TestTable.Slip(table.Cue).magnitude, Is.LessThan(1e-4f));
        }

        [Test]
        public void CentreHit_SkidsDownToFiveSeventhsOfItsSpeed_ThenRolls()
        {
            var table = new TestTable();
            table.Shoot(new Vector2(-0.5f, 0f), Vector2.right, 1f);
            float skidSeconds = table.RunUntil(() => TestTable.Slip(table.Cue).magnitude < 1e-4f);

            Assert.That(table.Cue.Velocity.magnitude, Is.EqualTo(5f / 7f).Within(0.005f));
            Assert.That(skidSeconds, Is.EqualTo(2f / (7f * 0.2f * 9.81f)).Within(0.003f));
        }

        [Test]
        public void RollingBall_StopsAfterTheDistanceItsEnergyAllows()
        {
            const float speed = 0.5f;
            PhysicsParams physics = PhysicsParams.Default;
            var table = new TestTable();
            var start = new Vector2(-0.8f, 0.1f);
            table.Shoot(start, Vector2.right, speed, NaturalRoll);
            table.RunUntilStill();

            float expected = speed * speed / (2f * physics.RollingFriction * physics.Gravity);
            Assert.That(table.Cue.Position.x - start.x, Is.EqualTo(expected).Within(expected * 0.01f));
        }

        // The sights camera shows balls from close up, so any wobble or creep at the end would be visible.
        [Test]
        public void RollingBall_SlowsDownSteadily_ThenStopsDead()
        {
            var table = new TestTable();
            table.Shoot(Vector2.zero, new Vector2(1f, 0.3f), 0.3f);
            float lastSpeed = table.Cue.Velocity.magnitude;
            while (table.Simulation.AnyMoving)
            {
                table.RunFor(0.001f);
                float speed = table.Cue.Velocity.magnitude;
                Assert.That(speed, Is.LessThan(lastSpeed));
                Assert.That(speed == 0f || speed > PhysicsParams.Default.StopSpeed * 0.99f);
                lastSpeed = speed;
            }

            Assert.That(table.Cue.AngularVelocity, Is.EqualTo(Vector3.zero));
        }

        [Test]
        public void SideSpin_DoesNotKeepPlayersWaiting()
        {
            var table = new TestTable();
            table.Shoot(new Vector2(-0.8f, 0f), Vector2.right, 0.5f, Vector2.right);
            table.RunUntil(() => table.Cue.Velocity == Vector2.zero);

            Assert.That(table.RunUntilStill(), Is.LessThan(1.5f));
        }

        [Test]
        public void NewTable_IsEmptyAndStill()
        {
            var table = new TestTable();
            table.Simulation.Advance(0.05f, table.Events);

            Assert.That(table.Simulation.AnyMoving, Is.False);
            Assert.That(table.Events, Is.Empty);
            for (int id = 0; id < BallSet.Count; id++) Assert.That(table.Simulation.GetBall(id).InPlay, Is.False);
        }
    }
}
