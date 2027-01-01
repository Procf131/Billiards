using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Billiards.Presentation
{
    /// <summary>
    /// Mouse input for the spin ball. Click or drag picks where the tip hits, double click goes back to the
    /// centre. It only reports what the player picked; the dot moves when the game confirms it.
    /// </summary>
    public sealed class SpinDial : Manipulator
    {
        private readonly SpinBall ball;
        private bool hovered;
        private bool dragging;

        public SpinDial(SpinBall ball)
        {
            this.ball = ball;
        }

        public event Action<Vector2> SpinPicked;

        public bool IsLocked { get; set; }

        /// <summary>The mouse is on the ball or still dragging from it.</summary>
        public bool IsInUse => !IsLocked && (hovered || dragging);

        protected override void RegisterCallbacksOnTarget()
        {
            target.RegisterCallback<PointerEnterEvent>(OnPointerEnter);
            target.RegisterCallback<PointerLeaveEvent>(OnPointerLeave);
            target.RegisterCallback<PointerDownEvent>(OnPointerDown);
            target.RegisterCallback<PointerMoveEvent>(OnPointerMove);
            target.RegisterCallback<PointerUpEvent>(OnPointerUp);
            target.RegisterCallback<PointerCaptureOutEvent>(OnPointerCaptureOut);
        }

        protected override void UnregisterCallbacksFromTarget()
        {
            target.UnregisterCallback<PointerEnterEvent>(OnPointerEnter);
            target.UnregisterCallback<PointerLeaveEvent>(OnPointerLeave);
            target.UnregisterCallback<PointerDownEvent>(OnPointerDown);
            target.UnregisterCallback<PointerMoveEvent>(OnPointerMove);
            target.UnregisterCallback<PointerUpEvent>(OnPointerUp);
            target.UnregisterCallback<PointerCaptureOutEvent>(OnPointerCaptureOut);
        }

        private void OnPointerEnter(PointerEnterEvent evt)
        {
            hovered = true;
        }

        private void OnPointerLeave(PointerLeaveEvent evt)
        {
            hovered = false;
        }

        private void OnPointerDown(PointerDownEvent evt)
        {
            if (IsLocked || evt.button != (int)MouseButton.LeftMouse) return;

            if (evt.clickCount == 2)
            {
                SpinPicked?.Invoke(Vector2.zero);
                return;
            }

            // Capturing keeps the drag alive when the pointer slips off the ball.
            dragging = true;
            target.CapturePointer(evt.pointerId);
            SpinPicked?.Invoke(ball.TipAt(evt.localPosition));
        }

        private void OnPointerMove(PointerMoveEvent evt)
        {
            if (dragging && !IsLocked) SpinPicked?.Invoke(ball.TipAt(evt.localPosition));
        }

        private void OnPointerUp(PointerUpEvent evt)
        {
            if (dragging) target.ReleasePointer(evt.pointerId);
        }

        private void OnPointerCaptureOut(PointerCaptureOutEvent evt)
        {
            dragging = false;
        }
    }
}
