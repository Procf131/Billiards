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

        public Dialog(VisualElement overlay)
        {
            this.overlay = overlay;

            // A click next to the buttons lands on the overlay. Handing the focus back keeps Enter working.
            overlay.focusable = true;
            overlay.RegisterCallback<FocusEvent>(evt => FocusDefaultButton());
        }

        private bool IsOpen => overlay.ClassListContains(OpenClass);

        /// <summary>Does nothing if it is already open, so it can follow the game state on every refresh.</summary>
        public void Open(Button newDefaultButton)
        {
            if (IsOpen) return;

            overlay.AddToClassList(OpenClass);
            MoveFocusTo(newDefaultButton);
        }

        public void Close()
        {
            if (!IsOpen) return;

            // Enter must never press a button that is no longer on the screen.
            overlay.focusController?.focusedElement?.Blur();
            overlay.RemoveFromClassList(OpenClass);
        }

        public void MoveFocusTo(Button button)
        {
            defaultButton = button;
            FocusDefaultButton();
        }

        private void FocusDefaultButton()
        {
            overlay.schedule.Execute(() =>
            {
                if (IsOpen) defaultButton?.Focus();
            }).StartingIn(FocusDelayMilliseconds);
        }
    }
}
