using Billiards.Core;
using UnityEngine;

namespace Billiards.Simulation
{
    /// <summary>
    /// How steep the cue has to be so that it passes over everything behind the cue ball. Seen from the side,
    /// the cue is a line that rises from the cue ball towards the butt and has to clear a point by some margin.
    /// All lengths in metres; <c>tip</c> is how far the tip hits off centre.
    /// </summary>
    internal static class CueClearance
    {
        // The cue as CueArt draws it: thin at the tip, thick at the butt.
        private const float CueLength = 1.45f;
        private const float TipRadius = 0.0067f;
        private const float CueTaper = 0.0078f;
        private const float SafetyGap = 0.004f;

        // Heights as CushionArt and RailArt draw them.
        private const float RailTop = 0.05f;
        private const float NoseRounding = 0.003f;

        /// <summary>Degrees the butt has to come up to clear the cushion and the wood behind the cue ball.</summary>
        public static float AngleOverRail(Vector2 cueBall, Vector2 aim, float tipHeight)
        {
            float toNose = DistanceToCushion(cueBall, aim, out float steepness);
            float toWood = toNose + Table.Spec.CushionDepth / steepness;
            float overNose = AngleOverEdge(toNose, Table.Spec.CushionHeight + NoseRounding, tipHeight);
            return Mathf.Max(overNose, AngleOverEdge(toWood, RailTop, tipHeight));
        }

        private static float AngleOverEdge(float behind, float height, float tipHeight)
        {
            if (behind > CueLength) return 0f;
            return AngleToPass(behind, height - Table.Spec.BallRadius, CueRadius(behind) + SafetyGap - tipHeight);
        }

        /// <summary>The same for balls behind the cue ball. Also names the one that needs most, or -1.</summary>
        public static float AngleOverBalls(TableSimulation table, Vector2 aim, Vector2 tip, out int ballInTheWay)
        {
            Vector2 cueBall = table.GetBall(BallSet.Cue).Position;
            var right = new Vector2(aim.y, -aim.x);
            float steepest = 0f;
            ballInTheWay = -1;

            for (int id = 1; id < BallSet.Count; id++)
            {
                BallState ball = table.GetBall(id);
                if (!ball.InPlay) continue;

                float behind = Vector2.Dot(cueBall - ball.Position, aim);
                if (behind <= 0f || behind > CueLength) continue;

                // A ball beside the cue only needs as much height as the round shapes demand.
                float beside = Vector2.Dot(ball.Position - cueBall, right) - tip.x;
                float gap = Table.Spec.BallRadius + CueRadius(behind) + SafetyGap;
                if (Mathf.Abs(beside) >= gap) continue;

                float above = Mathf.Sqrt(gap * gap - beside * beside);
                float angle = AngleToPass(behind, 0f, above - tip.y);
                if (angle <= steepest) continue;
                steepest = angle;
                ballInTheWay = id;
            }
            return steepest;
        }

        /// <summary>
        /// Degrees a line through the cue ball's centre has to rise to pass a point at the given clearance.
        /// The point is given by how far it is behind the cue ball and how far above its centre.
        /// </summary>
        private static float AngleToPass(float behind, float above, float clearance)
        {
            float distance = Mathf.Sqrt(behind * behind + above * above);
            float upToPoint = Mathf.Atan2(above, behind);
            float pastPoint = Mathf.Asin(Mathf.Clamp(clearance / distance, -1f, 1f));
            return (upToPoint + pastPoint) * Mathf.Rad2Deg;
        }

        private static float CueRadius(float distanceFromTip)
        {
            return TipRadius + CueTaper * distanceFromTip;
        }

        /// <summary>
        /// Along the cue, from the cue ball's centre back to the cushion nose. Steepness is 1 when the cue
        /// crosses the cushion square on and gets smaller the flatter it crosses.
        /// </summary>
        public static float DistanceToCushion(Vector2 cueBall, Vector2 aim, out float steepness)
        {
            float alongX = DistanceOnAxis(cueBall.x, -aim.x, Table.Spec.HalfLength);
            float alongY = DistanceOnAxis(cueBall.y, -aim.y, Table.Spec.HalfWidth);
            steepness = Mathf.Abs(alongX < alongY ? aim.x : aim.y);
            return Mathf.Min(alongX, alongY);
        }

        private static float DistanceOnAxis(float position, float towards, float halfSize)
        {
            if (Mathf.Abs(towards) < 0.0001f) return float.PositiveInfinity;
            return (halfSize - position * Mathf.Sign(towards)) / Mathf.Abs(towards);
        }
    }
}
