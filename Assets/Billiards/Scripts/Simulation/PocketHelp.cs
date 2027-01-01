using Billiards.Core;
using UnityEngine;

namespace Billiards.Simulation
{
    /// <summary>
    /// A magnet in a pocket, for one shot. A ball that comes close while moving towards the pocket is turned
    /// towards its centre, and the jaws swallow the bounce, so what would rattle out drops. The default value
    /// helps nobody.
    /// </summary>
    internal readonly struct PocketHelp
    {
        private const int AllPockets = -1;

        // Share of the way to the perfect direction that a ball turns in one step of a millisecond.
        private const float TurnPerStep = 0.08f;

        private readonly int pocket;
        private readonly float scale;

        public PocketHelp(int pocket, float scale)
        {
            this.pocket = pocket;
            this.scale = scale;
        }

        public bool IsActive => scale > 1f;

        /// <summary>Call once per step for a moving ball.</summary>
        public void Pull(ref BallState ball)
        {
            if (!IsNear(ball.Position, out Vector2 toPocket)) return;
            if (Vector2.Dot(ball.Velocity, toPocket) <= 0f) return;

            Vector2 wanted = toPocket.normalized * ball.Velocity.magnitude;
            ball.Velocity = Vector2.Lerp(ball.Velocity, wanted, TurnPerStep);
        }

        /// <summary>True if this place is within reach of a helped pocket: its enlarged hole plus the jaws around it.</summary>
        public bool IsNear(Vector2 position, out Vector2 toPocket)
        {
            toPocket = default;
            if (!IsActive) return false;

            Pocket[] pockets = Table.Geometry.Pockets;
            for (int i = 0; i < pockets.Length; i++)
            {
                if (pocket != AllPockets && pocket != i) continue;

                toPocket = pockets[i].Center - position;
                float reach = pockets[i].Radius * scale + Table.Spec.BallDiameter;
                if (toPocket.sqrMagnitude < reach * reach) return true;
            }
            return false;
        }
    }
}
