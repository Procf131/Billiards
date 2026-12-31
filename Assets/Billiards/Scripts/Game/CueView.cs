using Billiards.Core;
using UnityEngine;

namespace Billiards.Game
{
    /// <summary>
    /// Moves the cue: behind the cue ball while aiming, back with power, forward on the strike.
    /// The model has its tip at the origin and its butt towards -Z.
    /// </summary>
    public sealed class CueView : MonoBehaviour
    {
        // CueStrike.TipOffset of length 1 is half the ball radius off centre.
        private const float MaxTipOffset = TableSpec.BallRadius * 0.5f;

        [Header("Distance from tip to ball, in metres")]
        [SerializeField, Min(0f)] private float restGap = 0.03f;
        [SerializeField, Min(0f)] private float fullPowerGap = 0.24f;

        [Header("Strike")]
        [SerializeField, Min(0.01f)] private float strikeDuration = 0.08f;
        [SerializeField, Min(0.01f)] private float withdrawDuration = 0.2f;
        [SerializeField, Min(0f)] private float withdrawDistance = 0.12f;

        [Header("Clearing the rail")]
        [Tooltip("How much the butt is raised, in degrees.")]
        [SerializeField, Range(0f, 30f)] private float elevation = 6f;
        [Tooltip("Height of the cue axis where it crosses a cushion, in metres. Has to carry it over the wooden rail behind.")]
        [SerializeField, Min(0f)] private float railClearance = 0.052f;

        private Vector2 cueBall;
        private Vector2 direction;
        private Vector2 spin;
        private float strikeStartGap;
        private float strikeTime;

        public void Aim(Vector2 cueBallPosition, Vector2 aimDirection, Vector2 tipOffset, float power01)
        {
            gameObject.SetActive(true);
            cueBall = cueBallPosition;
            direction = aimDirection;
            spin = tipOffset;
            strikeStartGap = Mathf.Lerp(restGap, fullPowerGap, power01);
            strikeTime = 0f;
            SetGap(strikeStartGap);
        }

        /// <summary>Plays the strike from the last aimed pose. Returns true once, on the frame the tip touches the ball.</summary>
        public bool TickStrike(float deltaTime)
        {
            if (!gameObject.activeSelf) return false;

            bool wasBeforeImpact = strikeTime < strikeDuration;
            strikeTime += deltaTime;

            if (strikeTime < strikeDuration)
            {
                float t = strikeTime / strikeDuration;
                SetGap(strikeStartGap * (1f - t * t)); // squared: accelerates into the ball
                return false;
            }

            if (wasBeforeImpact)
            {
                SetGap(0f);
                return true;
            }

            float withdrawn = (strikeTime - strikeDuration) / withdrawDuration;
            if (withdrawn < 1f) SetGap(withdrawDistance * withdrawn);
            else Hide();
            return false;
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        private void SetGap(float gap)
        {
            Vector2 offset = spin * MaxTipOffset;
            var right = new Vector2(direction.y, -direction.x);

            // Off-centre hits touch the ball further forward, because the surface curves away.
            float surface = Mathf.Sqrt(TableSpec.BallRadius * TableSpec.BallRadius - offset.sqrMagnitude);
            Vector2 tip = cueBall + right * offset.x - direction * (surface + gap);
            float slope = Mathf.Tan(elevation * Mathf.Deg2Rad);
            float height = Mathf.Max(
                TableSpec.BallRadius + offset.y + gap * slope,
                railClearance - DistanceToRail(tip) * slope);

            Quaternion aim = Quaternion.LookRotation(TableSpace.ToWorld(direction), Vector3.up);
            Quaternion tilt = Quaternion.AngleAxis(elevation, Vector3.right); // tip down, butt up
            transform.SetPositionAndRotation(TableSpace.ToWorld(tip, height), aim * tilt);
        }

        // Along the cue, from the tip back to the cushion it crosses. Negative when the tip is already past
        // it, so that pulling back slides the cue along one straight line.
        private float DistanceToRail(Vector2 tip)
        {
            return Mathf.Min(
                DistanceOnAxis(tip.x, -direction.x, TableSpec.HalfLength),
                DistanceOnAxis(tip.y, -direction.y, TableSpec.HalfWidth));
        }

        private static float DistanceOnAxis(float position, float towards, float halfSize)
        {
            if (Mathf.Abs(towards) < 0.0001f) return float.PositiveInfinity;
            return (halfSize - position * Mathf.Sign(towards)) / Mathf.Abs(towards);
        }
    }
}
