using Billiards.Core;
using Billiards.Rules;
using Billiards.Simulation;
using UnityEngine;

namespace Billiards.Game
{
    /// <summary>Questions about what lies where on the table. Indices are -1 for "nothing".</summary>
    internal static class TableQueries
    {
        // Clicking slightly beside a ball or pocket still counts.
        private const float ClickTolerance = 1.3f;

        public static int PocketAt(Vector2 point)
        {
            Pocket[] pockets = TableGeometry.Pockets;
            for (int i = 0; i < pockets.Length; i++)
            {
                if (Vector2.Distance(pockets[i].Center, point) <= pockets[i].Radius * ClickTolerance) return i;
            }
            return -1;
        }

        public static int LegalBallAt(TableSimulation simulation, IPoolRules rules, Vector2 point)
        {
            int ball = NearestLegalBall(simulation, rules, point, false);
            if (ball < 0) return -1;

            float distance = Vector2.Distance(simulation.GetBall(ball).Position, point);
            return distance <= TableSpec.BallRadius * ClickTolerance ? ball : -1;
        }

        /// <summary>A sensible direction to start aiming in: the nearest legal ball that nothing blocks, if there is one.</summary>
        public static Vector2 DirectionToNearestLegalBall(TableSimulation simulation, IPoolRules rules)
        {
            Vector2 cueBall = simulation.GetBall(BallSet.Cue).Position;
            int ball = NearestLegalBall(simulation, rules, cueBall, true);
            if (ball < 0) ball = NearestLegalBall(simulation, rules, cueBall, false);
            return ball < 0 ? Vector2.right : (simulation.GetBall(ball).Position - cueBall).normalized;
        }

        private static int NearestLegalBall(TableSimulation simulation, IPoolRules rules, Vector2 point, bool onlyReachable)
        {
            int nearest = -1;
            float nearestDistance = float.PositiveInfinity;
            for (int id = 1; id < BallSet.Count; id++)
            {
                BallState ball = simulation.GetBall(id);
                if (!ball.InPlay || !rules.IsLegalFirstContact(id)) continue;

                float distance = Vector2.Distance(ball.Position, point);
                if (distance >= nearestDistance || (onlyReachable && !IsReachable(simulation, ball))) continue;
                nearest = id;
                nearestDistance = distance;
            }
            return nearest;
        }

        private static bool IsReachable(TableSimulation simulation, BallState ball)
        {
            Vector2 cueBall = simulation.GetBall(BallSet.Cue).Position;
            return AimPredictor.Predict(simulation, ball.Position - cueBall).BallId == ball.Id;
        }
    }
}
