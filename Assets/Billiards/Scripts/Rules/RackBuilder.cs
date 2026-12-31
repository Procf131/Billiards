using Billiards.Core;
using UnityEngine;

namespace Billiards.Rules
{
    /// <summary>Starting positions of the balls. The same seed always gives the same rack.</summary>
    public static class RackBuilder
    {
        // Slots are numbered row by row from the apex.
        // Triangle: 0 | 1 2 | 3 4 5 | 6 7 8 9 | 10 11 12 13 14.  Diamond: 0 | 1 2 | 3 4 5 | 6 7 | 8.
        private static readonly int[] TriangleRows = { 1, 2, 3, 4, 5 };
        private static readonly int[] DiamondRows = { 1, 2, 3, 2, 1 };
        private const int ApexSlot = 0;
        private const int MoneyBallSlot = 4;
        private const int BackCornerA = 10;
        private const int BackCornerB = 14;

        // The gap keeps balls from overlapping at the start; the jitter makes every break play out differently.
        // Two neighbours can close in by 2 * sqrt(2) * Jitter, which must stay below the gap.
        private static float Spacing => Table.Spec.BallDiameter * 1.0006f;
        private static float Jitter => Table.Spec.BallDiameter * 0.0001f;

        /// <summary>Table-space positions indexed by ball id: 16 for 8-ball, 10 for 9-ball.</summary>
        public static Vector2[] Build(GameMode mode, int seed)
        {
            var random = new System.Random(seed);

            // The foot spot belongs to the front ball of the triangle, but to the centre ball of the diamond.
            return mode == GameMode.NineBall
                ? Place(NineBallOrder(random), DiamondRows, 2, random)
                : Place(EightBallOrder(random), TriangleRows, 0, random);
        }

        private static Vector2[] Place(int[] ballInSlot, int[] rowSizes, int rowOnFootSpot, System.Random random)
        {
            var positions = new Vector2[ballInSlot.Length + 1];
            positions[BallSet.Cue] = Table.Spec.CueSpot;

            float rowDepth = Spacing * Mathf.Sqrt(3f) * 0.5f;
            int slot = 0;
            for (int row = 0; row < rowSizes.Length; row++)
            {
                float firstY = -(rowSizes[row] - 1) * 0.5f * Spacing;
                for (int i = 0; i < rowSizes[row]; i++)
                {
                    var offset = new Vector2((row - rowOnFootSpot) * rowDepth, firstY + i * Spacing);
                    positions[ballInSlot[slot]] = Table.Spec.FootSpot + offset + RandomJitter(random);
                    slot++;
                }
            }
            return positions;
        }

        /// <summary>Eight in the centre, one solid and one stripe in the back corners, the rest random.</summary>
        private static int[] EightBallOrder(System.Random random)
        {
            int[] order = { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15 };

            // Reshuffling until the corners are mixed keeps every legal rack equally likely.
            do
            {
                Shuffle(order, random);
                MoveBall(order, BallSet.Eight, MoneyBallSlot);
            }
            while (BallSet.GroupOf(order[BackCornerA]) == BallSet.GroupOf(order[BackCornerB]));
            return order;
        }

        /// <summary>One at the apex, nine in the centre, the rest random.</summary>
        private static int[] NineBallOrder(System.Random random)
        {
            int[] order = { 1, 2, 3, 4, 5, 6, 7, 8, 9 };
            Shuffle(order, random);
            MoveBall(order, 1, ApexSlot);
            MoveBall(order, BallSet.Nine, MoneyBallSlot);
            return order;
        }

        private static void Shuffle(int[] items, System.Random random)
        {
            for (int i = items.Length - 1; i > 0; i--)
            {
                Swap(items, i, random.Next(i + 1));
            }
        }

        private static void MoveBall(int[] order, int ballId, int slot)
        {
            Swap(order, System.Array.IndexOf(order, ballId), slot);
        }

        private static void Swap(int[] items, int a, int b)
        {
            int temp = items[a];
            items[a] = items[b];
            items[b] = temp;
        }

        private static Vector2 RandomJitter(System.Random random)
        {
            float x = (float)random.NextDouble() * 2f - 1f;
            float y = (float)random.NextDouble() * 2f - 1f;
            return new Vector2(x, y) * Jitter;
        }
    }
}
