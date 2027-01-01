using System.Collections.Generic;
using System.Linq;
using Billiards.Core;
using Billiards.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace Billiards.Tests.Simulation
{
    public class WildBallTests
    {
        private static readonly Vector2 Start = new Vector2(-0.6f, 0f);
        private static readonly Vector2 Target = new Vector2(0f, 0f);

        private static TestTable TableWith(BallKind kind, Vector2 position)
        {
            var table = new TestTable();
            table.Simulation.SetKind(1, kind);
            table.Simulation.PlaceBall(1, position);
            return table;
        }

        [Test]
        public void Bomb_hit_hard_throws_its_neighbours_away_once()
        {
            TestTable table = TableWith(BallKind.Bomb, Target);
            table.Simulation.PlaceBall(2, new Vector2(0f, 0.15f));
            table.Simulation.PlaceBall(3, new Vector2(0f, 0.5f));

            table.Shoot(Start, Vector2.right, 2f);
            table.RunUntilFirst(SimEventType.BallExploded);

            Assert.That(table.Simulation.GetBall(2).Velocity.y, Is.GreaterThan(1f));
            Assert.That(table.Simulation.GetBall(3).Velocity.magnitude, Is.Zero, "out of reach");
            Assert.That(table.Simulation.GetBall(1).Kind, Is.EqualTo(BallKind.Normal));
        }

        [Test]
        public void Bomb_sleeps_through_a_soft_touch_and_through_object_balls()
        {
            TestTable soft = TableWith(BallKind.Bomb, new Vector2(-0.4f, 0f));
            soft.Shoot(Start, Vector2.right, 0.6f);
            soft.RunUntilStill();
            Assert.That(soft.Simulation.GetBall(1).Kind, Is.EqualTo(BallKind.Bomb));

            TestTable other = TableWith(BallKind.Bomb, new Vector2(0.3f, 0f));
            other.Simulation.PlaceBall(2, Target);
            other.Shoot(Start, Vector2.right, 3f);
            other.RunUntil(() => other.Events.Exists(e => e.Type == SimEventType.BallHitBall && e.BallId == 1 && e.OtherId == 2));
            Assert.That(other.Simulation.GetBall(1).Kind, Is.EqualTo(BallKind.Bomb));
        }

        [Test]
        public void Iron_moves_slowly_and_throws_the_cue_ball_back()
        {
            TestTable table = TableWith(BallKind.Iron, Target);
            table.Shoot(Start, Vector2.right, 3f);
            SimEvent hit = table.RunUntilFirst(SimEventType.BallHitBall);

            // One unit of mass against three: (1 + e) / 4 of the speed goes to the iron ball.
            float expected = (1f + PhysicsParams.Default.BallRestitution) / 4f * hit.Speed;
            Assert.That(table.Simulation.GetBall(1).Velocity.x, Is.EqualTo(expected).Within(0.01f));
            Assert.That(table.Cue.Velocity.x, Is.LessThan(-0.3f));
        }

        [Test]
        public void Iron_in_a_cluster_keeps_the_total_push()
        {
            TestTable table = TableWith(BallKind.Iron, Target);
            float diameter = Table.Spec.BallDiameter;
            table.Simulation.PlaceBall(2, new Vector2(diameter + 0.0002f, 0f));
            table.Shoot(new Vector2(-0.2f, 0f), Vector2.right, 3f);
            table.RunUntil(() => table.Cue.Velocity.x > 2f);
            float before = table.Cue.Velocity.x;
            table.RunUntilFirst(SimEventType.BallHitBall);

            float after = table.Cue.Velocity.x + 3f * table.Simulation.GetBall(1).Velocity.x + table.Simulation.GetBall(2).Velocity.x;
            Assert.That(after, Is.EqualTo(before).Within(0.15f));
        }

        [Test]
        public void Magnet_bends_slow_balls_more_than_fast_ones()
        {
            float slow = DeflectionAt(1.2f);
            float fast = DeflectionAt(3.5f);
            System.Console.WriteLine($"1.2 m/s: {slow:F1} degrees, 3.5 m/s: {fast:F1} degrees");

            Assert.That(slow, Is.InRange(10f, 50f));
            Assert.That(fast, Is.InRange(1f, slow * 0.5f));
        }

        private static float DeflectionAt(float speed)
        {
            TestTable table = TableWith(BallKind.Magnet, new Vector2(0f, 0.12f));
            table.Shoot(new Vector2(-0.5f, 0f), Vector2.right, speed);
            table.RunUntil(() => table.Cue.Position.x > 0.35f || table.Events.Exists(e => e.Type == SimEventType.BallHitBall));
            Assert.That(table.Events.Exists(e => e.Type == SimEventType.BallHitBall), Is.False, "should pass the magnet without touching anything");
            return Vector2.Angle(Vector2.right, table.Cue.Velocity);
        }

        [Test]
        public void Ghost_lets_object_balls_through_but_not_the_cue_ball()
        {
            TestTable table = TableWith(BallKind.Ghost, new Vector2(0.3f, 0f));
            table.Simulation.PlaceBall(2, Target);
            table.Shoot(Start, Vector2.right, 3f);
            table.RunUntil(() => table.Simulation.GetBall(2).Position.x > 0.5f);
            Assert.That(table.Simulation.GetBall(1).Position.x, Is.EqualTo(0.3f));

            TestTable direct = TableWith(BallKind.Ghost, Target);
            direct.Shoot(Start, Vector2.right, 2f);
            direct.RunUntilFirst(SimEventType.BallHitBall);
            Assert.That(direct.Simulation.GetBall(1).Velocity.x, Is.GreaterThan(1f));
        }

        [Test]
        public void Rubber_visits_more_cushions_than_a_normal_ball()
        {
            int normal = CushionsVisited(BallKind.Normal, out float normalSeconds);
            int rubber = CushionsVisited(BallKind.Rubber, out float rubberSeconds);
            System.Console.WriteLine($"normal {normal} in {normalSeconds:F1} s, rubber {rubber} in {rubberSeconds:F1} s");

            Assert.That(rubber, Is.GreaterThanOrEqualTo(normal + 3));
            Assert.That(rubberSeconds, Is.LessThan(25f), "nobody wants to wait forever");
        }

        private static int CushionsVisited(BallKind kind, out float seconds)
        {
            TestTable table = TableWith(kind, Target);
            table.Shoot(Start, Vector2.right, 4f);
            table.RunUntilFirst(SimEventType.BallHitBall);
            table.Simulation.RemoveBall(BallSet.Cue);
            seconds = table.RunUntilStill(60f);
            return table.Events.Count(e => e.Type == SimEventType.BallHitCushion && e.BallId == 1);
        }

        [Test]
        public void Every_wild_rack_comes_to_rest_with_all_balls_accounted_for()
        {
            BallKind[] kinds = { BallKind.Bomb, BallKind.Iron, BallKind.Magnet, BallKind.Ghost, BallKind.Rubber };
            var longest = 0f;
            for (int run = 0; run < 12; run++)
            {
                var table = new TestTable();
                Racks.PlaceEightBall(table, run);
                for (int id = 2; id < BallSet.PoolCount; id += 2)
                    table.Simulation.SetKind(id, kinds[(id / 2 + run) % kinds.Length]);
                Racks.Break(table, run, 8f);
                longest = Mathf.Max(longest, table.RunUntilStill(60f));

                HashSet<int> gone = table.Events
                    .Where(e => e.Type == SimEventType.BallPocketed || e.Type == SimEventType.BallOffTable)
                    .Select(e => e.BallId).ToHashSet();
                for (int id = 0; id < BallSet.PoolCount; id++)
                    Assert.That(table.Simulation.GetBall(id).InPlay, Is.EqualTo(!gone.Contains(id)), $"run {run}, ball {id}");
            }
            System.Console.WriteLine($"longest break {longest:F1} s");
        }
    }
}
