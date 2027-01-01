using Billiards.Core;
using UnityEngine;

namespace Billiards.Simulation
{
    /// <summary>
    /// Balls in the air. A cue that points down presses the ball into the cloth, and the cloth throws it back up:
    /// that is a jump shot, and in small a hop. In the air only gravity works; every landing costs height, and the
    /// hard press against the cloth rubs off speed and backspin (Alciatore, TP B.10).
    /// </summary>
    internal static class BallFlight
    {
        // Share of the vertical speed that comes back: "typical" in TP B.10.
        private const float ClothRestitution = 0.6f;

        // Slower than this, a hop would stay under half a millimetre.
        private const float SmallestHop = 0.1f;

        public static bool IsAirborne(in BallState ball)
        {
            return ball.Height > 0f || ball.RiseSpeed != 0f;
        }

        /// <summary>Ball centre, measured from the height of a ball that lies on the cloth.</summary>
        public static Vector3 Centre(in BallState ball)
        {
            return TableSpace.ToWorld(ball.Position, ball.Height);
        }

        public static Vector3 Velocity(in BallState ball)
        {
            return TableSpace.ToWorld(ball.Velocity, ball.RiseSpeed);
        }

        public static void Push(ref BallState ball, Vector3 impulse)
        {
            ball.Velocity += TableSpace.ToTable(impulse);
            ball.RiseSpeed += impulse.y;
        }

        /// <summary>Time until a falling ball reaches the cloth.</summary>
        public static bool ToCloth(in BallState ball, out float time)
        {
            time = ball.RiseSpeed < 0f ? Mathf.Max(0f, ball.Height / -ball.RiseSpeed) : 0f;
            return ball.RiseSpeed < 0f;
        }

        /// <summary>
        /// True if, seen from above, the centres of the two balls are closest within this time and the balls
        /// overlap then: the upper one is right over the other, or as close to that as it will get.
        /// </summary>
        public static bool PassesOver(in BallState flying, in BallState below, float withinSeconds)
        {
            if (flying.Height <= below.Height) return false;

            Vector2 offset = flying.Position - below.Position;
            Vector2 velocity = flying.Velocity - below.Velocity;
            float time = -Vector2.Dot(offset, velocity) / velocity.sqrMagnitude;
            bool isClosestNow = time > 0f && time <= withinSeconds;
            return isClosestNow && (offset + velocity * time).magnitude < Table.Spec.BallDiameter;
        }

        /// <summary>The ball meets the cloth at this downward speed and comes back up, unless it is too slow to hop.</summary>
        public static void Bounce(ref BallState ball, float downSpeed, in PhysicsParams p)
        {
            float riseSpeed = downSpeed * ClothRestitution;
            ball.Height = 0f;
            ball.RiseSpeed = riseSpeed > SmallestHop ? riseSpeed : 0f;
            BallMotion.Rub(ref ball, p.SlidingFriction * (downSpeed + ball.RiseSpeed));
        }
    }
}
