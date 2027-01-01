using System.Linq;
using Billiards.Core;
using Billiards.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace Billiards.Tests.Simulation
{
    /// <summary>The helpers the game sells: a generous pocket, and a saved table for a second chance.</summary>
    public abstract class ShotHelpTests : TableTests
    {
        private const int Corner = 2;
        private const float Scale = 1.6f;

        [Test]
        public void HelpedPocket_CatchesANearMiss()
        {
            Assert.That(NearMissDrops(-5, 1), Is.False, "without help");
            Assert.That(NearMissDrops(Corner, 1), Is.True);
            Assert.That(NearMissDrops(PocketHelpAll, 1), Is.True);
            Assert.That(NearMissDrops(Corner + 1, 1), Is.False, "another pocket was helped");
        }

        [Test]
        public void Help_IsNotForTheCueBall()
        {
            Assert.That(NearMissDrops(Corner, BallSet.Cue), Is.False);
        }

        [Test]
        public void Help_EndsWithTheShot()
        {
            var table = new TestTable();
            table.Simulation.HelpPocket(Corner, Scale);
            table.Shoot(Vector2.zero, Vector2.left, 0.3f);
            table.RunUntilStill();

            Assert.That(NearMissDrops(table, 1), Is.False);
        }

        [Test]
        public void CopiedTable_PlaysOnExactlyLikeTheOriginal()
        {
            var table = new TestTable(PhysicsParams.Realistic);
            Racks.PlaceEightBall(table, 4);
            table.Simulation.PlaceBall(BallSet.Cue, Table.Spec.FootSpot + Vector2.left * 0.5f);
            table.Strike(Vector2.right, 5f, new Vector2(0.3f, 0.2f), 20f);
            table.RunFor(0.06f);

            var copy = new TestTable();
            copy.Simulation.CopyFrom(table.Simulation);
            table.RunUntilStill();
            copy.RunUntilStill();

            AssertSameBalls(table, copy);
        }

        [Test]
        public void SavedTable_ComesBackAfterAMiss()
        {
            var table = new TestTable();
            Racks.PlaceEightBall(table, 4);
            table.Simulation.PlaceBall(BallSet.Cue, Table.Spec.FootSpot + Vector2.left * 0.5f);
            var saved = new TestTable();
            saved.Simulation.CopyFrom(table.Simulation);

            table.Strike(Vector2.right, 8f);
            table.RunUntilStill();
            table.Simulation.CopyFrom(saved.Simulation);

            AssertSameBalls(saved, table);
            Assert.That(table.Simulation.AnyMoving, Is.False);
        }

        private const int PocketHelpAll = -1;

        private static bool NearMissDrops(int helpedPocket, int ball)
        {
            var table = new TestTable();
            table.Simulation.HelpPocket(helpedPocket, helpedPocket < PocketHelpAll ? 1f : Scale);
            return NearMissDrops(table, ball);
        }

        /// <summary>Sends a ball at the edge of the corner pocket, where it normally rattles out.</summary>
        private static bool NearMissDrops(TestTable table, int ball)
        {
            Vector2 jaw = Table.Geometry.Cushions[0].NoseEnd;
            Vector2 start = jaw - new Vector2(0.5f, 0.5f);
            Vector2 direction = new Vector2(1f, 1f).normalized;

            if (ball == BallSet.Cue)
            {
                table.Shoot(start, direction, 1.5f);
            }
            else
            {
                table.Simulation.PlaceBall(ball, start);
                table.Shoot(start - direction * 0.15f, direction, 2f, new Vector2(0f, -0.5f));
            }
            table.RunUntilStill();
            return table.Events.Any(e => e.Type == SimEventType.BallPocketed && e.BallId == ball && e.OtherId == Corner);
        }

        private static void AssertSameBalls(TestTable expected, TestTable actual)
        {
            for (int id = 0; id < BallSet.Count; id++)
            {
                BallState a = expected.Simulation.GetBall(id);
                BallState b = actual.Simulation.GetBall(id);
                Assert.That(b.InPlay, Is.EqualTo(a.InPlay));
                Assert.That(b.Position.x, Is.EqualTo(a.Position.x));
                Assert.That(b.Position.y, Is.EqualTo(a.Position.y));
            }
        }
    }

    public sealed class PoolShotHelpTests : ShotHelpTests
    {
    }

    public sealed class SnookerShotHelpTests : ShotHelpTests
    {
        protected override TableSpec Spec => TableSpec.Snooker;
    }
}
