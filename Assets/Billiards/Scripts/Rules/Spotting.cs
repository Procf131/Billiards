using System;
using Billiards.Core;
using UnityEngine;

namespace Billiards.Rules
{
    /// <summary>
    /// Finds the place for a ball that has to return to the table. The game, the computer and the snooker
    /// referee all ask here, so they always agree.
    /// </summary>
    public static class Spotting
    {
        private const float SearchStep = 0.0001f; // fine enough that the ball ends up right next to its neighbour
        private const float CueBallGap = 0.002f;

        /// <summary>
        /// Pool (WPA 1.5): the foot spot, else as close behind it as possible, else as close in front of it.
        /// Snooker (WPBSA 3.7): the ball's own spot, else the most valuable free spot, else as close to its own
        /// spot as possible towards the top cushion, else on the other side of it.
        /// </summary>
        /// <param name="isFree">True if a ball centred here touches no other ball.</param>
        /// <param name="cueBall">Null while the cue ball is in hand: then it is in nobody's way.</param>
        public static Vector2 FindSpot(int ballId, GameMode mode, Func<Vector2, bool> isFree, Vector2? cueBall)
        {
            TableSpec table = mode == GameMode.Snooker ? TableSpec.Snooker : Table.Spec; // pool is played on two sizes
            Vector2 ownSpot = mode == GameMode.Snooker ? SnookerSet.SpotOf(ballId) : table.FootSpot;
            if (IsAvailable(ownSpot, isFree, cueBall, table)) return ownSpot;

            if (mode == GameMode.Snooker)
            {
                for (int colour = SnookerSet.Black; colour >= SnookerSet.Yellow; colour--)
                {
                    Vector2 spot = SnookerSet.SpotOf(colour);
                    if (IsAvailable(spot, isFree, cueBall, table)) return spot;
                }
            }

            return SearchAlong(Vector2.right, ownSpot, isFree, cueBall, table)
                ?? SearchAlong(Vector2.left, ownSpot, isFree, cueBall, table)
                ?? ownSpot;
        }

        /// <summary>Object balls may lie as close as they like, but the cue ball keeps a visible gap.</summary>
        internal static bool IsAvailable(Vector2 spot, Func<Vector2, bool> isFree, Vector2? cueBall, TableSpec table)
        {
            bool isClearOfCueBall = cueBall == null
                || Vector2.Distance(cueBall.Value, spot) >= table.BallDiameter + CueBallGap;
            return isClearOfCueBall && isFree(spot);
        }

        private static Vector2? SearchAlong(
            Vector2 direction, Vector2 start, Func<Vector2, bool> isFree, Vector2? cueBall, TableSpec table)
        {
            float limit = table.HalfLength - table.BallRadius;
            Vector2 spot = start;
            while (Mathf.Abs(spot.x) <= limit)
            {
                if (IsAvailable(spot, isFree, cueBall, table)) return spot;
                spot += direction * SearchStep;
            }
            return null;
        }
    }
}
