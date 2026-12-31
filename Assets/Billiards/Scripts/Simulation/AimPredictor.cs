using Billiards.Core;
using UnityEngine;

namespace Billiards.Simulation
{
    /// <summary>Finds what the cue ball would touch first, using the same contact tests as the simulation.</summary>
    public static class AimPredictor
    {
        // Longer than any straight line on the table.
        private static float LookAhead => 4f * Table.Spec.HalfLength;

        // Sine of the cut angle below which a hit counts as dead straight and the cue ball just stops.
        private const float StraightHit = 0.001f;

        public static AimPrediction Predict(TableSimulation simulation, Vector2 direction)
        {
            BallState cue = simulation.GetBall(BallSet.Cue);
            var prediction = new AimPrediction { BallId = -1, ContactPosition = cue.Position };
            if (!cue.InPlay) return prediction;

            direction.Normalize();
            cue.Velocity = direction; // 1 m/s, so hit times are also distances
            Hit hit = FindFirstHit(simulation, cue);
            prediction.ContactPosition = cue.Position + direction * hit.Time;

            switch (hit.Kind)
            {
                case HitKind.Ball:
                    prediction.Hit = AimHit.Ball;
                    prediction.BallId = hit.OtherId;
                    FillBallHit(ref prediction, direction, simulation.GetBall(hit.OtherId).Position);
                    break;
                case HitKind.Cushion:
                    prediction.Hit = AimHit.Cushion;
                    prediction.CueDirection = Vector2.Reflect(direction, hit.Normal);
                    break;
                case HitKind.Pocket:
                    prediction.Hit = AimHit.Pocket;
                    break;
            }
            return prediction;
        }

        private static Hit FindFirstHit(TableSimulation simulation, in BallState cue)
        {
            var earliest = new Hit { Kind = HitKind.None, Time = LookAhead };
            HitFinder.CheckTable(cue, ref earliest);
            for (int id = 1; id < BallSet.Count; id++)
            {
                BallState ball = simulation.GetBall(id);
                if (!ball.InPlay) continue;

                ball.Velocity = Vector2.zero; // aim at where the ball is, even if it still moves
                HitFinder.CheckBalls(cue, ball, ref earliest);
            }
            return earliest;
        }

        // The object ball leaves along the line of centres. A sliding cue ball keeps only the rest of
        // its velocity, which is at 90 degrees to that: the tangent line.
        private static void FillBallHit(ref AimPrediction prediction, Vector2 direction, Vector2 target)
        {
            Vector2 lineOfCentres = (target - prediction.ContactPosition).normalized;
            float fullness = Mathf.Clamp01(Vector2.Dot(direction, lineOfCentres));
            Vector2 tangent = direction - lineOfCentres * fullness;

            prediction.ObjectDirection = lineOfCentres;
            prediction.HitFullness = fullness;
            prediction.CueDirection = tangent.magnitude > StraightHit ? tangent.normalized : Vector2.zero;
        }
    }
}
