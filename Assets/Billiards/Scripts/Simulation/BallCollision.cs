using Billiards.Core;
using UnityEngine;

namespace Billiards.Simulation
{
    /// <summary>
    /// Two balls of the same size. The push goes along the line of centres; that alone decides relaxed play. If one of them
    /// jumps, that line is tilted, so a ball that clips another one's top is thrown up by it.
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
            Vector3 normal = (BallFlight.Centre(b) - BallFlight.Centre(a)).normalized;
            float closingSpeed = Vector3.Dot(BallFlight.Velocity(a) - BallFlight.Velocity(b), normal);

            // Equal masses share the change of relative speed, half each; a heavier ball changes less.
            float weightA = SpecialBalls.InverseMass(a);
            float weightB = SpecialBalls.InverseMass(b);
            float restitution = TableSimulation.BounceFor(closingSpeed, p.BallRestitution);
            float push = (1f + restitution) * closingSpeed / (weightA + weightB);
            BallFlight.Push(ref a, normal * (-push * weightA));
            BallFlight.Push(ref b, normal * (push * weightB));

            if (p.BallFriction > 0f) Rub(ref a, ref b, normal, push, p);
            return closingSpeed;
        }

        /// <summary>Friction while the balls are pressed together with the given push (from a to b).</summary>
        public static void Rub(ref BallState a, ref BallState b, Vector3 normal, float push, in PhysicsParams p)
        {
            // How fast the surface of a slides over the surface of b where they touch.
            Vector3 contact = normal * Table.Spec.BallRadius;
            Vector3 slip = TableSpace.ToWorld(a.Velocity - b.Velocity)
                + Vector3.Cross(a.AngularVelocity + b.AngularVelocity, contact);
            slip = Vector3.ProjectOnPlane(slip, normal);
            float slipSpeed = slip.magnitude;
            if (slipSpeed == 0f) return;

            // For two equal balls 1/7 of the slip stops the rubbing completely: both move and both spin.
            float weightA = SpecialBalls.InverseMass(a);
            float weightB = SpecialBalls.InverseMass(b);
            float fullStop = 2f / (7f * (weightA + weightB));
            float friction = p.BallFriction * (FastRubShare + (1f - FastRubShare) * Mathf.Exp(-RubSpeedFalloff * slipSpeed));
            Vector3 rub = slip * Mathf.Min(fullStop, friction * push / slipSpeed);

            // The vertical part would lift one ball a little; the table keeps both down, so it only spins them.
            a.Velocity -= TableSpace.ToTable(rub) * weightA;
            b.Velocity += TableSpace.ToTable(rub) * weightB;
            Vector3 spin = Vector3.Cross(contact, rub) * BallMotion.InverseInertia;
            a.AngularVelocity -= spin * weightA;
            b.AngularVelocity -= spin * weightB;
        }
    }
}
