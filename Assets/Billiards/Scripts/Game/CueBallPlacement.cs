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

        [SerializeField] private CameraRig cameraRig;
        [Tooltip("Must use vertex colours, for example Sprites/Default.")]
        [SerializeField] private Material ringMaterial;
        [SerializeField, Range(0.5f, 8f)] private float widthInPixels = 3f;
        [Tooltip("In ball radii.")]
        [SerializeField, Min(1f)] private float ringSize = 1.5f;

        private GuideRing ring;

        private void Awake()
        {
            float radius = ringSize * TableSpec.BallRadius;
            ring = new GuideRing(transform, "Placement Ring", ringMaterial, cameraRig, radius);
        }

        /// <summary>Returns true when the player puts the ball down on a free spot.</summary>
        public bool Tick(TableSimulation simulation, BallInHand area, bool pointerBlocked)
        {
            Mouse mouse = Mouse.current;
            if (mouse == null || !cameraRig.IsTopDownReady) return false;

            Vector2 spot = ClampToArea(cameraRig.ScreenToTable(mouse.position.ReadValue()), area);
            simulation.PlaceBall(BallSet.Cue, spot);
            bool free = simulation.IsFree(spot, BallSet.Cue);

            gameObject.SetActive(true);
            ring.Draw(spot, widthInPixels, free ? Palette.Ivory : Palette.Danger);
            return free && !pointerBlocked && mouse.leftButton.wasPressedThisFrame;
        }

        /// <summary>Puts the ball down without the mouse. Returns false and changes nothing if the spot is illegal.</summary>
        public bool TryPlace(TableSimulation simulation, BallInHand area, Vector2 position)
        {
            Vector2 spot = ClampToArea(position, area);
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
            return Vector2.Distance(pointer, cueBall) <= TableSpec.BallRadius;
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        private static Vector2 ClampToArea(Vector2 position, BallInHand area)
        {
            const float maxX = TableSpec.HalfLength - TableSpec.BallRadius - EdgeInset;
            const float maxY = TableSpec.HalfWidth - TableSpec.BallRadius - EdgeInset;
            float right = area == BallInHand.BehindHeadString ? TableSpec.HeadStringX : maxX;
            return new Vector2(Mathf.Clamp(position.x, -maxX, right), Mathf.Clamp(position.y, -maxY, maxY));
        }
    }
}
