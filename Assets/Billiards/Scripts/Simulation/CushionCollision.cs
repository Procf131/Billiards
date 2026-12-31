using Billiards.Core;
using UnityEngine;

namespace Billiards.Simulation
{
    /// <summary>
    /// Bounce off a cushion, after Han (2005), the model the simulator pooltool also uses.
    ///
    /// In words: the rubber nose is higher than the ball's centre, so it touches the ball on its upper
    /// front and pushes back and slightly down. That push is the bounce. At the same time the ball's
    /// surface rubs over the rubber: sideways (travel and side spin) and vertically (forward roll).
    /// Friction works against the rubbing, so it does two jobs. Side spin turns into sideways speed,
    /// which is why english changes the rebound angle. And most of the forward roll is taken off;
    /// otherwise the ball would leave with heavy backspin and die right in front of the cushion.
    /// </summary>
    internal static class CushionCollision
    {
        // The contact is this far above the ball's equator, as the sine and cosine of its angle.
        private static float NoseSin => (Table.Spec.CushionHeight - Table.Spec.BallRadius) / Table.Spec.BallRadius;
        private static readonly float NoseCos = Mathf.Sqrt(1f - NoseSin * NoseSin);

        /// <summary>
        /// Works for noses, facings and tips alike: <paramref name="normal"/> is the table direction
        /// from the contact to the ball. Returns the closing speed.
        /// </summary>
        public static float Resolve(ref BallState ball, Vector2 normal, in PhysicsParams p)
        {
            // From the contact point into the ball: away from the cushion and slightly down.
            Vector3 push = TableSpace.ToWorld(normal) * NoseCos + Vector3.down * NoseSin;
            Vector3 contact = -push * Table.Spec.BallRadius;
            Vector3 velocity = TableSpace.ToWorld(ball.Velocity);

            float closingSpeed = -Vector2.Dot(ball.Velocity, normal);
            float restitution = TableSimulation.BounceFor(closingSpeed, p.CushionRestitution);
            float bounce = (1f + restitution) * closingSpeed * NoseCos;

            // The rubbing velocity is whatever part of the contact point's velocity is not along the push.
            Vector3 slip = Vector3.ProjectOnPlane(velocity + Vector3.Cross(ball.AngularVelocity, contact), push);

            // 2/7 of the slip is the impulse that would stop the rubbing; the rubber may grip less than that.
            Vector3 friction = Vector3.ClampMagnitude(-slip * (2f / 7f), p.CushionFriction * bounce);

            // The vertical part of the impulse would make the ball hop; here the table keeps it down.
            ball.Velocity += TableSpace.ToTable(push * bounce + friction);
            ball.AngularVelocity += Vector3.Cross(contact, friction) * BallMotion.InverseInertia;
            return closingSpeed;
        }
    }
}
