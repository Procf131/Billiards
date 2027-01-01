using Billiards.Core;
using UnityEngine;

namespace Billiards.Simulation
{
    /// <summary>What the cloth does to one ball. Changes velocity and spin, never position.</summary>
    internal static class BallMotion
    {
        /// <summary>Spin change per unit of (offset x impulse) for a solid ball of mass 1: 1 / (2/5 R^2).</summary>
        public static float InverseInertia => 2.5f / (Table.Spec.BallRadius * Table.Spec.BallRadius);

        // A ball spinning on the spot can't change anything any more, so don't make the players wait for it.
        private const float SpotSpinDecayScale = 8f;

        public static bool IsMoving(in BallState ball)
        {
            return ball.Velocity.sqrMagnitude != 0f || ball.AngularVelocity.sqrMagnitude != 0f || BallFlight.IsAirborne(ball);
        }

        /// <summary>Skids until the contact point stops slipping, then rolls for the rest of the step.</summary>
        public static void ApplyCloth(ref BallState ball, in PhysicsParams p, float seconds)
        {
            DecaySideSpin(ref ball, p.SideSpinDecay * seconds);

            Vector2 slip = SlipVelocity(ball);
            float slipSpeed = slip.magnitude;
            float grip = p.SlidingFriction * p.Gravity;
            float timeToRoll = 2f * slipSpeed / (7f * grip);

            if (timeToRoll > 0f) Skid(ref ball, slip / slipSpeed, grip * Mathf.Min(timeToRoll, seconds));
            if (timeToRoll < seconds) Roll(ref ball, p, seconds - timeToRoll);
        }

        /// <summary>Velocity of the ball's lowest point over the cloth: v + w x (0, -R, 0).</summary>
        public static Vector2 SlipVelocity(in BallState ball)
        {
            Vector3 w = ball.AngularVelocity;
            return ball.Velocity + new Vector2(w.z, -w.x) * Table.Spec.BallRadius;
        }

        /// <summary>A short hard press against the cloth: skids at once by at most this much speed.</summary>
        public static void Rub(ref BallState ball, float maxSpeedChange)
        {
            Vector2 slip = SlipVelocity(ball);
            float slipSpeed = slip.magnitude;
            if (slipSpeed > 0f) Skid(ref ball, slip / slipSpeed, Mathf.Min(slipSpeed * 2f / 7f, maxSpeedChange));
        }

        private static void Skid(ref BallState ball, Vector2 slipDirection, float speedChange)
        {
            Vector2 impulse = -slipDirection * speedChange;
            Vector3 contact = Vector3.down * Table.Spec.BallRadius;

            ball.Velocity += impulse;
            ball.AngularVelocity += Vector3.Cross(contact, TableSpace.ToWorld(impulse)) * InverseInertia;
        }

        private static void Roll(ref BallState ball, in PhysicsParams p, float seconds)
        {
            float speed = ball.Velocity.magnitude;
            float newSpeed = speed - p.RollingFriction * p.Gravity * seconds;
            ball.Velocity = newSpeed > p.StopSpeed ? ball.Velocity * (newSpeed / speed) : Vector2.zero;

            // Rolling means zero slip, which fixes both horizontal spin axes.
            ball.AngularVelocity.x = ball.Velocity.y / Table.Spec.BallRadius;
            ball.AngularVelocity.z = -ball.Velocity.x / Table.Spec.BallRadius;
        }

        private static void DecaySideSpin(ref BallState ball, float amount)
        {
            Vector3 w = ball.AngularVelocity;
            bool spinsOnTheSpot = ball.Velocity.sqrMagnitude == 0f && w.x == 0f && w.z == 0f;
            if (spinsOnTheSpot) amount *= SpotSpinDecayScale;

            ball.AngularVelocity.y = Mathf.MoveTowards(w.y, 0f, amount);
        }
    }
}
