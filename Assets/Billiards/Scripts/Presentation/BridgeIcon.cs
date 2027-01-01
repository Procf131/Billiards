using Billiards.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Billiards.Presentation
{
    /// <summary>
    /// A bridge hand from the side: the cue as a line, the hand below it. Painted in the text colour, on a
    /// grid of 32 x 32 with the cloth at the bottom.
    /// </summary>
    public sealed class BridgeIcon : VisualElement
    {
        private const float GridSize = 32f;
        private const float LineWidth = 2.5f;

        private readonly Bridge bridge;
        private Painter2D painter;

        public BridgeIcon(Bridge bridge)
        {
            this.bridge = bridge;
            AddToClassList("bridge__icon");
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        private void Draw(MeshGenerationContext context)
        {
            painter = context.painter2D;
            painter.strokeColor = resolvedStyle.color;
            painter.lineWidth = LineWidth;
            painter.lineCap = LineCap.Round;
            painter.lineJoin = LineJoin.Round;

            switch (bridge)
            {
                case Bridge.Open: DrawOpen(); break;
                case Bridge.HighOpen: DrawHighOpen(); break;
                case Bridge.Closed: DrawClosed(); break;
                case Bridge.Rail: DrawRail(); break;
                case Bridge.Rest: DrawRest(); break;
            }
        }

        // A flat hand with the cue lying low in the notch of the thumb.
        private void DrawOpen()
        {
            Line(2f, 19f, 30f, 19f);
            Line(6f, 27f, 12f, 23f, 20f, 23f, 26f, 27f);
        }

        // Raised on the fingertips.
        private void DrawHighOpen()
        {
            Line(2f, 10f, 30f, 10f);
            Line(8f, 27f, 12f, 15f, 20f, 15f, 24f, 27f);
            Line(16f, 15f, 16f, 27f);
        }

        // A finger looped around the cue.
        private void DrawClosed()
        {
            Line(2f, 16f, 30f, 16f);
            Line(6f, 27f, 11f, 22f, 21f, 22f, 26f, 27f);
            painter.BeginPath();
            painter.Arc(At(16f, 16f), 6f * Scale, Angle.Degrees(0f), Angle.Degrees(360f));
            painter.ClosePath();
            painter.Stroke();
        }

        // The hand lies on the wood, one step above the cloth.
        private void DrawRail()
        {
            Line(2f, 12f, 30f, 12f);
            Line(16f, 27f, 16f, 20f, 2f, 20f);
            Line(5f, 16f, 13f, 16f);
            Line(16f, 27f, 30f, 27f);
        }

        // The cross on a stick.
        private void DrawRest()
        {
            Line(2f, 14f, 30f, 14f);
            Line(11f, 8f, 21f, 20f);
            Line(21f, 8f, 11f, 20f);
            Line(16f, 14f, 28f, 27f);
        }

        private float Scale => contentRect.width / GridSize;

        private Vector2 At(float x, float y)
        {
            return contentRect.min + new Vector2(x, y) * Scale;
        }

        /// <param name="points">x and y in turn.</param>
        private void Line(params float[] points)
        {
            painter.BeginPath();
            painter.MoveTo(At(points[0], points[1]));
            for (int i = 2; i < points.Length; i += 2) painter.LineTo(At(points[i], points[i + 1]));
            painter.Stroke();
        }
    }
}
