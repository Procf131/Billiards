using System.Linq;
using Billiards.Core;
using NUnit.Framework;
using UnityEngine;

namespace Billiards.Tests.Simulation
{
    public abstract class PocketTests : TableTests
    {
        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        public void StraightShot_DropsTheObjectBall(int pocketIndex)
        {
            Pocket pocket = Table.Geometry.Pockets[pocketIndex];
            Vector2 towards = pocket.IsCorner
                ? new Vector2(Mathf.Sign(pocket.Center.x), Mathf.Sign(pocket.Center.y)).normalized
                : new Vector2(0f, Mathf.Sign(pocket.Center.y));

            var table = new TestTable();
            table.Simulation.PlaceBall(4, pocket.Center - towards * 0.4f);
            table.Shoot(pocket.Center - towards * 0.6f, towards, 2f, new Vector2(0f, -0.5f));
            SimEvent drop = table.RunUntilFirst(SimEventType.BallPocketed);

            Assert.That(drop.BallId, Is.EqualTo(4));
            Assert.That(drop.OtherId, Is.EqualTo(pocketIndex));
            Assert.That(drop.Speed, Is.GreaterThan(0.5f));

            BallState ball = table.Simulation.GetBall(4);
            Assert.That(ball.InPlay, Is.False);
            Assert.That(ball.Velocity, Is.EqualTo(Vector2.zero));
        }

        [TestCase(1f, 1f, 2)]
        [TestCase(-1f, 1f, 0)]
        [TestCase(1f, -1f, 3)]
        [TestCase(-1f, -1f, 5)]
        public void BallHuggingTheLongRail_PassesTheSidePocketAndDropsInTheCorner(float alongX, float railSide, int pocket)
        {
            var table = new TestTable();
            var start = new Vector2(-0.4f * alongX, railSide * (Table.Spec.HalfWidth - Table.Spec.BallRadius));
            table.Shoot(start, new Vector2(alongX, 0f), 1.5f, new Vector2(0f, 0.8f));
            table.RunUntilStill();

            SimEvent[] events = table.Events.Where(e => e.Type != SimEventType.BallCrossedHeadString).ToArray();
            // On the way in it may brush the far jaw, but it must not rattle or catch the side pocket.
            Assert.That(events.Length, Is.LessThanOrEqualTo(2));
            Assert.That(events.Last().Type, Is.EqualTo(SimEventType.BallPocketed));
            Assert.That(events.Last().OtherId, Is.EqualTo(pocket));
        }

        [Test]
        public void BallShotWideOfTheMouth_RattlesAndStaysUp()
        {
            var table = new TestTable();
            Vector2 tip = Table.Geometry.Cushions[0].NoseEnd; // top cushion, next to the corner pocket
            table.Shoot(new Vector2(0.3f, 0f), tip - new Vector2(0.3f, 0f), 1f);
            table.RunUntilStill();

            Assert.That(table.Events[0].Type, Is.EqualTo(SimEventType.BallHitCushion));
            Assert.That(table.Cue.InPlay, Is.True);
        }

        [Test]
        public void IsFree_RejectsBallsRailsAndPocketMouths()
        {
            var table = new TestTable();
            table.Simulation.PlaceBall(1, Vector2.zero);

            Assert.That(table.Simulation.IsFree(new Vector2(0.3f, 0.1f)), Is.True);
            Assert.That(table.Simulation.IsFree(new Vector2(Table.Spec.BallDiameter * 0.99f, 0f)), Is.False);
            Assert.That(table.Simulation.IsFree(new Vector2(0.01f, 0f), 1), Is.True);
            Assert.That(table.Simulation.IsFree(new Vector2(0.3f, Table.Spec.HalfWidth - Table.Spec.BallRadius * 0.9f)), Is.False);

            foreach (Pocket pocket in Table.Geometry.Pockets)
            {
                Vector2 inTheMouth = pocket.Center - pocket.Center.normalized * (pocket.Radius + 0.01f);
                Assert.That(table.Simulation.IsFree(inTheMouth), Is.False);
            }
        }

        [Test]
        public void LostOrBrokenBall_CountsAsPocketedInTheNearestPocket()
        {
            var table = new TestTable();
            table.Simulation.PlaceBall(6, new Vector2(Table.Spec.HalfLength + 0.2f, Table.Spec.HalfWidth));
            table.Shoot(Vector2.zero, Vector2.right, float.NaN);
            table.RunUntilStill();

            Assert.That(table.Events.Count(e => e.Type == SimEventType.BallPocketed), Is.EqualTo(2));
            Assert.That(table.Events.Single(e => e.BallId == 6).OtherId, Is.EqualTo(2));
            Assert.That(table.Events.All(e => e.Speed == 0f));
        }

        [Test]
        public void CrossingTheHeadString_IsReportedInBothDirections()
        {
            var table = new TestTable();
            var start = new Vector2(Table.Spec.HeadStringX + 0.1f, 0f);
            table.Shoot(start, Vector2.left, 2f);
            table.RunFor(2f);

            SimEvent[] crossings = table.Events.Where(e => e.Type == SimEventType.BallCrossedHeadString).ToArray();
            Assert.That(crossings.Length, Is.EqualTo(2));
            Assert.That(crossings[0].OtherId, Is.EqualTo(-1));
            Assert.That(crossings[0].Position.x, Is.EqualTo(Table.Spec.HeadStringX).Within(0.003f));
        }
    }

    public sealed class PoolPocketTests : PocketTests
    {
    }

    public sealed class SnookerPocketTests : PocketTests
    {
        protected override TableSpec Spec => TableSpec.Snooker;

        // From the baulk line into a far corner, almost 3 metres: hard, but fair.
        [TestCase(1.5f)]
        [TestCase(4f)]
        public void LongPot_ForgivesAboutFourTenthsOfADegree(float speed)
        {
            Assert.That(DropsWhenOffBy(0f, speed), Is.True);
            Assert.That(DropsWhenOffBy(0.3f, speed) && DropsWhenOffBy(-0.3f, speed), Is.True);
            Assert.That(DropsWhenOffBy(0.6f, speed) || DropsWhenOffBy(-0.6f, speed), Is.False);
        }

        private static bool DropsWhenOffBy(float degrees, float speed)
        {
            CushionShape[] cushions = Table.Geometry.Cushions;
            Vector2 mouth = (cushions[0].NoseEnd + cushions[1].NoseStart) * 0.5f;
            var start = new Vector2(Table.Spec.HeadStringX, 0f);
            float angle = Vector2.SignedAngle(Vector2.right, mouth - start) + degrees;
            var direction = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));

            var table = new TestTable();
            table.Shoot(start, direction, speed, new Vector2(0f, 0.8f));
            table.RunUntil(() => !table.Simulation.AnyMoving || table.Cue.Velocity.x < 0f || table.Cue.Position.x < start.x);
            table.RunFor(0.3f);
            return table.Events.Exists(e => e.Type == SimEventType.BallPocketed);
        }
    }
}
