using System.Linq;
using Billiards.Core;
using NUnit.Framework;
using UnityEngine;

namespace Billiards.Tests.Simulation
{
    public abstract class JumpTests : TableTests
    {
        private const int Blocker = 5;

        private static readonly Vector2 Start = new Vector2(-0.6f, 0f);

        [TestCase(0.25f, 40f)]
        [TestCase(0.25f, 50f)]
        [TestCase(0.35f, 45f)]
        public void HardCentreHitWithARaisedCue_ClearsAWholeBall(float distance, float elevation)
        {
            TestTable table = Jump(distance, 3.8f, elevation);
            table.RunUntil(() => table.Cue.Position.x > Start.x + distance + 0.1f);

            Assert.That(Count(table, SimEventType.BallHitBall), Is.EqualTo(0));
            SimEvent pass = table.Events.Single(e => e.Type == SimEventType.BallPassedOver);
            Assert.That(pass.BallId, Is.EqualTo(BallSet.Cue));
            Assert.That(pass.OtherId, Is.EqualTo(Blocker));
            Assert.That(pass.Position.x, Is.EqualTo(Start.x + distance).Within(0.005f));
        }

        [TestCase(2f, 45f)]
        [TestCase(3.8f, 15f)]
        public void TooSoftOrTooFlat_RunsIntoTheBall(float speed, float elevation)
        {
            TestTable table = Jump(0.3f, speed, elevation);
            table.RunUntilFirst(SimEventType.BallHitBall);

            Assert.That(Count(table, SimEventType.BallPassedOver), Is.EqualTo(0));
        }

        [Test]
        public void HarderAndSteeper_JumpsHigher()
        {
            Assert.That(TopOfJump(3f, 45f), Is.GreaterThan(TopOfJump(2f, 45f) * 1.5f));
            Assert.That(TopOfJump(3f, 45f), Is.GreaterThan(TopOfJump(3f, 25f) * 1.5f));
        }

        // The cloth gives back 0.6 of the vertical speed, so the first rise follows from the stroke alone.
        [Test]
        public void JumpHeight_FollowsFromTheStroke()
        {
            float rise = 0.6f * 3f * Mathf.Sin(45f * Mathf.Deg2Rad);
            Assert.That(TopOfJump(3f, 45f), Is.EqualTo(rise * rise / (2f * 9.81f)).Within(0.002f));
        }

        [Test]
        public void Bounces_DieDown_AndTheBallRollsOn()
        {
            var table = new TestTable();
            table.Simulation.PlaceBall(BallSet.Cue, Start);
            table.Strike(Vector2.right, 2.5f, default, 40f);
            table.RunUntil(() => table.Cue.Height == 0f && table.Cue.RiseSpeed == 0f);

            float[] landings = table.Events.Where(e => e.Type == SimEventType.BallLanded).Select(e => e.Speed).ToArray();
            Assert.That(landings.Length, Is.InRange(2, 6));
            Assert.That(landings, Is.Ordered.Descending);
            Assert.That(table.Cue.Velocity.x, Is.GreaterThan(0.5f));
        }

        [Test]
        public void LevelStroke_NeverLeavesTheCloth()
        {
            var table = new TestTable();
            Racks.PlaceEightBall(table, 2);
            Racks.Break(table, 2, 11f);
            table.RunUntilStill();

            Assert.That(Count(table, SimEventType.BallLanded), Is.EqualTo(0));
            Assert.That(Count(table, SimEventType.BallOffTable), Is.EqualTo(0));
        }

        [Test]
        public void FlyingOverTheRail_LeavesTheTable()
        {
            var table = new TestTable();
            table.Simulation.PlaceBall(BallSet.Cue, new Vector2(0.3f, Table.Spec.HalfWidth - 0.35f));
            table.Strike(Vector2.up, 6f, default, 45f);
            table.RunUntilStill();

            Assert.That(table.Cue.InPlay, Is.False);
            Assert.That(table.Events.Last().Type, Is.EqualTo(SimEventType.BallOffTable));
            Assert.That(Count(table, SimEventType.BallPocketed), Is.EqualTo(0));
        }

