using Billiards.Core;
using UnityEngine;

namespace Billiards.Simulation
{
    /// <summary>Questions about a place on the table in play.</summary>
    internal static class TableArea
    {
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
