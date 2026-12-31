using Billiards.Core;
using UnityEngine;

namespace Billiards.Simulation
{
    /// <summary>
    /// Two equal balls. The push goes along the line of centres; that alone decides relaxed play.
    /// With BallFriction the surfaces also rub: a cut or side spin then "throws" the object ball a few degrees
    /// off that line. It is off by default, because the aim guide would no longer show where the ball goes.
    /// </summary>
    internal static class BallCollision
    {
        // Friction against rubbing speed as measured by Alciatore (TP A.14): 0.118 for a slow rub, 0.01 for a fast one.
        private const float FastRubShare = 0.084f;
        private const float RubSpeedFalloff = 1.088f;

        /// <summary>Returns the closing speed along the line of centres.</summary>
        public static float Resolve(ref BallState a, ref BallState b, in PhysicsParams p)
        {
            Vector2 normal = (b.Position - a.Position).normalized;
            float closingSpeed = Vector2.Dot(a.Velocity - b.Velocity, normal);

            // Equal masses share the change of relative speed, half each.
            float restitution = TableSimulation.BounceFor(closingSpeed, p.BallRestitution);
            float push = 0.5f * (1f + restitution) * closingSpeed;
            a.Velocity -= normal * push;
            b.Velocity += normal * push;

            if (p.BallFriction > 0f) Rub(ref a, ref b, normal, push, p);
            return closingSpeed;
        }

        /// <summary>Friction while the balls are pressed together with the given push (from a to b).</summary>
        public static void Rub(ref BallState a, ref BallState b, Vector2 normal, float push, in PhysicsParams p)
        {
            // How fast the surface of a slides over the surface of b where they touch.
            Vector3 towardsB = TableSpace.ToWorld(normal);
            Vector3 contact = towardsB * Table.Spec.BallRadius;
            Vector3 slip = TableSpace.ToWorld(a.Velocity - b.Velocity)
                + Vector3.Cross(a.AngularVelocity + b.AngularVelocity, contact);
            slip = Vector3.ProjectOnPlane(slip, towardsB);
            float slipSpeed = slip.magnitude;
            if (slipSpeed == 0f) return;

            // 1/7 of the slip stops the rubbing completely: both balls move and both spin.
            float friction = p.BallFriction * (FastRubShare + (1f - FastRubShare) * Mathf.Exp(-RubSpeedFalloff * slipSpeed));
            Vector3 rub = slip * Mathf.Min(1f / 7f, friction * push / slipSpeed);

            // The vertical part would lift one ball a little; the table keeps both down, so it only spins them.
            a.Velocity -= TableSpace.ToTable(rub);
            b.Velocity += TableSpace.ToTable(rub);
            Vector3 spin = Vector3.Cross(contact, rub) * BallMotion.InverseInertia;
            a.AngularVelocity -= spin;
            b.AngularVelocity -= spin;
        }
    }
}
