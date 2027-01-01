using Billiards.Core;
using Billiards.Rules;
using Billiards.Simulation;
using UnityEngine;

namespace Billiards.Game
{
    /// <summary>Puts balls on the table: a fresh rack, or single balls back on their spots.</summary>
    internal static class RackSetup
    {
        public static IPoolRules CreateRules(GameMode mode, CallRule calls, int breakingPlayer)
        {
            switch (mode)
            {
                case GameMode.NineBall: return new NineBallRules(breakingPlayer);
                case GameMode.Snooker: return new SnookerRules(breakingPlayer);
                default: return new EightBallRules(breakingPlayer, calls);
            }
        }

        public static TableSimulation CreateRack(PhysicsParams physics, GameMode mode, int seed)
        {
            var simulation = new TableSimulation(physics);
            Vector2[] positions = RackBuilder.Build(mode, seed);
            for (int id = 0; id < positions.Length; id++) simulation.PlaceBall(id, positions[id]);
            return simulation;
        }

        /// <summary>Puts balls back on the table one after the other, in the order the referee gave.</summary>
        /// <param name="isCueBallInHand">Then the cue ball will be lifted anyway and is in nobody's way.</param>
        public static void Respot(TableSimulation simulation, GameMode mode, int[] balls, bool isCueBallInHand)
        {
            BallState cueBall = simulation.GetBall(BallSet.Cue);
            Vector2? obstacle = null;
            if (cueBall.InPlay && !isCueBallInHand) obstacle = cueBall.Position;

            // A ball can still be on the table, for example the last black after a foul that ties the frame.
            // It must not block its own spot.
            foreach (int ball in balls) simulation.RemoveBall(ball);

            foreach (int ball in balls)
            {
                Vector2 spot = Spotting.FindSpot(ball, mode, point => simulation.IsFree(point, BallSet.Cue), obstacle);
                simulation.PlaceBall(ball, spot);
            }
        }
    }
}
