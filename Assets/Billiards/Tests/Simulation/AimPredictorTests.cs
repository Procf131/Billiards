using Billiards.Core;
using Billiards.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace Billiards.Tests.Simulation
{
    public abstract class AimPredictorTests : TableTests
    {
        private static readonly Vector2 CuePosition = new Vector2(-0.35f, 0.08f);

        [Test]
        public void Prediction_MatchesTheSimulation_InEveryDirection()
        {
            int balls = 0, cushions = 0, pockets = 0;
            for (int degrees = 0; degrees < 360; degrees += 2)
            {
                float angle = degrees * Mathf.Deg2Rad;
                var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                TestTable table = ScatteredTable();
                AimPrediction prediction = AimPredictor.Predict(table.Simulation, direction);

                table.Strike(direction, 4f);
                SimEvent first = RunUntilFirstContact(table);
                switch (prediction.Hit)
                {
                    case AimHit.Ball:
                        balls++;
                        AssertSameBallHit(table, prediction, first);
                        break;
                    case AimHit.Cushion:
                        cushions++;
                        Assert.That(first.Type, Is.EqualTo(SimEventType.BallHitCushion));
                        AssertClose(prediction.ContactPosition, first.Position, Table.Spec.BallRadius);
                        break;
                    case AimHit.Pocket:
                        pockets++;
                        Assert.That(first.Type, Is.EqualTo(SimEventType.BallPocketed));
                        break;
                    default:
                        Assert.Fail($"Nothing predicted at {degrees} degrees");
                        break;
                }
            }

            Assert.That(balls, Is.GreaterThan(20));
            Assert.That(cushions, Is.GreaterThan(30));
            Assert.That(pockets, Is.GreaterThan(2));
        }

        [Test]
        public void HalfBallHit_CutsThirtyDegrees()
        {
            var table = new TestTable();
            table.Simulation.PlaceBall(BallSet.Cue, new Vector2(-0.5f, Table.Spec.BallRadius));
            table.Simulation.PlaceBall(2, Vector2.zero);
            AimPrediction prediction = AimPredictor.Predict(table.Simulation, Vector2.right);

            Assert.That(prediction.BallId, Is.EqualTo(2));
            Assert.That(prediction.HitFullness, Is.EqualTo(Mathf.Cos(30f * Mathf.Deg2Rad)).Within(1e-4f));
            Assert.That(Vector2.SignedAngle(Vector2.right, prediction.ObjectDirection), Is.EqualTo(-30f).Within(0.01f));
            Assert.That(Vector2.SignedAngle(Vector2.right, prediction.CueDirection), Is.EqualTo(60f).Within(0.01f));
        }

        [Test]
        public void StraightHit_LeavesTheCueBallNoDirection()
        {
            var table = new TestTable();
            table.Simulation.PlaceBall(BallSet.Cue, Vector2.left * 0.5f);
            table.Simulation.PlaceBall(2, Vector2.zero);
            AimPrediction prediction = AimPredictor.Predict(table.Simulation, Vector2.right);

            Assert.That(prediction.HitFullness, Is.EqualTo(1f).Within(1e-5f));
            Assert.That(prediction.CueDirection, Is.EqualTo(Vector2.zero));
            AssertClose(prediction.ContactPosition, Vector2.left * Table.Spec.BallDiameter, 0f);
        }

        [Test]
        public void Cushion_ReflectsLikeAMirror()
        {
            var table = new TestTable();
            table.Simulation.PlaceBall(BallSet.Cue, new Vector2(0.2f, 0f));
            AimPrediction prediction = AimPredictor.Predict(table.Simulation, new Vector2(3f, 4f));

            Assert.That(prediction.Hit, Is.EqualTo(AimHit.Cushion));
            Assert.That(prediction.BallId, Is.EqualTo(-1));
            Assert.That(prediction.ContactPosition.y, Is.EqualTo(Table.Spec.HalfWidth - Table.Spec.BallRadius).Within(1e-5f));
            AssertClose(prediction.CueDirection, new Vector2(0.6f, -0.8f), 0f);
        }

        private static TestTable ScatteredTable()
        {
            var table = new TestTable();
            table.Simulation.PlaceBall(BallSet.Cue, CuePosition);
            table.Simulation.PlaceBall(1, new Vector2(0.1f, 0.2f));
            table.Simulation.PlaceBall(2, new Vector2(0.5f, -0.1f));
            table.Simulation.PlaceBall(8, new Vector2(-0.6f, -0.2f));
            table.Simulation.PlaceBall(9, new Vector2(-0.7f, 0.3f));
            table.Simulation.PlaceBall(14, new Vector2(-0.2f, -0.35f));
            return table;
        }

        private static SimEvent RunUntilFirstContact(TestTable table)
        {
            table.RunUntil(() => table.Events.Exists(IsContact));
            return table.Events.Find(IsContact);
        }

        private static bool IsContact(SimEvent simEvent)
        {
            return simEvent.Type != SimEventType.BallCrossedHeadString;
        }

        private static void AssertSameBallHit(TestTable table, AimPrediction prediction, SimEvent contact)
        {
            Assert.That(contact.Type, Is.EqualTo(SimEventType.BallHitBall));
            Assert.That(contact.OtherId, Is.EqualTo(prediction.BallId));
            AssertClose(prediction.ContactPosition, contact.Position, Table.Spec.BallRadius);

            Vector2 objectVelocity = table.Simulation.GetBall(prediction.BallId).Velocity;
            Assert.That(Vector2.Angle(objectVelocity, prediction.ObjectDirection), Is.LessThan(0.5f));
        }

        private static void AssertClose(Vector2 a, Vector2 b, float expectedDistance)
        {
            Assert.That((a - b).magnitude, Is.EqualTo(expectedDistance).Within(0.0005f));
        }
    }

    public sealed class PoolAimPredictorTests : AimPredictorTests
    {
    }

    public sealed class SnookerAimPredictorTests : AimPredictorTests
    {
        protected override TableSpec Spec => TableSpec.Snooker;
    }
}
