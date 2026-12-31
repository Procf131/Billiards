using Billiards.Core;
using Billiards.Rules;
using Billiards.Simulation;
using UnityEngine;

namespace Billiards.Game
{
    /// <summary>Questions about what lies where on the table. Indices are -1 for "nothing".</summary>
    internal static class TableQueries
    {
        // Clicking slightly beside a pocket still counts.
        private const float ClickTolerance = 1.3f;

        public static int PocketAt(Vector2 point)
        {
            Pocket[] pockets = Table.Geometry.Pockets;
            for (int i = 0; i < pockets.Length; i++)
            {
                if (Vector2.Distance(pockets[i].Center, point) <= pockets[i].Radius * ClickTolerance) return i;
            }
            return -1;
        }

        /// <summary>The pocket a shot comes closest to: along the path of the ball it hits, or of the cue ball.</summary>
        public static int PocketAimedAt(TableSimulation simulation, AimPrediction aim, Vector2 aimDirection)
        {
            return aim.Hit == AimHit.Ball
                ? PocketAlong(simulation.GetBall(aim.BallId).Position, aim.ObjectDirection)
                : PocketAlong(simulation.GetBall(BallSet.Cue).Position, aimDirection);
        }

        /// <summary>The pocket with the smallest angle to a direction. There always is one.</summary>
        public static int PocketAlong(Vector2 from, Vector2 direction)
        {
            Pocket[] pockets = Table.Geometry.Pockets;
            int best = 0;
            for (int i = 1; i < pockets.Length; i++)
            {
                if (Vector2.Angle(direction, pockets[i].Center - from) < Vector2.Angle(direction, pockets[best].Center - from)) best = i;
            }
            return best;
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
