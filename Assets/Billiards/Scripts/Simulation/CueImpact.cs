using Billiards.Core;
using UnityEngine;

namespace Billiards.Simulation
{
    /// <summary>
    /// What the tip does to the cue ball. The tip gives one short push along the cue. Where it lands decides the
    /// spin: every bit off centre is a lever arm. A raised cue also points down, which turns part of a sideways
    /// hit into spin around the direction of travel, and that spin makes the ball curve (swerve, masse).
    /// The downward part also presses the ball into the cloth, which makes it hop or jump and eats its backspin.
    /// The path afterwards matches Alciatore's TP A.19 (billiards.colostate.edu) and Coriolis' masse rule.
    /// </summary>
    public static class CueImpact
    {
        // Tip offset 1 is half the ball radius off centre. There the surface is so steep that chalk stops holding.
        private const float LimitOfGrip = 0.5f;
        private const float RoundingError = 0.001f;

        // Closer than this, a referee calls two balls frozen. Metres.
        private const float FrozenGap = 0.0002f;

        // A slipping tip leaves the ball early.
        private const float MiscueSpeed = 0.35f;

        // Degrees: no hop up to the first angle, a full one from the second on.
        private const float FlatShot = 12f;
        private const float JumpShot = 28f;

        /// <summary>True if the tip hits too far off centre and slips: a weak hit that leaves the aim line.</summary>
        public static bool IsMiscue(in CueStrike strike)
        {
            return strike.TipOffset.magnitude > 1f + RoundingError;
        }

        /// <summary>
        /// Warning before the shot: the cue ball would be held up so close that the tip can hit it a second time.
        /// Looks only at distance, angle, power and cue angle, so it costs next to nothing.
        /// </summary>
        public static bool RisksDoubleHit(TableSimulation table, in CueStrike strike)
        {
            if (IsMiscue(strike) || IsFrozenToBallAhead(table, strike.Direction)) return false;

            AimPrediction aim = AimPredictor.Predict(table, strike.Direction);
            if (aim.Hit != AimHit.Ball && aim.Hit != AimHit.Cushion) return false;

            // Share of its speed that the cue ball keeps along the cue after a ball or a cushion has held it up.
            float gap = (aim.ContactPosition - table.GetBall(BallSet.Cue).Position).magnitude;
            float given = 0.5f * (1f + table.Parameters.BallRestitution);
            float kept = aim.Hit == AimHit.Ball
                ? 1f - given * aim.HitFullness * aim.HitFullness
                : Vector2.Dot(aim.CueDirection, strike.Direction.normalized);
            return FollowThrough.Catches(strike, gap, kept);
        }

        /// <summary>True if the cue ball touches a ball that lies in the direction of the stroke.</summary>
        internal static bool IsFrozenToBallAhead(TableSimulation table, Vector2 direction)
        {
            Vector2 cueBall = table.GetBall(BallSet.Cue).Position;
            for (int id = 1; id < BallSet.Count; id++)
            {
                BallState ball = table.GetBall(id);
                Vector2 towards = ball.Position - cueBall;
                bool touches = ball.InPlay && towards.magnitude < Table.Spec.BallDiameter + FrozenGap;
                if (touches && Vector2.Dot(towards, direction) > 0f) return true;
            }
            return false;
        }

        /// <summary>Hits the ball and returns the cue that is still moving behind it.</summary>
        internal static FollowThrough Strike(ref BallState ball, in CueStrike strike, in PhysicsParams p)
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

            ball.Velocity = Rotate(TableSpace.ToTable(push), p.Squirt * strike.TipOffset.x);
            ball.AngularVelocity = Vector3.Cross(contact, push) * BallMotion.InverseInertia;
            if (push.y < 0f) BallFlight.Bounce(ref ball, -push.y * (p.FullHops ? 1f : ShareOfHop(strike.Elevation)), p);
            else ball.RiseSpeed = push.y; // a low miscue scoops the ball up

            bool tipIsPast = IsMiscue(strike);
            return tipIsPast ? default : new FollowThrough(BallFlight.Centre(ball) + contact, cue, strike);
        }

        // A real ball hops at every angle. But the rail forces the cue up all the time, and a hard shot that leaves the
        // table although nobody wanted a jump is no fun. So only a cue that was clearly raised lifts the ball.
        private static float ShareOfHop(float elevation)
        {
            return Mathf.InverseLerp(FlatShot, JumpShot, elevation);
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
