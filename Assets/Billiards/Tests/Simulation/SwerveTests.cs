using Billiards.Core;
using Billiards.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace Billiards.Tests.Simulation
{
    public class SwerveTests : TableTests
    {
        private const int Blocker = 2;
        private const int Target = 8;

        // As low and as far right as a tip can hit without slipping.
        private static readonly Vector2 LowRight = new Vector2(0.57f, -0.82f);

        // The two examples computed in Alciatore's TP A.19: 0.5 R off centre, 45 degrees low or high, slightly raised cue.
        [TestCase(-1f, 4f, 2.193f)]
        [TestCase(1f, 3f, 0.784f)]
        public void RaisedCueWithSide_BendsAsMuchAsInTheReference(float height, float elevation, float expectedDegrees)
        {
            var table = new TestTable();
            table.Simulation.PlaceBall(BallSet.Cue, Vector2.zero);
            table.Strike(Vector2.right, 1.5f, new Vector2(0.7071f, 0.7071f * height), elevation);
            table.RunUntil(() => TestTable.Slip(table.Cue).magnitude < 1e-4f);

            Assert.That(Vector2.SignedAngle(table.Cue.Velocity, Vector2.right), Is.EqualTo(expectedDegrees).Within(0.05f));
        }

        // Coriolis, 1835: the ball ends up rolling parallel to the line from its resting point to the spot
        // on the cloth the cue points at.
        [TestCase(0.6f, 0f, 45f)]
        [TestCase(-0.5f, -0.5f, 60f)]
        [TestCase(0.5f, 0.6f, 70f)]
        public void Masse_EndsInTheDirectionCoriolisPredicts(float side, float height, float elevation)
        {
            var table = new TestTable();
            table.Simulation.PlaceBall(BallSet.Cue, Vector2.zero);
            table.Strike(Vector2.up, 1.5f, new Vector2(side, height), elevation);
            table.RunUntil(() => TestTable.Slip(table.Cue).magnitude < 1e-4f);

            float angle = elevation * Mathf.Deg2Rad;
            float forward = (1f + 0.5f * height * Mathf.Cos(angle)) / Mathf.Tan(angle) + 0.5f * height * Mathf.Sin(angle);
            var aimedAt = new Vector2(0.5f * side, forward);
            Assert.That(Vector2.Angle(table.Cue.Velocity, aimedAt), Is.LessThan(0.5f));
        }

        [Test]
        public void LevelCue_NeverCurves()
        {
            var table = new TestTable();
            table.Simulation.PlaceBall(BallSet.Cue, Vector2.left * 0.5f);
            table.Strike(Vector2.right, 1.5f, new Vector2(1f, 0f));
            table.RunFor(0.7f);

            Assert.That(table.Cue.Position.y, Is.EqualTo(0f).Within(1e-4f));
        }

        // The shot from the owner's reference video: a ball covers half of the straight path to the target.
        [Test]
        public void SwerveAroundABlocker_HitsTheTargetFull_WhereAStraightShotCannot()
        {
            Assert.That(BestHit(PhysicsParams.Default, 2f, Vector2.zero, 0f), Is.LessThan(0.5f));
            Assert.That(BestHit(PhysicsParams.Default, 2f, LowRight, 20f), Is.GreaterThan(0.98f));

            // In realistic play the same ball speed takes a harder stroke, because part of it goes into spin.
            PhysicsParams realistic = PhysicsParams.Realistic;
            Assert.That(BestHit(realistic, 2f * (1f + realistic.SpinCost), LowRight, 20f), Is.GreaterThan(0.98f));
        }

        /// <summary>Tries every aim and returns how full the best one hits the target: 1 = dead centre, below 0 = never.</summary>
        private static float BestHit(PhysicsParams physics, float speed, Vector2 tip, float elevation)
        {
            float best = -1f;
            for (float degrees = -3f; degrees <= 12f; degrees += 0.25f)
            {
                var start = new Vector2(-0.8f, 0f);
                var table = new TestTable(physics);
                table.Simulation.PlaceBall(BallSet.Cue, start);
                table.Simulation.PlaceBall(Blocker, start + new Vector2(0.6f, -Table.Spec.BallRadius));
                table.Simulation.PlaceBall(Target, start + new Vector2(1.1f, 0f));

                float angle = degrees * Mathf.Deg2Rad;
                table.Strike(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)), speed, tip, elevation);
                table.RunUntil(() => !table.Simulation.AnyMoving || table.Events.Exists(IsContact));

                SimEvent hit = table.Events.Find(IsContact);
                if (hit.Type != SimEventType.BallHitBall || hit.OtherId != Target) continue;
                Vector2 lineOfCentres = table.Simulation.GetBall(Target).Position - table.Cue.Position;
                best = Mathf.Max(best, lineOfCentres.normalized.x);
            }
            return best;
        }

        private static bool IsContact(SimEvent simEvent)
        {
            return simEvent.Type == SimEventType.BallHitBall || simEvent.Type == SimEventType.BallHitCushion;
        }
    }
}
