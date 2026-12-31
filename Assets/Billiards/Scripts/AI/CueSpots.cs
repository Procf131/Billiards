using System.Collections.Generic;
using Billiards.Core;
using Billiards.Simulation;
using UnityEngine;

namespace Billiards.AI
{
    /// <summary>Where the computer considers putting the cue ball down when it has ball in hand.</summary>
    public static class CueSpots
    {
        // Stay a millimetre inside the legal area, so rounding never makes the game move or refuse the ball.
        private const float Inset = 0.001f;

        /// <summary>
        /// A grid at the head end of the area. Its spots are more than two ball diameters apart, so one object
        /// ball can block only one of them, and there are more spots than balls that ever get there.
        /// </summary>
        public static IEnumerable<Vector2> Grid(BallInHand right)
        {
            // Anywhere on the table is far too much to try out; shots with that freedom place the ball behind
            // their target instead and need the grid only as a last resort.
            BallInHand area = right == BallInHand.Anywhere ? BallInHand.BehindHeadString : right;
            TableSpec table = Table.Spec;
            float step = 2.1f * table.BallDiameter;
            int rows = Mathf.FloorToInt(table.HalfWidth / step);
            for (float x = table.HeadStringX - Inset; x > -table.HalfLength; x -= step)
            {
                for (int row = -rows; row <= rows; row++)
                {
                    var spot = new Vector2(x, row * step);
                    if (IsInArea(spot, area)) yield return spot;
                }
            }
        }

        /// <summary>True when the cue ball may be put here and touches nothing.</summary>
        public static bool IsAllowed(TableSimulation table, Vector2 spot, BallInHand right)
        {
            return IsInArea(spot, right) && table.IsFree(spot, BallSet.Cue);
        }

        private static bool IsInArea(Vector2 spot, BallInHand area)
        {
            return Vector2.Distance(Table.Spec.ClampToArea(spot, area, Inset), spot) < 0.0001f;
        }
    }
}
