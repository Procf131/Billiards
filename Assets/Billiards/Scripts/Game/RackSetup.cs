using System.Collections.Generic;
using Billiards.Core;
using Billiards.Rules;
using Billiards.Simulation;
using UnityEngine;

namespace Billiards.Game
{
    /// <summary>Puts balls on the table: a fresh rack, or single balls back on their spots.</summary>
    internal static class RackSetup
    {
        /// <summary>The level being played, or null outside challenge mode.</summary>
        public static ChallengeLevel LevelOf(MatchSettings settings)
        {
            return settings.Mode == GameMode.Challenge ? ChallengeCatalog.Levels[settings.Level] : null;
        }

        public static TableSpec TableFor(MatchSettings settings)
        {
            return LevelOf(settings)?.Spec ?? TableSpec.For(settings.Mode, settings.BigTable);
        }

        public static IPoolRules CreateRules(MatchSettings settings, int breakingPlayer)
        {
            switch (settings.Mode)
            {
                case GameMode.Challenge: return new ChallengeRules(LevelOf(settings));
                case GameMode.Sandbox: return new SandboxRules();
                case GameMode.NineBall: return new NineBallRules(breakingPlayer);
                case GameMode.Snooker: return new SnookerRules(breakingPlayer);
                default: return new EightBallRules(breakingPlayer, settings.Calls);
            }
        }

        public static TableSimulation CreateRack(PhysicsParams physics, MatchSettings settings, int seed)
        {
            var simulation = new TableSimulation(physics);
            ChallengeLevel level = LevelOf(settings);
            if (level != null)
            {
                foreach (KeyValuePair<int, Vector2> ball in level.Balls) simulation.PlaceBall(ball.Key, ball.Value);
                return simulation;
            }

            if (settings.Mode == GameMode.Sandbox) // one ball to start with, the player adds the rest
            {
                TableSpec table = TableFor(settings);
                simulation.PlaceBall(BallSet.Cue, table.CueSpot);
                simulation.PlaceBall(1, table.FootSpot);
                if (settings.WildBalls) MakeWild(simulation, settings.Mode, seed);
                return simulation;
            }

            Vector2[] positions = RackBuilder.Build(settings.Mode, seed, TableFor(settings));
            for (int id = 0; id < positions.Length; id++) simulation.PlaceBall(id, positions[id]);
            if (settings.WildBalls) MakeWild(simulation, settings.Mode, seed);
            return simulation;
        }

        /// <summary>Gives some balls something special. In the sandbox they are those of an 8-ball rack, wherever they lie.</summary>
        public static void MakeWild(TableSimulation simulation, GameMode mode, int seed)
        {
            if (mode == GameMode.Sandbox) mode = GameMode.EightBall;
            BallKind[] kinds = WildRack.Choose(mode, RackBuilder.Build(mode, seed, Table.Spec), seed);
            for (int id = 0; id < kinds.Length; id++) simulation.SetKind(id, kinds[id]);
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
