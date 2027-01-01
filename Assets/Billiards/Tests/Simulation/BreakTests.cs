using System.Diagnostics;
using System.Linq;
using Billiards.Core;
using NUnit.Framework;
using UnityEngine;

namespace Billiards.Tests.Simulation
{
    public class BreakTests : TableTests
    {
        private const int Seeds = 6;

        [TestCase(7f)]
        [TestCase(9f)]
        [TestCase(11f)]
        public void EightBallBreak_StaysPhysical(float speed)
        {
            for (int seed = 0; seed < Seeds; seed++)
            {
                var table = new TestTable();
                Racks.PlaceEightBall(table, seed);
                Racks.Break(table, seed, speed);
                CheckBreak(table);
            }
        }

        [TestCase(7f)]
        [TestCase(9f)]
        [TestCase(11f)]
        public void NineBallBreak_StaysPhysical_AndIgnoresUnusedBalls(float speed)
        {
            for (int seed = 0; seed < Seeds; seed++)
            {
                var table = new TestTable();
                Racks.PlaceNineBall(table, seed);
                Racks.Break(table, seed, speed);
                CheckBreak(table);

                Assert.That(table.Events.Any(e => e.BallId > BallSet.Nine), Is.False);
                Assert.That(table.Simulation.GetBall(15).InPlay, Is.False);
            }
        }

        [TestCase(5f)]
        [TestCase(10f)]
        public void SnookerBreak_StaysPhysical(float speed)
        {
            Table.Use(TableSpec.Snooker);
            for (int seed = 0; seed < Seeds; seed++)
            {
                var table = new TestTable();
                Racks.PlaceSnooker(table, seed);
                Racks.BreakSnooker(table, seed, speed);
                CheckBreak(table);
            }
        }

        [Test]
        public void RealisticBreak_StaysPhysical()
        {
            for (int seed = 0; seed < Seeds; seed++)
            {
                var table = new TestTable(PhysicsParams.Realistic);
                Racks.PlaceEightBall(table, seed);
                Racks.Break(table, seed, 10f);
                CheckBreak(table);
            }
        }

        // If the energy went only to the outer balls, most of the rack would stay where it is.
        [Test]
        public void EightBallBreak_OpensTheWholeRack()
        {
            int ballsToCushion = 0;
            for (int seed = 0; seed < Seeds; seed++)
            {
                var table = new TestTable();
                Racks.PlaceEightBall(table, seed);
                Racks.Break(table, seed, 9f);
                table.RunUntilStill();
                ballsToCushion += table.Events
                    .Where(e => e.Type == SimEventType.BallHitCushion && e.BallId != BallSet.Cue)
                    .Select(e => e.BallId).Distinct().Count();
            }
            Assert.That(ballsToCushion / (float)Seeds, Is.GreaterThan(8f));
        }

        [Test]
        public void Break_SimulatesManyTimesFasterThanRealTime()
        {
            float simulated = 0f;
            Stopwatch watch = Stopwatch.StartNew();
            for (int seed = 0; seed < Seeds; seed++)
            {
                var table = new TestTable();
                Racks.PlaceEightBall(table, seed);
                Racks.Break(table, seed, 9f);
                simulated += table.RunUntilStill();
            }

            // About 200x on a desktop; the bound is loose so a busy machine doesn't fail the test.
            Assert.That(simulated / (float)watch.Elapsed.TotalSeconds, Is.GreaterThan(15f));
        }

        private static void CheckBreak(TestTable table)
        {
            float energy = table.Energy();
            float seconds = table.RunUntil(() =>
            {
                float before = energy;
                energy = table.Energy();
                Assert.That(energy, Is.LessThanOrEqualTo(before * 1.00001f), "energy came from nowhere");
                CheckPositions(table);
                return !table.Simulation.AnyMoving;
            });

            Assert.That(seconds, Is.LessThan(20f));
            Assert.That(table.Events.First(e => e.Type == SimEventType.BallHitBall).BallId, Is.EqualTo(BallSet.Cue));
        }

        private static void CheckPositions(TestTable table)
        {
            const float jawDepth = 0.01f; // how far a ball centre can pass the noses before it drops
            const float tolerance = 0.00005f;
            for (int a = 0; a < BallSet.Count; a++)
            {
                BallState ball = table.Simulation.GetBall(a);
                if (!ball.InPlay) continue;

                // NaN fails these comparisons as well.
                bool isOnTable = Mathf.Abs(ball.Position.x) < Table.Spec.HalfLength + jawDepth
                    && Mathf.Abs(ball.Position.y) < Table.Spec.HalfWidth + jawDepth;
                if (!isOnTable) Assert.Fail($"Ball {a} left the table: {ball.Position.x}, {ball.Position.y}");

                for (int b = a + 1; b < BallSet.Count; b++)
                {
                    BallState other = table.Simulation.GetBall(b);
                    if (!other.InPlay) continue;
                    float overlap = Table.Spec.BallDiameter - (ball.Position - other.Position).magnitude;
                    if (overlap > tolerance) Assert.Fail($"Balls {a} and {b} overlap by {overlap} m");
                }
            }
        }
    }
}
