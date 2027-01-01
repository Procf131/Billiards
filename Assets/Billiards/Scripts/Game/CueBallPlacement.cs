using Billiards.Core;
using Billiards.Simulation;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Billiards.Game
{
    /// <summary>
    /// Ball in hand: the cue ball follows the mouse inside the legal area until it is put down.
    /// It is moved in the simulation itself, which is safe because time stands still while placing.
    /// </summary>
    public sealed class CueBallPlacement : MonoBehaviour
    {
        // Keeps rounding errors from turning "touching the cushion" into "inside the cushion".
        private const float EdgeInset = 0.0005f;
        private const float PixelsToPickUp = 6f;
        private const float GlideRate = 25f;

        [SerializeField] private CameraRig cameraRig;
        [Tooltip("Must use vertex colours, for example Sprites/Default.")]
        [SerializeField] private Material ringMaterial;
        [SerializeField, Range(0.5f, 8f)] private float widthInPixels = 3f;
        [Tooltip("In ball radii.")]
        [SerializeField, Min(1f)] private float ringSize = 1.5f;

        private GuideRing ring;
        private Vector2 firstPointer;
        private bool isWaiting;
        private bool followsMouse;

        private void Awake()
        {
            ring = new GuideRing(transform, "Placement Ring", ringMaterial, cameraRig);
        }

        /// <summary>Call when the player gets the ball. It stays where it is until the mouse moves.</summary>
        public void Begin()
        {
            isWaiting = true;
            followsMouse = false;
        }

        /// <summary>Returns true when the player puts the ball down on a free spot.</summary>
        public bool Tick(TableSimulation simulation, BallInHand area, bool pointerBlocked, float deltaTime)
        {
            Mouse mouse = Mouse.current;
            if (mouse == null || !cameraRig.IsTopDownReady) return false;

            Vector2 pointer = mouse.position.ReadValue();
            if (isWaiting) firstPointer = pointer;
            isWaiting = false;

            BallState ball = simulation.GetBall(BallSet.Cue);
            if (!ball.InPlay || Vector2.Distance(pointer, firstPointer) > PixelsToPickUp) followsMouse = true;

            Vector2 wanted = followsMouse ? cameraRig.ScreenToTable(pointer) : ball.Position;
            Vector2 spot = Table.Spec.ClampToArea(wanted, area, EdgeInset);
            bool isDone = IsPutDown(mouse, pointerBlocked) && simulation.IsFree(spot, BallSet.Cue);

            // Gliding instead of jumping shows that it is this ball that follows the mouse.
            bool glides = ball.InPlay && !isDone;
            Vector2 shown = glides ? Vector2.Lerp(ball.Position, spot, 1f - Mathf.Exp(-GlideRate * deltaTime)) : spot;
            simulation.PlaceBall(BallSet.Cue, shown);
            ShowRing(shown, simulation.IsFree(shown, BallSet.Cue));
            return isDone;
        }

        /// <summary>Puts the ball down without the mouse. Returns false and changes nothing if the spot is illegal.</summary>
        public bool TryPlace(TableSimulation simulation, BallInHand area, Vector2 position)
        {
            Vector2 spot = Table.Spec.ClampToArea(position, area, EdgeInset);
            bool isInArea = Vector2.Distance(spot, position) <= 2f * EdgeInset;
            if (!isInArea || !simulation.IsFree(spot, BallSet.Cue)) return false;

            simulation.PlaceBall(BallSet.Cue, spot);
            return true;
        }

        /// <summary>True when the player clicks the cue ball after putting it down, to move it again.</summary>
        public bool IsPickedUp(Vector2 cueBall)
        {
            Mouse mouse = Mouse.current;
            if (mouse == null || !mouse.leftButton.wasPressedThisFrame) return false;

            Vector2 pointer = cameraRig.ScreenToTable(mouse.position.ReadValue());
            return Vector2.Distance(pointer, cueBall) <= Table.Spec.BallRadius;
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        /// <summary>
        /// The same for a player who walks around with the white: it lies where they look, as far as it may. Returns true
        /// when it is put down.
        /// </summary>
        public bool TickByHand(TableSimulation simulation, BallInHand area, Vector2 lookedAt, bool pointerBlocked)
        {
            Vector2 spot = Table.Spec.ClampToArea(lookedAt, area, EdgeInset);
            bool isFree = simulation.IsFree(spot, BallSet.Cue);
            simulation.PlaceBall(BallSet.Cue, spot);
            ShowRing(spot, isFree);
            return isFree && Mouse.current != null && IsPutDown(Mouse.current, pointerBlocked);
        }

        private static bool IsPutDown(Mouse mouse, bool pointerBlocked)
        {
            bool isClicked = mouse.leftButton.wasPressedThisFrame && !pointerBlocked;
            return isClicked || KeyBindings.WasPressed(GameAction.MoveCueBall);
        }

        private void ShowRing(Vector2 centre, bool isFree)
        {
            gameObject.SetActive(true);
            ring.Draw(centre, ringSize * Table.Spec.BallRadius, widthInPixels, isFree ? Palette.Ivory : Palette.Danger);
        }
    }
}
