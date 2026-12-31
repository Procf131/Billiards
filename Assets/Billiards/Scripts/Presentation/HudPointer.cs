using Billiards.Game;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using Cursor = UnityEngine.Cursor;

namespace Billiards.Presentation
{
    /// <summary>
    /// Tells the game when the mouse belongs to the HUD. One question to the UI panel covers every button,
    /// so new controls need no extra code; decoration must have picking-mode="Ignore" in the UXML.
    /// Runs early so the game reads the answer for this frame and not for the last one.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public sealed class HudPointer : MonoBehaviour
    {
        [SerializeField] private UIDocument document;
        [SerializeField] private GameController game;

        private VisualElement hud;

        private void OnEnable()
        {
            hud = document.rootVisualElement.Q<VisualElement>("hud");
        }

        private void OnDisable()
        {
            game.PointerBlocked = false;
        }

        private void Update()
        {
            game.PointerBlocked = IsPanelOpen() || IsDraggingControl() || IsOverControl();
        }

        private bool IsPanelOpen()
        {
            return game.Paused
                || game.Stage == TurnStage.Menu
                || game.Stage == TurnStage.Choosing
                || game.Stage == TurnStage.RackOver
                || game.Stage == TurnStage.MatchOver;
        }

        // While the spin dial is dragged the pointer may be anywhere, also over the table.
        private bool IsDraggingControl()
        {
            return hud.panel.GetCapturingElement(PointerId.mousePointerId) != null;
        }

        private bool IsOverControl()
        {
            // In the sights view the cursor is locked and its reported position means nothing.
            if (Mouse.current == null || Cursor.lockState == CursorLockMode.Locked) return false;

            // The Input System counts y from the bottom of the screen, UI Toolkit from the top.
            Vector2 screen = Mouse.current.position.ReadValue();
            screen.y = Screen.height - screen.y;
            VisualElement picked = hud.panel.Pick(RuntimePanelUtils.ScreenToPanel(hud.panel, screen));
            return picked != null && hud.Contains(picked);
        }
    }
}
