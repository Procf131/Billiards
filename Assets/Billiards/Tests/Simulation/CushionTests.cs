using Billiards.Core;
using NUnit.Framework;
using UnityEngine;

namespace Billiards.Tests.Simulation
{
    public abstract class CushionTests : TableTests
    {
        [TestCase(1f)]
        [TestCase(2f)]
        [TestCase(4f)]
        public void RollingBall_KeepsAboutHalfItsSpeed_OnceItRollsAgain(float speed)
        {
            var table = new TestTable();
            var nearRail = new Vector2(Table.Spec.HalfLength - Table.Spec.BallRadius - 0.01f, 0f);
            table.Shoot(nearRail, Vector2.right, speed, new Vector2(0f, 0.8f));
            table.RunUntilFirst(SimEventType.BallHitCushion);
            table.RunUntil(() => TestTable.Slip(table.Cue).magnitude < 1e-3f);

            Assert.That(table.Cue.Velocity.x, Is.LessThan(0f));
            Assert.That(table.Cue.Velocity.magnitude / speed, Is.InRange(0.5f, 0.7f));
        }

        [TestCase(30f)]
        [TestCase(45f)]
        [TestCase(60f)]
        public void PlainBall_ReboundsAtAboutTheSameAngle(float degrees)
        {
            Assert.That(ReboundDegrees(degrees, 0f), Is.EqualTo(degrees).Within(8f));
        }

        [Test]
        public void RunningEnglishWidensTheRebound_ReverseEnglishShortensIt()
        {
            float plain = ReboundDegrees(30f, 0f);

            // Moving right into the top cushion, right english is running english.
            Assert.That(ReboundDegrees(30f, 1f), Is.GreaterThan(plain + 5f));
            Assert.That(ReboundDegrees(30f, -1f), Is.LessThan(plain - 5f));
        }

        [TestCase(0f, 1f)]
        [TestCase(0f, -1f)]
        [TestCase(1f, 0f)]
        [TestCase(-1f, 0f)]
        public void StraightIntoACushion_EnglishSendsTheBallToThatSideOfTheShooter(float x, float y)
        {
            var direction = new Vector2(x, y);
            Vector2 right = TestTable.RightOf(direction);

            Assert.That(Vector2.Dot(StraightRebound(direction, 0.8f), right), Is.GreaterThan(0.2f));
            Assert.That(Vector2.Dot(StraightRebound(direction, -0.8f), right), Is.LessThan(-0.2f));
            Assert.That(Vector2.Dot(StraightRebound(direction, 0f), right), Is.EqualTo(0f).Within(1e-3f));
        }

        private static Vector2 StraightRebound(Vector2 direction, float english)
        {
            var table = new TestTable();
            table.Shoot(new Vector2(0.3f, 0.1f), direction, 2f, new Vector2(english, 0f));
            table.RunUntilFirst(SimEventType.BallHitCushion);
            Assert.That(Vector2.Dot(table.Cue.Velocity, direction), Is.LessThan(0f));
            return table.Cue.Velocity;
        }

        /// <summary>Shoots up and right into the top cushion. Both angles are measured from its normal.</summary>
        private static float ReboundDegrees(float degrees, float english)
        {
            float angle = degrees * Mathf.Deg2Rad;
            var table = new TestTable();
            table.Shoot(new Vector2(0.2f, 0.25f), new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)), 2f, new Vector2(english, 0f));
            table.RunUntilFirst(SimEventType.BallHitCushion);
            return Vector2.SignedAngle(Vector2.down, table.Cue.Velocity);
        }
    }

    public sealed class PoolCushionTests : CushionTests
    {
    }

    public sealed class SnookerCushionTests : CushionTests
    {
        protected override TableSpec Spec => TableSpec.Snooker;
    }
}
