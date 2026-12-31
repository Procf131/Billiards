using Billiards.Core;
using Billiards.Rules;
using Billiards.Simulation;
using UnityEngine;

namespace Billiards.Game
{
    /// <summary>Puts balls on the table: a fresh rack, or a single ball back on its spot.</summary>
    internal static class RackSetup
    {
        private const float SearchStep = 0.0001f; // fine enough that the spotted ball ends up touching its neighbour
        private const float CueBallGap = 0.002f;

        public static IPoolRules CreateRules(MatchSettings settings, int breakingPlayer)
        {
            if (settings.Mode == GameMode.NineBall) return new NineBallRules(breakingPlayer);
            return new EightBallRules(breakingPlayer, settings.CallShots);
        }

        public static TableSimulation CreateRack(PhysicsParams physics, GameMode mode, int seed)
        {
            var simulation = new TableSimulation(physics);
            Vector2[] positions = RackBuilder.Build(mode, seed);
            for (int id = 0; id < positions.Length; id++) simulation.PlaceBall(id, positions[id]);
            return simulation;
        }

        /// <summary>
        /// Where a ball goes that must return to the table (WPA 1.5): the foot spot, else as close behind it
        /// as possible, else as close in front of it as possible.
        /// </summary>
        public static Vector2 FindSpot(TableSimulation simulation)
        {
            if (TryFindSpot(simulation, Vector2.right, out Vector2 spot)) return spot;
            TryFindSpot(simulation, Vector2.left, out spot);
            return spot;
        }

        private static bool TryFindSpot(TableSimulation simulation, Vector2 direction, out Vector2 spot)
        {
            spot = TableSpec.FootSpot;
            for (float distance = 0f; Mathf.Abs(spot.x) < TableSpec.HalfLength; distance += SearchStep)
            {
                spot = TableSpec.FootSpot + direction * distance;
                if (simulation.IsFree(spot) && !IsTooCloseToCueBall(simulation, spot)) return true;
            }
            return false;
        }

        // Object balls may touch the spotted ball, the cue ball may not.
        private static bool IsTooCloseToCueBall(TableSimulation simulation, Vector2 spot)
        {
            BallState cueBall = simulation.GetBall(BallSet.Cue);
            return cueBall.InPlay && Vector2.Distance(cueBall.Position, spot) < TableSpec.BallDiameter + CueBallGap;
        }
    }
}
