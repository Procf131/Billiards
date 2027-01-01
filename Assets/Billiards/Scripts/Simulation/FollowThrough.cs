using Billiards.Core;
using UnityEngine;

namespace Billiards.Simulation
{
    /// <summary>
    /// The cue keeps moving after the hit, at about half the speed of the ball, until the hand has stopped it.
    /// Normally the ball is long gone. But if another ball or a cushion holds it up within that short distance,
    /// the tip runs into it a second time: a double hit, which is a foul (WPA rule 3.7).
    /// </summary>
    internal struct FollowThrough
    {
        /// <summary>
        /// Cue speed right after a centre hit, as a share of the ball's speed: a cue of 3.2 ball masses whose tip
        /// gives back two thirds of the speed (Alciatore, TP B.9).
        /// </summary>
        public const float SpeedShare = 0.47f;

        /// <summary>Distance the tip still covers, in seconds of ball speed: 2 cm at a firm 4 m/s.</summary>
        public const float ReachSeconds = 0.005f;

        // A raised cue is thrown with a loose grip and bounces back off the ball, so it follows less and less.
        private const float NoFollowElevation = 25f;

        // What the second hit gives the ball: (1 + 0.68) / (1 + 1 / 3.2).
        private const float SecondHitGain = 1.28f;

        private Vector3 tip;
        private Vector3 direction;
        private float speed;
        private float braking;

        /// <param name="tip">Tip position at the hit, in the coordinates of BallFlight.Centre.</param>
        public FollowThrough(Vector3 tip, Vector3 direction, in CueStrike strike)
        {
            this.tip = tip;
            this.direction = direction;
            float reach = ReachOf(strike);
            speed = reach > 0f ? strike.Speed * SpeedShare : 0f;
            braking = reach > 0f ? speed * speed / (2f * reach) : 0f;
        }

        /// <summary>How far the tip moves on after the hit, in metres.</summary>
        public static float ReachOf(in CueStrike strike)
        {
            return strike.Speed * ReachSeconds * Mathf.Clamp01(1f - strike.Elevation / NoFollowElevation);
        }

        /// <summary>
        /// True if the moving tip catches up with a ball that was held up after <paramref name="gap"/> metres and
        /// then goes on with this share of its speed (negative = it comes back).
        /// </summary>
        public static bool Catches(in CueStrike strike, float gap, float keptShare)
        {
            float reach = ReachOf(strike);
            if (reach <= 0f) return false;

            // The tip gains on the ball until it has slowed down to the ball's speed, or has stopped.
            float tipSpeed = strike.Speed * SpeedShare;
            float ballSpeed = strike.Speed * keptShare;
            float braking = tipSpeed * tipSpeed / (2f * reach);
            float time = Mathf.Min(tipSpeed - ballSpeed, tipSpeed) / braking;
            if (time <= 0f) return false;

            float tipTravel = tipSpeed * time - 0.5f * braking * time * time;
            float ballTravel = gap + ballSpeed * (time - gap / strike.Speed);
            return tipTravel > ballTravel;
        }

        public Vector2 TipPosition => TableSpace.ToTable(tip);

        public bool IsMoving => speed > 0f;

        public void Brake(float seconds)
        {
            speed = Mathf.Max(0f, speed - braking * seconds);

            // The tip of a raised cue ends in the cloth.
            bool isInCloth = tip.y < -Table.Spec.BallRadius;
            if (isInCloth) speed = 0f;
        }

        public void Move(float seconds)
        {
            tip += direction * (speed * seconds);
        }

        public void Check(in BallState cueBall, ref Hit earliest)
        {
            if (!cueBall.InPlay) return;

            Vector3 offset = BallFlight.Centre(cueBall) - tip;
            Vector3 velocity = BallFlight.Velocity(cueBall) - direction * speed;
            if (!Sweep.ToSphere(offset, velocity, Table.Spec.BallRadius, out float time) || time >= earliest.Time) return;
            earliest = new Hit { Kind = HitKind.CueTip, Time = time, BallId = cueBall.Id, OtherId = -1 };
        }

        /// <summary>Pushes the ball again and stops the cue: one second hit is all the referee needs. Returns the closing speed.</summary>
        public float HitAgain(ref BallState cueBall)
        {
            Vector3 push = (BallFlight.Centre(cueBall) - tip).normalized;
            float closingSpeed = Vector3.Dot(direction * speed - BallFlight.Velocity(cueBall), push);
            BallFlight.Push(ref cueBall, push * (SecondHitGain * closingSpeed));
            speed = 0f;
            return closingSpeed;
        }
    }
}
