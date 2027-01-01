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
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        // CueStrike.TipOffset of length 1 is half the ball radius off centre.
        private static float MaxTipOffset => Table.Spec.BallRadius * 0.5f;

        private const float TipInFrontOfHand = 0.035f;

        [Header("Distance from tip to ball, in metres")]
        [SerializeField, Min(0f)] private float restGap = 0.03f;
        [SerializeField, Min(0f)] private float fullPowerGap = 0.24f;

        [Header("Strike")]
        [SerializeField, Min(0.01f)] private float strikeDuration = 0.08f;
        [SerializeField, Min(0.01f)] private float withdrawDuration = 0.2f;
        [SerializeField, Min(0f)] private float withdrawDistance = 0.12f;

        [Tooltip("How fast the butt comes down again after clearing a ball, in degrees per second. Up is instant.")]
        [SerializeField, Min(1f)] private float lowerSpeed = 90f;

        [Header("When it covers the picture")]
        [Tooltip("See-through copy of the cue's material. Without one the cue simply disappears.")]
        [SerializeField] private Material fadedMaterial;
        [SerializeField, Range(0f, 1f)] private float fadedOpacity = 0.15f;

        private Renderer body;
        private Material solidMaterial;
        private MaterialPropertyBlock fade;

        private Vector2 cueBall;
        private Vector2 direction;
        private Vector2 spin;
        private float elevation;
        private float strikeStartGap;
        private float strikeTime;
        private float gap;
        private Vector3 contact; // where the tip meets the ball

        /// <summary>How much the cue rises per metre towards the butt.</summary>
        public float Slope => Mathf.Tan(elevation * Mathf.Deg2Rad);

        /// <summary>Height of the cue's line above the middle of the cue ball.</summary>
        public float HeightAtBall => contact.y - Vector2.Distance(TableSpace.ToTable(contact), cueBall) * Slope;

        /// <summary>How far to the right of the cue ball's middle the cue points, in metres. Side spin needs that.</summary>
        public float SideOffset => spin.x * MaxTipOffset;

        private void Awake()
        {
            body = GetComponentInChildren<Renderer>();
            solidMaterial = body.sharedMaterial;
            fade = new MaterialPropertyBlock();
        }

        /// <param name="visibility">1 = solid, 0 = faded as far as it goes.</param>
        public void SetVisibility(float visibility)
        {
            bool isSolid = visibility >= 0.99f;
            body.enabled = isSolid || fadedMaterial != null;
            body.sharedMaterial = isSolid || fadedMaterial == null ? solidMaterial : fadedMaterial;

            fade.SetColor(BaseColor, new Color(1f, 1f, 1f, Mathf.Lerp(fadedOpacity, 1f, visibility)));
            body.SetPropertyBlock(isSolid ? null : fade);
        }

        /// <param name="cueElevation">Angle to show. Strike.Elevation only holds the part that affects the ball.</param>
        public void Aim(Vector2 cueBallPosition, CueStrike strike, float cueElevation, float power01)
        {
            gameObject.SetActive(true);
            cueBall = cueBallPosition;
            direction = strike.Direction;
            spin = strike.TipOffset;
            elevation = Mathf.Max(cueElevation, elevation - lowerSpeed * Time.deltaTime);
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

        /// <summary>
        /// Lays the drawn cue on the bridge hand: the butt comes up a little if the hand is higher than the cue, and
        /// the tip is not pulled back behind the hand. Only the picture changes; the ball gets the angle that was aimed.
        /// </summary>
        /// <param name="hand">The point of the hand that carries the cue.</param>
        public void LieOn(Vector3 hand)
        {
            Vector3 line = contact - hand;
            float longest = Mathf.Max(restGap, line.magnitude - TipInFrontOfHand);
            Quaternion rotation = Quaternion.LookRotation(line, Vector3.up);
            transform.SetPositionAndRotation(contact - line.normalized * Mathf.Min(gap, longest), rotation);
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        // The cue moves along its own axis, so it clears everything StanceJudge has checked, however far back it is.
        private void SetGap(float newGap)
        {
            gap = newGap;
            Quaternion rotation = Quaternion.LookRotation(TableSpace.ToWorld(direction), Vector3.up)
                * Quaternion.AngleAxis(elevation, Vector3.right); // tip down, butt up

            float radius = Table.Spec.BallRadius;
            Vector2 offset = spin * MaxTipOffset;
            float depth = Mathf.Sqrt(radius * radius - offset.sqrMagnitude); // the surface curves away from the tip
            contact = TableSpace.ToWorld(cueBall, radius) + rotation * new Vector3(offset.x, offset.y, -depth);
            transform.SetPositionAndRotation(contact + rotation * Vector3.back * gap, rotation);
        }
    }
}
