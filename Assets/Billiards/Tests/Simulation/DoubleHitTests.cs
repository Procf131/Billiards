using System.Linq;
using Billiards.Core;
using Billiards.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace Billiards.Tests.Simulation
{
    public abstract class DoubleHitTests : TableTests
    {
        [TestCase(0.001f, 2f)]
        [TestCase(0.005f, 3f)]
        [TestCase(0.012f, 4f)]
        public void FirmFullHitAtPointBlank_HitsTheCueBallTwice(float gap, float speed)
        {
            TestTable table = Shoot(gap, 0f, speed, 0f);

            SimEvent again = table.Events.Single(e => e.Type == SimEventType.CueHitAgain);
            Assert.That(again.BallId, Is.EqualTo(BallSet.Cue));
            Assert.That(again.Speed, Is.GreaterThan(0.1f));

            // The tell-tale of a double hit: a stunned cue ball that follows anyway.
            Assert.That(table.Cue.Velocity.x, Is.GreaterThan(speed * 0.1f));
        }

        [TestCase(0.005f, 50f, 3f, 0f, TestName = "Thin hit")]
        [TestCase(0.05f, 0f, 4f, 0f, TestName = "Enough room")]
        [TestCase(0.008f, 0f, 0.7f, 0f, TestName = "Soft stroke")]
        [TestCase(0.005f, 0f, 3f, 30f, TestName = "Raised cue")]
        [TestCase(0f, 0f, 4f, 0f, TestName = "Frozen ball, WPA 3.7")]
        public void CueHitsOnlyOnce(float gap, float cutDegrees, float speed, float elevation)
        {
            TestTable table = Shoot(gap, cutDegrees, speed, elevation);
            Assert.That(table.Events.Any(e => e.Type == SimEventType.CueHitAgain), Is.False);
        }

        [Test]
        public void StraightIntoACloseCushion_ComesBackIntoTheTip()
        {
            var table = new TestTable();
            float y = Table.Spec.HalfWidth - Table.Spec.BallRadius - 0.01f;
            table.Simulation.PlaceBall(BallSet.Cue, new Vector2(0.3f, y));
            var strike = new CueStrike { Direction = Vector2.up, Speed = 3f };

            Assert.That(CueImpact.RisksDoubleHit(table.Simulation, strike), Is.True);
            table.Simulation.Strike(strike);
            table.RunFor(0.1f);
            Assert.That(table.Events.Any(e => e.Type == SimEventType.CueHitAgain), Is.True);
        }

        // The warning is what makes the foul fair, so it may cry wolf now and then but must not stay silent.
        [Test]
        public void Warning_AgreesWithWhatHappens()
        {
            int shots = 0, doubleHits = 0, silent = 0, falseAlarms = 0;
            for (float gap = 0.001f; gap < 0.035f; gap += 0.003f)
            {
                for (float cut = 0f; cut <= 70f; cut += 10f)
                {
                    for (float speed = 1f; speed <= 9f; speed += 2f)
                    {
                        TestTable table = Place(gap, cut);
                        var strike = new CueStrike { Direction = Vector2.right, Speed = speed };
                        bool warned = CueImpact.RisksDoubleHit(table.Simulation, strike);
                        table.Simulation.Strike(strike);
                        table.RunFor(0.1f);
                        bool happened = table.Events.Any(e => e.Type == SimEventType.CueHitAgain);

                        shots++;
                        if (happened) doubleHits++;
                        if (happened && !warned) silent++;
                        if (warned && !happened) falseAlarms++;
                    }
                }
            }

            Assert.That(doubleHits, Is.GreaterThan(30));
            Assert.That(silent, Is.EqualTo(0));
            Assert.That(falseAlarms, Is.LessThan(shots * 0.06f));
        }

        [Test]
        public void OrdinaryShots_NeverCount()
        {
            var random = new System.Random(8);
            for (int i = 0; i < 100; i++)
            {
                var table = new TestTable(PhysicsParams.Realistic);
                table.Simulation.PlaceBall(BallSet.Cue, Vector2.zero);
                var tip = new Vector2((float)random.NextDouble() - 0.5f, (float)random.NextDouble() * 1.6f - 0.8f);
                table.Strike(Vector2.right, 0.2f + 9f * (float)random.NextDouble(), tip, 8f * (float)random.NextDouble());
                table.RunFor(0.1f);

                Assert.That(table.Events.Any(e => e.Type == SimEventType.CueHitAgain), Is.False);
            }
        }

        private static TestTable Shoot(float gap, float cutDegrees, float speed, float elevation)
        {
            TestTable table = Place(gap, cutDegrees);
            table.Strike(Vector2.right, speed, default, elevation);
            table.RunFor(0.1f);
            return table;
        }

        /// <summary>A ball that the cue ball meets after the given distance and at the given cut angle.</summary>
        private static TestTable Place(float gap, float cutDegrees)
        {
            float cut = cutDegrees * Mathf.Deg2Rad;
            var lineOfCentres = new Vector2(Mathf.Cos(cut), Mathf.Sin(cut));
            var table = new TestTable();
            table.Simulation.PlaceBall(1, Vector2.zero);
            table.Simulation.PlaceBall(BallSet.Cue, -lineOfCentres * Table.Spec.BallDiameter + Vector2.left * gap);
            return table;
        }
    }

    public sealed class PoolDoubleHitTests : DoubleHitTests
    {
    }

    public sealed class SnookerDoubleHitTests : DoubleHitTests
    {
        protected override TableSpec Spec => TableSpec.Snooker;
    }
}
