using Billiards.Core;
using UnityEngine;

namespace Billiards.Simulation
{
    /// <summary>What the cue and the cloth do to one ball. Changes velocity and spin, never position.</summary>
    internal static class BallMotion
    {
        /// <summary>Spin change per unit of (offset x impulse) for a solid ball of mass 1: 1 / (2/5 R^2).</summary>
        public const float InverseInertia = 2.5f / (TableSpec.BallRadius * TableSpec.BallRadius);

        // Tip offset 1 means the cue hits half a radius off centre; further out a real tip slips off.
        private const float MaxTipOffset = 0.5f * TableSpec.BallRadius;

        // A ball spinning on the spot can't change anything any more, so don't make the players wait for it.
        private const float SpotSpinDecayScale = 8f;

        public static bool IsMoving(in BallState ball)
        {
            return ball.Velocity.sqrMagnitude != 0f || ball.AngularVelocity.sqrMagnitude != 0f;
        }

        public static void Strike(ref BallState ball, in CueStrike strike)
        {
            Vector2 direction = strike.Direction.normalized;
            Vector2 tip = Vector2.ClampMagnitude(strike.TipOffset, 1f) * MaxTipOffset;

            // Contact point across the shot line, as the shooter sees it. Its depth along the shot line
            // is parallel to the impulse, so it adds no spin.
            var right = new Vector3(direction.y, 0f, -direction.x);
            Vector3 contact = right * tip.x + Vector3.up * tip.y;

            ball.Velocity = direction * strike.Speed;
            ball.AngularVelocity = Vector3.Cross(contact, TableSpace.ToWorld(ball.Velocity)) * InverseInertia;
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
            return ball.Velocity + new Vector2(w.z, -w.x) * TableSpec.BallRadius;
        }

        private static void Skid(ref BallState ball, Vector2 slipDirection, float speedChange)
        {
            Vector2 impulse = -slipDirection * speedChange;
            Vector3 contact = Vector3.down * TableSpec.BallRadius;

            ball.Velocity += impulse;
            ball.AngularVelocity += Vector3.Cross(contact, TableSpace.ToWorld(impulse)) * InverseInertia;
        }

        private static void Roll(ref BallState ball, in PhysicsParams p, float seconds)
        {
            float speed = ball.Velocity.magnitude;
            float newSpeed = speed - p.RollingFriction * p.Gravity * seconds;
            ball.Velocity = newSpeed > p.StopSpeed ? ball.Velocity * (newSpeed / speed) : Vector2.zero;

            // Rolling means zero slip, which fixes both horizontal spin axes.
            ball.AngularVelocity.x = ball.Velocity.y / TableSpec.BallRadius;
            ball.AngularVelocity.z = -ball.Velocity.x / TableSpec.BallRadius;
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