        // It hits the back of the pocket, which is as high as the wooden rail, and falls in.
        [TestCase(0)]
        [TestCase(1)]
        public void HoppingIntoAPocket_IsPocketedAndNotOffTheTable(int pocketIndex)
        {
            Vector2 pocket = Table.Geometry.Pockets[pocketIndex].Center;
            bool isCorner = Table.Geometry.Pockets[pocketIndex].IsCorner;
            Vector2 into = new Vector2(isCorner ? Mathf.Sign(pocket.x) : 0f, Mathf.Sign(pocket.y)).normalized;
            for (float distance = 0.14f; distance < 0.6f; distance += 0.02f)
            {
                var table = new TestTable();
                table.Simulation.PlaceBall(BallSet.Cue, pocket - into * distance);
                table.Strike(into, 3f, default, 30f); // hops about 4 cm high
                table.RunUntilStill();

                Assert.That(Count(table, SimEventType.BallOffTable), Is.EqualTo(0), $"from {distance:F2} m");
                Assert.That(Count(table, SimEventType.BallPocketed), Is.EqualTo(1), $"from {distance:F2} m");
            }
        }

        // The rail forces the cue up all the time. Nobody wants a jump then, except in the challenges.
        [TestCase(false)]
        [TestCase(true)]
        public void AHardShotWithASlightlyRaisedCue_OnlyHopsWithFullHops(bool fullHops)
        {
            var table = new TestTable();
            PhysicsParams physics = table.Simulation.Parameters;
            physics.FullHops = fullHops;
            table.Simulation.Parameters = physics;
            table.Simulation.PlaceBall(BallSet.Cue, Start);
            table.Strike(Vector2.right, 6f, default, 12f);
            table.RunUntil(() => table.Cue.Position.x > Start.x + 0.2f);
            Assert.That(table.Cue.Height > 0f, Is.EqualTo(fullHops));
        }

        [Test]
        public void SmallHop_StillMeetsTheCushion()
        {
            var table = new TestTable();
            table.Simulation.PlaceBall(BallSet.Cue, new Vector2(0.3f, 0f));
            table.Strike(Vector2.up, 2f, default, 10f);
            table.RunUntilStill();

            Assert.That(Count(table, SimEventType.BallHitCushion), Is.GreaterThan(0));
            Assert.That(table.Cue.InPlay, Is.True);
        }

        [Test]
        public void FlyingBall_ClipsTheTopOfAnother_AndIsThrownUp()
        {
            TestTable table = Jump(0.3f, 2.9f, 45f);
            table.RunUntilFirst(SimEventType.BallHitBall);

            Assert.That(table.Cue.Height, Is.GreaterThan(0.01f));
            Assert.That(table.Cue.RiseSpeed, Is.GreaterThan(0f));
            table.RunUntilStill();
            Assert.That(Count(table, SimEventType.BallPassedOver), Is.EqualTo(0), "it touched the ball");
        }

        [Test]
        public void Flight_NeverAddsEnergy()
        {
            TestTable table = Jump(0.3f, 4f, 35f);
            float energy = EnergyWithHeight(table);
            while (table.Simulation.AnyMoving)
            {
                table.RunFor(0.001f);
                float now = EnergyWithHeight(table);
                Assert.That(now, Is.LessThanOrEqualTo(energy * 1.0005f));
                energy = now;
            }
        }

        private static TestTable Jump(float blockerDistance, float speed, float elevation)
        {
            var table = new TestTable();
            table.Simulation.PlaceBall(BallSet.Cue, Start);
            table.Simulation.PlaceBall(Blocker, Start + Vector2.right * blockerDistance);
            table.Strike(Vector2.right, speed, default, elevation);
            return table;
        }

        private static float TopOfJump(float speed, float elevation)
        {
            var table = new TestTable();
            table.Simulation.PlaceBall(BallSet.Cue, Start);
            table.Strike(Vector2.right, speed, default, elevation);
            table.RunUntil(() => table.Cue.RiseSpeed <= 0f);
            return table.Cue.Height;
        }

        private static int Count(TestTable table, SimEventType type)
        {
            return table.Events.Count(e => e.Type == type);
        }

        private static float EnergyWithHeight(TestTable table)
        {
            float energy = table.Energy();
            for (int id = 0; id < BallSet.Count; id++)
            {
                BallState ball = table.Simulation.GetBall(id);
                energy += 0.5f * ball.RiseSpeed * ball.RiseSpeed + PhysicsParams.Default.Gravity * ball.Height;
            }
            return energy;
        }
    }

    public sealed class PoolJumpTests : JumpTests
    {
    }

    public sealed class SnookerJumpTests : JumpTests
    {
        protected override TableSpec Spec => TableSpec.Snooker;
    }
}
