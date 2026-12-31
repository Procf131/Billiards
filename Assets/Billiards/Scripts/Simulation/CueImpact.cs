using Billiards.Core;
using UnityEngine;

namespace Billiards.Simulation
{
    /// <summary>
    /// What the tip does to the cue ball. The tip gives one short push along the cue. Where it lands decides the
    /// spin: every bit off centre is a lever arm. A raised cue also points down, which turns part of a sideways
    /// hit into spin around the direction of travel, and that spin makes the ball curve (swerve, masse).
    /// The path afterwards matches Alciatore's TP A.19 (billiards.colostate.edu) and Coriolis' masse rule.
    /// </summary>
    public static class CueImpact
    {
        // Tip offset 1 is half the ball radius off centre. There the surface is so steep that chalk stops holding.
        private const float LimitOfGrip = 0.5f;
        private const float RoundingError = 0.001f;

        // A slipping tip leaves the ball early.
        private const float MiscueSpeed = 0.35f;

        /// <summary>True if the tip hits too far off centre and slips: a weak hit that leaves the aim line.</summary>
        public static bool IsMiscue(in CueStrike strike)
        {
            return strike.TipOffset.magnitude > 1f + RoundingError;
        }

        internal static void Strike(ref BallState ball, in CueStrike strike, in PhysicsParams p)
        {
            Vector2 direction = strike.Direction.normalized;
            float raised = strike.Elevation * Mathf.Deg2Rad;

            // The cue ball as the shooter sees it, looking along the cue.
            var right = new Vector3(direction.y, 0f, -direction.x);
            Vector3 cue = TableSpace.ToWorld(direction) * Mathf.Cos(raised) + Vector3.down * Mathf.Sin(raised);
            Vector3 up = Vector3.Cross(cue, right);
            Vector3 contact = ContactPoint(strike.TipOffset, right, up, cue);

            // Part of the stroke goes into spin, so an off-centre hit is a little slower.
            float speed = strike.Speed / (1f + p.SpinCost * strike.TipOffset.sqrMagnitude);
            Vector3 push = cue * speed;

            // A slipping tip can't push along the cue any more: half of it goes straight at the ball's centre.
            if (IsMiscue(strike)) push = (cue - contact.normalized).normalized * (speed * MiscueSpeed);

            // The downward part of the push would make the ball hop; here the table swallows it.
            ball.Velocity = Rotate(TableSpace.ToTable(push), p.Squirt * strike.TipOffset.x);
            ball.AngularVelocity = Vector3.Cross(contact, push) * BallMotion.InverseInertia;
        }

        /// <summary>Where the tip touches the ball, measured from the ball's centre.</summary>
        private static Vector3 ContactPoint(Vector2 tipOffset, Vector3 right, Vector3 up, Vector3 cue)
        {
            float radius = Table.Spec.BallRadius;
            Vector2 tip = tipOffset * (LimitOfGrip * radius);
            float depth = Mathf.Sqrt(Mathf.Max(0f, radius * radius - tip.sqrMagnitude));
            return right * tip.x + up * tip.y - cue * depth;
        }

        /// <summary>Positive degrees turn to the left as seen from above.</summary>
        private static Vector2 Rotate(Vector2 vector, float degrees)
        {
            float cos = Mathf.Cos(degrees * Mathf.Deg2Rad);
            float sin = Mathf.Sin(degrees * Mathf.Deg2Rad);
            return new Vector2(vector.x * cos - vector.y * sin, vector.x * sin + vector.y * cos);
        }
    }
}
