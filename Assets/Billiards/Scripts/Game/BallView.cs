using Billiards.Core;
using UnityEngine;

namespace Billiards.Game
{
    /// <summary>
    /// Draws one ball: follows the simulation, rolls the model and plays the drop into a pocket.
    /// Only the body turns and shrinks, so the contact shadow next to it stays flat on the cloth.
    /// </summary>
    public sealed class BallView : MonoBehaviour
    {
        [SerializeField] private Renderer body;
        [Tooltip("Dark spot on the cloth where the ball touches it. Without it the balls seem to float.")]
        [SerializeField] private GameObject contactShadow;

        [Tooltip("The model has its numbers on top and bottom. In a new rack they are tilted by up to this many degrees.")]
        [SerializeField, Range(0f, 180f)] private float maxNumberTilt = 45f;

        [Header("Pocket drop")]
        [SerializeField, Min(0.01f)] private float dropDuration = 0.35f;
        [SerializeField, Min(0f)] private float dropDepth = 0.12f;
        [SerializeField, Range(0f, 1f)] private float droppedScale = 0.6f;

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
            dropTime = 0f;
            dropStart = position;
            dropEnd = pocketCenter;
        }

        public void Tick(BallState state, float deltaTime)
        {
            if (state.InPlay) FollowSimulation(state);
            else if (IsDropping) AnimateDrop(deltaTime);

            gameObject.SetActive(state.InPlay || IsDropping);
            contactShadow.SetActive(state.InPlay);
            Roll(deltaTime);
        }

        private void FollowSimulation(BallState state)
        {
            IsDropping = false;
            position = state.Position;
            angularVelocity = state.AngularVelocity;
            transform.position = TableSpace.ToWorld(position, Table.Spec.BallRadius);
            body.transform.localScale = fullScale;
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
