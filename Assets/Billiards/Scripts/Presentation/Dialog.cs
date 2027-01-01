using UnityEngine.UIElements;

namespace Billiards.Presentation
{
    /// <summary>A full-screen overlay with a card in it. Enter presses its default button.</summary>
    public sealed class Dialog
    {
        private const string OpenClass = "dialog--open";

        // A button that was hidden until now cannot take focus before the next style pass.
        private const long FocusDelayMilliseconds = 50;

        private readonly VisualElement overlay;
        private Button defaultButton;
        private Button returnFocusTo;

        public Dialog(VisualElement overlay)
        {
            this.overlay = overlay;

            // A click next to the buttons lands on the overlay. Handing the focus back keeps Enter working.
            overlay.focusable = true;
            overlay.RegisterCallback<FocusEvent>(evt => FocusSoon(defaultButton));
        }

        public bool IsOpen => overlay.ClassListContains(OpenClass);

        /// <summary>Does nothing if it is already open, so it can follow the game state on every refresh.</summary>
        /// <param name="newDefaultButton">Null for a dialog without buttons.</param>
        /// <param name="opener">Gets the focus back on closing, when this dialog covers another one.</param>
        public void Open(Button newDefaultButton, Button opener = null)
        {
            if (IsOpen) return;

            overlay.AddToClassList(OpenClass);
            returnFocusTo = opener;
            MoveFocusTo(newDefaultButton);
        }

        public void Close()
        {
            if (!IsOpen) return;

            // Enter must never press a button that is no longer on the screen.
            overlay.focusController?.focusedElement?.Blur();
            overlay.RemoveFromClassList(OpenClass);
            FocusSoon(returnFocusTo);
        }

        public void MoveFocusTo(Button button)
        {
            defaultButton = button;
            FocusSoon(button);
        }

        private void FocusSoon(Button button)
        {
            if (button != null) overlay.schedule.Execute(button.Focus).StartingIn(FocusDelayMilliseconds);
        }
    }
}
