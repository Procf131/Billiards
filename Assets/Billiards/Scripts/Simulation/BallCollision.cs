using Billiards.Core;
using UnityEngine;

namespace Billiards.Simulation
{
    /// <summary>
    /// Two equal, smooth balls: they only push along the line of centres, and each keeps its spin.
    /// Real balls also rub a little (friction about 0.05), which "throws" the object ball a few degrees
    /// off that line. Left out on purpose: the aim guide would no longer show where the ball goes.
    /// </summary>
    internal static class BallCollision
    {
        /// <summary>Returns the closing speed along the line of centres.</summary>
        public static float Resolve(ref BallState a, ref BallState b, in PhysicsParams p)
        {
            Vector2 normal = (b.Position - a.Position).normalized;
            float closingSpeed = Vector2.Dot(a.Velocity - b.Velocity, normal);

            // Equal masses share the change of relative speed, half each.
            float restitution = TableSimulation.BounceFor(closingSpeed, p.BallRestitution);
            Vector2 impulse = normal * (0.5f * (1f + restitution) * closingSpeed);
            a.Velocity -= impulse;
            b.Velocity += impulse;
            return closingSpeed;
        }
    }
}
