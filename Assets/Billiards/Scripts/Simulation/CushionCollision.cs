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
        /// <summary>
        /// Works for noses, facings and tips alike: <paramref name="normal"/> is the table direction
        /// from the contact to the ball. Returns the closing speed.
        /// </summary>
        public static float Resolve(ref BallState ball, Vector2 normal, in PhysicsParams p)
        {
            // From the contact point into the ball: away from the cushion and slightly down.
            FindContact(ball, out float noseSin, out float noseCos);
            Vector3 push = TableSpace.ToWorld(normal) * noseCos + Vector3.down * noseSin;
            Vector3 contact = -push * Table.Spec.BallRadius;
            Vector3 velocity = BallFlight.Velocity(ball);

            float closingSpeed = -Vector2.Dot(ball.Velocity, normal);
            float restitution = TableSimulation.BounceFor(closingSpeed, p.CushionRestitution);
            float bounce = (1f + restitution) * closingSpeed * noseCos + (1f + restitution) * ball.RiseSpeed * noseSin;

            // The rubbing velocity is whatever part of the contact point's velocity is not along the push.
            Vector3 slip = Vector3.ProjectOnPlane(velocity + Vector3.Cross(ball.AngularVelocity, contact), push);

            // 2/7 of the slip is the impulse that would stop the rubbing; the rubber may grip less than that.
            Vector3 friction = Vector3.ClampMagnitude(-slip * (2f / 7f), p.CushionFriction * bounce);

            // A ball on the cloth stays down: the push from above holds it there.
            Vector3 impulse = push * bounce + friction;
            if (!BallFlight.IsAirborne(ball)) impulse.y = 0f;
            BallFlight.Push(ref ball, impulse);
            ball.AngularVelocity += Vector3.Cross(contact, friction) * BallMotion.InverseInertia;
            return closingSpeed;
        }

        /// <summary>False if a jumping ball is moving up and over the nose instead of against it.</summary>
        public static bool Presses(in BallState ball, Vector2 normal)
        {
            FindContact(ball, out float noseSin, out float noseCos);
            return ball.RiseSpeed * noseSin - Vector2.Dot(ball.Velocity, normal) * noseCos > 0f;
        }

        // The nose touches the ball this far above its equator, as the sine and cosine of the angle. For a ball
        // that jumps the nose is lower, in the end below the equator: then the push lifts the ball over the rail.
        private static void FindContact(in BallState ball, out float noseSin, out float noseCos)
        {
            float radius = Table.Spec.BallRadius;
            noseSin = Mathf.Clamp((Table.Spec.CushionHeight - radius - ball.Height) / radius, -1f, 1f);
            noseCos = Mathf.Sqrt(1f - noseSin * noseSin);
        }
    }
}
