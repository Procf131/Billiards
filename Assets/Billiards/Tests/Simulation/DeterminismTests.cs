using Billiards.Core;
using NUnit.Framework;
using UnityEngine;

namespace Billiards.Tests.Simulation
{
    public class DeterminismTests : TableTests
    {
        [Test]
        public void FrameRate_DoesNotChangeTheOutcome()
        {
            TestTable reference = BreakAtFrameRate(60);

            AssertSameOutcome(reference, BreakAtFrameRate(30));
            AssertSameOutcome(reference, BreakAtFrameRate(144));
        }

        [Test]
        public void LongHitch_SlowsTheTableInsteadOfCatchingUp()
        {
            var table = new TestTable();
            table.Shoot(Vector2.left * 0.8f, Vector2.right, 1f, new Vector2(0f, 0.8f));
            table.Simulation.Advance(5f, table.Events);

            Assert.That(table.Cue.Position.x, Is.EqualTo(-0.7f).Within(0.005f));
        }

        private static TestTable BreakAtFrameRate(int framesPerSecond)
        {
            var table = new TestTable();
            Racks.PlaceEightBall(table, 3);
            Racks.Break(table, 3, 9f);
            for (int frame = 0; frame < framesPerSecond * 30; frame++)
                table.Simulation.Advance(1f / framesPerSecond, table.Events);

            Assert.That(table.Simulation.AnyMoving, Is.False);
            return table;
        }

        // Exact comparison on purpose: one different bit early in a break ends in a different table.
        private static void AssertSameOutcome(TestTable expected, TestTable actual)
        {
            for (int id = 0; id < BallSet.Count; id++)
            {
                BallState a = expected.Simulation.GetBall(id);
                BallState b = actual.Simulation.GetBall(id);
                Assert.That(b.InPlay, Is.EqualTo(a.InPlay));
                Assert.That(b.Position.x, Is.EqualTo(a.Position.x));
                Assert.That(b.Position.y, Is.EqualTo(a.Position.y));
            }

            Assert.That(actual.Events.Count, Is.EqualTo(expected.Events.Count));
            for (int i = 0; i < expected.Events.Count; i++)
            {
                Assert.That(actual.Events[i].Type, Is.EqualTo(expected.Events[i].Type));
                Assert.That(actual.Events[i].BallId, Is.EqualTo(expected.Events[i].BallId));
                Assert.That(actual.Events[i].Speed, Is.EqualTo(expected.Events[i].Speed));
            }
        }
    }
}
