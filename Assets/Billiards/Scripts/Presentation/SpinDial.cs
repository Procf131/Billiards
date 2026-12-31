using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Billiards.Presentation
{
    /// <summary>
    /// The cue-ball disc. Click or drag picks where the tip hits, double click goes back to the centre.
    /// It only reports what the player picked; the dot moves when the game confirms it through Show.
    /// </summary>
    public sealed class SpinDial : Manipulator
    {
        // Distance of the dot from the centre at full spin, in percent of the disc width.
        private const float TravelPercent = 38f;

        private readonly VisualElement dot;
        private bool dragging;
        private bool locked;

        public SpinDial(VisualElement dot)
        {
            this.dot = dot;
        }

        public event Action<Vector2> SpinPicked;

        public void Show(Vector2 spin)
        {
            dot.style.left = Length.Percent(50f + spin.x * TravelPercent);
            dot.style.top = Length.Percent(50f - spin.y * TravelPercent);
        }

        /// <summary>A locked dial still shows the spin but ignores the mouse.</summary>
        public void SetLocked(bool isLocked)
        {
            locked = isLocked;
            target.EnableInClassList("spin-dial--locked", locked);
        }

        protected override void RegisterCallbacksOnTarget()
        {
            target.RegisterCallback<PointerDownEvent>(OnPointerDown);
            target.RegisterCallback<PointerMoveEvent>(OnPointerMove);
            target.RegisterCallback<PointerUpEvent>(OnPointerUp);
            target.RegisterCallback<PointerCaptureOutEvent>(OnPointerCaptureOut);
        }

        protected override void UnregisterCallbacksFromTarget()
        {
            target.UnregisterCallback<PointerDownEvent>(OnPointerDown);
            target.UnregisterCallback<PointerMoveEvent>(OnPointerMove);
            target.UnregisterCallback<PointerUpEvent>(OnPointerUp);
            target.UnregisterCallback<PointerCaptureOutEvent>(OnPointerCaptureOut);
        }

        private void OnPointerDown(PointerDownEvent evt)
        {
            if (locked || evt.button != (int)MouseButton.LeftMouse) return;

            if (evt.clickCount == 2)
            {
                SpinPicked?.Invoke(Vector2.zero);
                return;
            }

            // Capturing keeps the drag alive when the pointer slips off the small disc.
            dragging = true;
            target.CapturePointer(evt.pointerId);
            PickSpinAt(evt.localPosition);
        }

        private void OnPointerMove(PointerMoveEvent evt)
        {
            if (dragging && !locked) PickSpinAt(evt.localPosition);
        }

        private void OnPointerUp(PointerUpEvent evt)
        {
            if (dragging) target.ReleasePointer(evt.pointerId);
        }

        private void OnPointerCaptureOut(PointerCaptureOutEvent evt)
        {
            dragging = false;
        }

        private void PickSpinAt(Vector2 localPosition)
        {
            Vector2 size = target.layout.size;
            float travel = size.x * TravelPercent / 100f;

            // UI y points down, table spin y points up (follow).
            var fromCenter = new Vector2(localPosition.x - size.x * 0.5f, size.y * 0.5f - localPosition.y);
            SpinPicked?.Invoke(Vector2.ClampMagnitude(fromCenter / travel, 1f));
        }
    }
}
