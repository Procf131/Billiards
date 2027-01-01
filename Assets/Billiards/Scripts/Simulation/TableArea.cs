using System.Collections.Generic;
using Billiards.Core;
using UnityEngine;

namespace Billiards.Simulation
{
    /// <summary>Questions about a place on the table in play.</summary>
    internal static class TableArea
    {
        // The back of a pocket is as high as the wooden rail. A ball that flies lower than that runs into it.
        private const float BackOfPocket = 0.05f;
        private const float FarFromPockets = 0.1f; // further in than this no pocket reaches

        /// <summary>True if a ball centred here lies inside the cushion noses and clear of the pocket holes.</summary>
        public static bool HasRoomForABall(Vector2 position)
        {
            if (Mathf.Abs(position.x) > Table.Spec.HalfLength - Table.Spec.BallRadius) return false;
            if (Mathf.Abs(position.y) > Table.Spec.HalfWidth - Table.Spec.BallRadius) return false;

            foreach (Pocket pocket in Table.Geometry.Pockets)
            {
                if (IsWithin(position, pocket.Center, pocket.Radius + Table.Spec.BallRadius)) return false;
            }
            return true;
        }

        public static bool IsPastTheNose(Vector2 position)
        {
            return Mathf.Abs(position.x) > Table.Spec.HalfLength || Mathf.Abs(position.y) > Table.Spec.HalfWidth;
        }

        /// <summary>
        /// Height of the table at a point: cloth, cushion or wood. False over a pocket and beside the table, where
        /// nothing can stand.
        /// </summary>
        public static bool TrySurfaceAt(Vector2 point, out float height)
        {
            TableSpec spec = Table.Spec;
            float past = Mathf.Max(Mathf.Abs(point.x) - spec.HalfLength, Mathf.Abs(point.y) - spec.HalfWidth);
            height = past <= 0f ? 0f : Mathf.Lerp(spec.CushionHeight, BackOfPocket, past / spec.CushionDepth);
            if (past > spec.CushionDepth + spec.RailWidth) return false;
            return past < -FarFromPockets || !IsOverPocket(point);
        }

        private static bool IsOverPocket(Vector2 point)
        {
            IReadOnlyList<Pocket> pockets = Table.Geometry.Pockets;
            for (int i = 0; i < pockets.Count; i++)
            {
                if (IsWithin(point, pockets[i].Center, pockets[i].Radius)) return true;
            }
            return false;
        }

        /// <summary>A flying ball has crossed the edge of the table at this pocket or its rim, too low to get out again.</summary>
        public static bool HitsTheBackOf(in Pocket pocket, in BallState ball)
        {
            float clipsTheRim = BackOfPocket + Table.Spec.BallRadius * 0.5f;
            return ball.Height < clipsTheRim && IsPastTheNose(ball.Position) && IsWithin(ball.Position, pocket.Center, pocket.Radius + Table.Spec.BallRadius);
        }

        /// <summary>False if the ball is behind the cushions or has broken numbers: every comparison with NaN is false.</summary>
        public static bool IsSane(in BallState ball)
        {
            return Mathf.Abs(ball.Position.x) <= Table.Spec.HalfLength + Table.Spec.CushionDepth
                && Mathf.Abs(ball.Position.y) <= Table.Spec.HalfWidth + Table.Spec.CushionDepth
                && ball.Velocity.sqrMagnitude < float.MaxValue
                && ball.AngularVelocity.sqrMagnitude < float.MaxValue;
        }

        public static int NearestPocket(Vector2 position)
        {
            Pocket[] pockets = Table.Geometry.Pockets;
            int nearest = 0;
            for (int i = 1; i < pockets.Length; i++)
            {
                float distance = (pockets[i].Center - position).sqrMagnitude;
                if (distance < (pockets[nearest].Center - position).sqrMagnitude) nearest = i;
            }
            return nearest;
        }

        public static bool IsWithin(Vector2 a, Vector2 b, float distance)
        {
            return (a - b).sqrMagnitude <= distance * distance;
        }
    }
}
