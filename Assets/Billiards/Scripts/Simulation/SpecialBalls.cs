using Billiards.Core;
using UnityEngine;

namespace Billiards.Simulation
{
    /// <summary>
    /// What the wild balls do to the physics. Everything depends on BallState.Kind, so a table without them
    /// behaves exactly as if this class did not exist.
    /// </summary>
    public static class SpecialBalls
    {
        /// <summary>The cue ball has to hit a bomb at least this fast. A soft touch leaves it asleep.</summary>
        public const float BlastHitSpeed = 1f;

        /// <summary>Distances between ball centres, in ball diameters.</summary>
        private const float BlastReach = 6f;
        private const float MagnetReach = 6f;

        private const float BlastSpeed = 3f;
        private const float IronWeight = 3f;
        private const float MagnetPull = 3.5f; // m/s^2 right next to the magnet
        private const float RubberBounce = 0.85f;

        // A ball that has almost stopped may stop.
        private const float SlowestPulled = 0.12f;

        /// <summary>How far the ball acts on others, in metres. 0 for kinds that need contact.</summary>
        public static float ReachOf(BallKind kind)
        {
            switch (kind)
            {
                case BallKind.Bomb: return BlastReach * Table.Spec.BallDiameter;
                case BallKind.Magnet: return MagnetReach * Table.Spec.BallDiameter;
                default: return 0f;
            }
        }

        internal static float InverseMass(in BallState ball)
        {
            return ball.Kind == BallKind.Iron ? 1f / IronWeight : 1f;
        }

        internal static bool CanTouch(in BallState a, in BallState b)
        {
            bool oneIsGhost = a.Kind == BallKind.Ghost || b.Kind == BallKind.Ghost;
            return !oneIsGhost || a.Id == BallSet.Cue || b.Id == BallSet.Cue;
        }

        /// <summary>
        /// Call once per step for a ball that rolls. Only magnets that lie still pull: otherwise a ball could push
        /// a magnet along and be drawn after it, over and over.
        /// </summary>
        internal static void Pull(ref BallState ball, BallState[] balls, float seconds)
        {
            if (ball.Velocity.sqrMagnitude < SlowestPulled * SlowestPulled) return;

            float reach = ReachOf(BallKind.Magnet);
            for (int id = 0; id < balls.Length; id++)
            {
                bool isPulling = balls[id].Kind == BallKind.Magnet && balls[id].InPlay && balls[id].Velocity == Vector2.zero;
                if (!isPulling || id == ball.Id) continue;

                Vector2 offset = balls[id].Position - ball.Position;
                float distance = offset.magnitude;
                if (distance <= Table.Spec.BallDiameter || distance >= reach) continue;
                ball.Velocity += offset / distance * (MagnetPull * (1f - distance / reach) * seconds);
            }
        }

        /// <summary>The bomb itself stays calm and is a normal ball from now on.</summary>
        internal static void Explode(BallState[] balls, int bomb)
        {
            float reach = ReachOf(BallKind.Bomb);
            balls[bomb].Kind = BallKind.Normal;
            for (int id = 0; id < balls.Length; id++)
            {
                if (id == bomb || !balls[id].InPlay) continue;

                Vector2 offset = balls[id].Position - balls[bomb].Position;
                float distance = offset.magnitude;
                if (distance == 0f || distance >= reach) continue;
                balls[id].Velocity += offset / distance * (BlastSpeed * (1f - distance / reach) * InverseMass(balls[id]));
            }
        }

        /// <summary>
        /// A cushion normally eats the roll of a ball, and with it most of its speed. Rubber leaves the cushion
        /// in the same direction as any other ball, but already rolling and almost as fast as it came.
        /// </summary>
        internal static void SpringBack(ref BallState ball, float speedBefore)
        {
            float speed = ball.Velocity.magnitude;
            if (speed == 0f) return;

            ball.Velocity *= Mathf.Max(1f, RubberBounce * speedBefore / speed);
            ball.AngularVelocity.x = ball.Velocity.y / Table.Spec.BallRadius;
            ball.AngularVelocity.z = -ball.Velocity.x / Table.Spec.BallRadius;
        }
    }
}
