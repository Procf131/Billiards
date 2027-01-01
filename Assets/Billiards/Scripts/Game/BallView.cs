using Billiards.Core;
using UnityEngine;

namespace Billiards.Game
{
    /// <summary>
    /// Draws one ball: follows the simulation, rolls the model and plays the end of a ball that drops into a
    /// pocket or flies off the table.
    /// Only the body turns and shrinks, so the contact shadow next to it stays flat on the cloth.
    /// </summary>
    public sealed class BallView : MonoBehaviour
    {
        [SerializeField] private Renderer body;
        [Tooltip("Dark spot on the cloth where the ball touches it. Without it the balls seem to float.")]
        [SerializeField] private GameObject contactShadow;
        [SerializeField] private WildBallLook wildLook;

        [Tooltip("The model has its numbers on top and bottom. In a new rack they are tilted by up to this many degrees.")]
        [SerializeField, Range(0f, 180f)] private float maxNumberTilt = 45f;

        [Header("Pocket drop")]
        [SerializeField, Min(0.01f)] private float dropDuration = 0.35f;
        [SerializeField, Min(0f)] private float dropDepth = 0.12f;
        [SerializeField, Range(0f, 1f)] private float droppedScale = 0.6f;

        [Header("Jumps")]
        [Tooltip("At this height the shadow on the cloth is gone, in metres.")]
        [SerializeField, Min(0.01f)] private float shadowFadeHeight = 0.12f;
        [Tooltip("How much larger the shadow gets until then.")]
        [SerializeField, Min(1f)] private float shadowGrowth = 1.8f;
        [Tooltip("The cloth is at 0.")]
        [SerializeField] private float floorHeight = -0.8f;

        private static readonly int Tint = Shader.PropertyToID("_Color"); // the shadow uses Sprites/Default
        private const float Gravity = 9.81f;
        private const float MaxFallSeconds = 1.2f; // the players wait for it, so it can't take forever

        private Renderer shadow;
        private MaterialPropertyBlock shadowFade;
        private Color shadowColor;
        private Vector3 shadowPlace;
        private Vector3 shadowScale;
        private Vector3 flight;
        private bool isFalling;

        private Vector3 fullScale;
        private Vector3 angularVelocity;
        private Vector2 position;
        private Vector2 dropStart;
        private Vector2 dropEnd;
        private float dropTime;

        public bool IsDropping { get; private set; }

        private void Awake()
        {
            fullScale = body.transform.localScale;
            shadow = contactShadow.GetComponent<Renderer>();
            shadowColor = shadow.sharedMaterial.GetColor(Tint);
            shadowFade = new MaterialPropertyBlock();
            shadowPlace = contactShadow.transform.localPosition;
            shadowScale = contactShadow.transform.localScale;
        }

        public void SetMaterial(Material material)
        {
            body.sharedMaterial = material;
        }

        public void RandomizeOrientation()
        {
            Quaternion turn = Quaternion.AngleAxis(Random.Range(0f, 360f), Vector3.up);
            Quaternion tilt = Quaternion.AngleAxis(Random.Range(0f, maxNumberTilt), Vector3.right);
            Quaternion facing = Quaternion.AngleAxis(Random.Range(0f, 360f), Vector3.up);
            body.transform.rotation = facing * tilt * turn;
        }

        /// <summary>Starts the drop. It ends early if the ball is put back into play.</summary>
        public void Drop(Vector2 pocketCenter)
        {
            IsDropping = true;
            isFalling = false;
            dropTime = 0f;
            dropStart = position;
            dropEnd = pocketCenter;
        }

        /// <summary>The ball has left the table and falls to the floor with the speed it had.</summary>
        public void FlyOff()
        {
            IsDropping = true;
            isFalling = true;
            dropTime = 0f;
        }

        public void Tick(BallState state, float deltaTime)
        {
            if (state.InPlay) FollowSimulation(state);
            else if (IsDropping && isFalling) Fall(deltaTime);
            else if (IsDropping) AnimateDrop(deltaTime);

            if (!state.InPlay) wildLook.Show(BallKind.Normal);
            gameObject.SetActive(state.InPlay || IsDropping);
            contactShadow.SetActive(state.InPlay);
            Roll(deltaTime);
        }

        private void FollowSimulation(BallState state)
        {
            IsDropping = false;
            position = state.Position;
            angularVelocity = state.AngularVelocity;
            flight = TableSpace.ToWorld(state.Velocity, state.RiseSpeed);
            transform.position = TableSpace.ToWorld(position, Table.Spec.BallRadius + state.Height);
            body.transform.localScale = fullScale;
            ShowShadow(state.Height);
            wildLook.Show(state.Kind);
        }

        // The shadow stays on the cloth and gets larger and fainter the higher the ball is.
        private void ShowShadow(float height)
        {
            float away = Mathf.Clamp01(height / shadowFadeHeight);
            contactShadow.transform.localPosition = shadowPlace + Vector3.down * (height / transform.localScale.y);
            contactShadow.transform.localScale = shadowScale * Mathf.Lerp(1f, shadowGrowth, away);

            Color color = shadowColor;
            color.a *= 1f - away;
            shadowFade.SetColor(Tint, color);
            shadow.SetPropertyBlock(height > 0f ? shadowFade : null);
        }

        private void Fall(float deltaTime)
        {
            dropTime += deltaTime;
            flight += Vector3.down * (Gravity * deltaTime);
            transform.position += flight * deltaTime;
            IsDropping = transform.position.y > floorHeight && dropTime < MaxFallSeconds;
        }

        private void AnimateDrop(float deltaTime)
        {
            dropTime += deltaTime;
            float t = Mathf.Clamp01(dropTime / dropDuration);
            float slowing = 1f - (1f - t) * (1f - t);
            float falling = t * t;

            Vector2 point = Vector2.Lerp(dropStart, dropEnd, slowing);
            transform.position = TableSpace.ToWorld(point, Table.Spec.BallRadius - dropDepth * falling);
            body.transform.localScale = fullScale * Mathf.Lerp(1f, droppedScale, falling);
            IsDropping = t < 1f;
        }

        // The simulation has no orientation, so the view adds up the spin itself.
        private void Roll(float deltaTime)
        {
            float degrees = angularVelocity.magnitude * Mathf.Rad2Deg * deltaTime;
            body.transform.rotation = Quaternion.AngleAxis(degrees, angularVelocity) * body.transform.rotation;
        }
    }
}
