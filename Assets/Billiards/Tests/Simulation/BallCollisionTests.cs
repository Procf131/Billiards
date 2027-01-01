using System.Linq;
using Billiards.Core;
using NUnit.Framework;
using UnityEngine;

namespace Billiards.Tests.Simulation
{
    public abstract class BallCollisionTests : TableTests
    {
        [Test]
        public void HeadOnHit_FollowGoesOn_StunStops_DrawComesBack()
        {
            float follow = CueTravelAfterHeadOnHit(0.8f);
            float stun = CueTravelAfterHeadOnHit(-0.1f);
            float draw = CueTravelAfterHeadOnHit(-1f);

            Assert.That(follow, Is.GreaterThan(0.2f));
            Assert.That(Mathf.Abs(stun), Is.LessThan(0.06f));
            Assert.That(draw, Is.LessThan(-0.2f));
        }

        [TestCase(20f)]
        [TestCase(-45f)]
        [TestCase(60f)]
        public void StunnedCut_BallsPartAtRightAngles(float cutDegrees)
        {
            float cut = cutDegrees * Mathf.Deg2Rad;
            var lineOfCentres = new Vector2(Mathf.Cos(cut), Mathf.Sin(cut));
            var table = new TestTable();
            table.Simulation.PlaceBall(1, Vector2.zero);

            // Almost touching, so the cue ball still slides without any spin when it arrives.
            table.Shoot(-lineOfCentres * Table.Spec.BallDiameter + Vector2.left * 0.002f, Vector2.right, 3f);
            table.RunUntilFirst(SimEventType.BallHitBall);

            Vector2 objectVelocity = table.Simulation.GetBall(1).Velocity;
            Assert.That(Vector2.Angle(objectVelocity, lineOfCentres), Is.LessThan(0.5f));
            Assert.That(objectVelocity.magnitude, Is.EqualTo(3f * 0.975f * Mathf.Cos(cut)).Within(0.02f));

            // Exactly 90 degrees needs perfectly elastic balls; at 0.95 the angle closes slightly.
            Assert.That(Vector2.Angle(objectVelocity, table.Cue.Velocity), Is.InRange(85f, 90.1f));
        }

        [Test]
        public void SoftestFirstContact_IsStillReported()
        {
            var table = new TestTable();
            table.Simulation.PlaceBall(1, Vector2.zero);
            table.Shoot(Vector2.left * Table.Spec.BallDiameter, Vector2.right, 0.008f);
            table.RunUntilStill();

            SimEvent contact = table.Events.Single(e => e.Type == SimEventType.BallHitBall);
            Assert.That(contact.BallId, Is.EqualTo(BallSet.Cue));
            Assert.That(contact.OtherId, Is.EqualTo(1));
        }

        [Test]
        public void SlowBallPushingAgainstTouchingBalls_DoesNotFloodTheEventList()
        {
            var table = new TestTable();
            table.Simulation.PlaceBall(1, new Vector2(0f, Table.Spec.HalfWidth - Table.Spec.BallRadius));
            table.Simulation.PlaceBall(2, table.Simulation.GetBall(1).Position + Vector2.down * Table.Spec.BallDiameter);
            table.Shoot(Vector2.left * 0.02f + Vector2.up * 0.25f, Vector2.up, 0.3f, Vector2.up);
            table.RunUntilStill();

            Assert.That(table.Events.Count, Is.InRange(1, 25));
        }

        [Test]
        public void HitIntoTwoTouchingBalls_MovesBoth_AndReportsTheCueBallFirst()
        {
            var table = new TestTable();
            Vector2 apart = new Vector2(Mathf.Sqrt(3f), 1f) * (0.5f * Table.Spec.BallDiameter);
            table.Simulation.PlaceBall(3, apart);
            table.Simulation.PlaceBall(5, new Vector2(apart.x, -apart.y));
            table.Shoot(Vector2.left * 0.3f, Vector2.right, 3f);
            SimEvent first = table.RunUntilFirst(SimEventType.BallHitBall);

            Assert.That(first.BallId, Is.EqualTo(BallSet.Cue));
            BallState upper = table.Simulation.GetBall(3);
            BallState lower = table.Simulation.GetBall(5);
            Assert.That(upper.Velocity.magnitude, Is.EqualTo(lower.Velocity.magnitude).Within(0.1f));
            Assert.That(upper.Velocity.y, Is.GreaterThan(0.5f));
            Assert.That(lower.Velocity.y, Is.LessThan(-0.5f));
        }

        private static float CueTravelAfterHeadOnHit(float tipHeight)
        {
            var table = new TestTable();
            table.Simulation.PlaceBall(1, Vector2.zero);
            table.Shoot(Vector2.left * 0.25f, Vector2.right, 2f, new Vector2(0f, tipHeight));
            table.RunUntilFirst(SimEventType.BallHitBall);

            // Without this the object ball comes back off the far cushion and hits the cue ball.
            table.Simulation.RemoveBall(1);
            float contactX = table.Cue.Position.x;
            table.RunFor(0.6f);
            return table.Cue.Position.x - contactX;
        }
    }

    public sealed class PoolBallCollisionTests : BallCollisionTests
    {
    }

    public sealed class SnookerBallCollisionTests : BallCollisionTests
    {
        protected override TableSpec Spec => TableSpec.Snooker;
    }
}
