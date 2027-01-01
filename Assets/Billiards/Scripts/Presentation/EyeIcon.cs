using UnityEngine;
using UnityEngine.UIElements;

namespace Billiards.Presentation
{
    /// <summary>An eye, lit while its player sees the aim lines. Painted in the text colour of the element.</summary>
    public sealed class EyeIcon : VisualElement
    {
        private const float LineWidth = 2.5f;

        private bool isOn;

        public EyeIcon()
        {
            AddToClassList("eye");
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        public void SetOn(bool newIsOn)
        {
            if (newIsOn == isOn) return;

            isOn = newIsOn;
            EnableInClassList("eye--on", isOn);
            MarkDirtyRepaint(); // a new colour alone does not repaint
        }

        private void Draw(MeshGenerationContext context)
        {
            Painter2D painter = context.painter2D;
            Vector2 center = contentRect.center;
            float halfWidth = contentRect.width * 0.42f;
            var left = new Vector2(center.x - halfWidth, center.y);
            var right = new Vector2(center.x + halfWidth, center.y);

            painter.strokeColor = resolvedStyle.color;
            painter.lineWidth = LineWidth;
            painter.lineJoin = LineJoin.Round; // the corners are so sharp that a mitre would stick out as a spike
            painter.lineCap = LineCap.Round;
            painter.BeginPath();
            painter.MoveTo(left);
            painter.QuadraticCurveTo(new Vector2(center.x, center.y - halfWidth * 1.15f), right);
            painter.QuadraticCurveTo(new Vector2(center.x, center.y + halfWidth * 1.15f), left);
            painter.Stroke();
            BallPainter.FillCircle(painter, center, halfWidth * 0.3f, resolvedStyle.color);
        }
    }
}
