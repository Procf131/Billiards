using System;
using Billiards.Core;
using UnityEngine;

namespace Billiards.Tests.Simulation
{
    /// <summary>Hand-built racks with tiny random gaps, so every seed breaks differently.</summary>
    internal static class Racks
    {
        private static readonly int[] Triangle = { 1, 2, 3, 4, 5 };
        private static readonly int[] Diamond = { 1, 2, 3, 2, 1 };

        /// <summary>All 15 object balls. Seed 0 is a perfect rack: every ball touches its neighbours exactly.</summary>
        public static void PlaceEightBall(TestTable table, int seed)
        {
            Place(table, Triangle, seed);
        }

        /// <summary>Balls 1-9 only; 10-15 stay off the table.</summary>
        public static void PlaceNineBall(TestTable table, int seed)
        {
            Place(table, Diamond, seed);
        }

        public static void Break(TestTable table, int seed, float speed)
        {
            var random = new System.Random(seed);
            var from = Table.Spec.CueSpot + new Vector2(0f, Between(random, -0.15f, 0.15f));
            table.Shoot(from, Table.Spec.FootSpot - from, speed);
        }

        private static void Place(TestTable table, int[] ballsPerRow, int seed)
        {
            var random = new System.Random(seed);
            float maxGap = seed == 0 ? 0f : 0.0002f;
            float spacing = Table.Spec.BallDiameter + maxGap * 1.5f;
            float rowStep = spacing * Mathf.Sqrt(3f) * 0.5f;
            int id = 1;

            for (int row = 0; row < ballsPerRow.Length; row++)
            {
                for (int i = 0; i < ballsPerRow[row]; i++)
                {
                    float y = (i - (ballsPerRow[row] - 1) * 0.5f) * spacing;
                    var jitter = new Vector2(Between(random, -maxGap, maxGap), Between(random, -maxGap, maxGap)) * 0.5f;
                    table.Simulation.PlaceBall(id++, Table.Spec.FootSpot + new Vector2(row * rowStep, y) + jitter);
                }
            }
        }

        private static float Between(System.Random random, float min, float max)
        {
            return min + (max - min) * (float)random.NextDouble();
        }
    }
}
