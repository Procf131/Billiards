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

        public static int BallAt(TableSimulation simulation, Vector2 point, System.Func<int, bool> isWanted, bool includeWhite = false)
        {
            const float reach = 1.4f; // balls are small targets for a mouse
            for (int id = includeWhite ? BallSet.Cue : BallSet.Cue + 1; id < BallSet.Count; id++)
            {
                BallState ball = simulation.GetBall(id);
                if (ball.InPlay && (ball.Position - point).magnitude < Table.Spec.BallRadius * reach && isWanted(id)) return id;
            }
            return -1;
        }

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
            Vector2 cueBall = CueBallOrSpot(simulation);
            int ball = NearestLegalBall(simulation, rules, cueBall, true);
            if (ball < 0) ball = NearestLegalBall(simulation, rules, cueBall, false);
            return ball < 0 ? Vector2.right : (simulation.GetBall(ball).Position - cueBall).normalized;
        }

        /// <summary>The cue ball, or while it is off the table the spot it will be played from.</summary>
        public static Vector2 CueBallOrSpot(TableSimulation simulation)
        {
            BallState cueBall = simulation.GetBall(BallSet.Cue);
            return cueBall.InPlay ? cueBall.Position : Table.Spec.CueSpot;
        }

        /// <summary>Middle of the moving balls, fast ones counting more. The cue ball if nothing moves.</summary>
        public static Vector2 CentreOfAction(TableSimulation simulation)
        {
            Vector2 sum = Vector2.zero;
            float weight = 0f;
            for (int id = 0; id < BallSet.Count; id++)
            {
                BallState ball = simulation.GetBall(id);
                if (!ball.InPlay) continue;
                float speed = ball.Velocity.magnitude;
                sum += ball.Position * speed;
                weight += speed;
            }
            return weight > 0f ? sum / weight : simulation.GetBall(BallSet.Cue).Position;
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
