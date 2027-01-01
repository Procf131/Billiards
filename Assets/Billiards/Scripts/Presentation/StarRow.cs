using UnityEngine;
using UnityEngine.UIElements;

namespace Billiards.Presentation
{
    /// <summary>One to three stars. Painted, because not every font has a star.</summary>
    public sealed class StarRow : VisualElement
    {
        private const int Count = 3;
        private const int Points = 5;
        private const float InnerShare = 0.45f;

        private int stars;

        public StarRow()
        {
            AddToClassList("stars");
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        public void Show(int newStars)
        {
            if (newStars == stars) return;

            stars = newStars;
            MarkDirtyRepaint();
        }

        private void Draw(MeshGenerationContext context)
        {
            float step = contentRect.width / Count;
            for (int i = 0; i < Count; i++)
            {
                var center = new Vector2((i + 0.5f) * step, contentRect.height * 0.52f);
                DrawStar(context.painter2D, center, step * 0.45f, i < stars ? 1f : 0.12f);
            }
        }

        private void DrawStar(Painter2D painter, Vector2 center, float radius, float alpha)
        {
            painter.fillColor = BallPainter.WithAlpha(resolvedStyle.color, alpha);
            painter.BeginPath();
            for (int i = 0; i < Points * 2; i++)
            {
                float angle = Mathf.PI * i / Points;
                float length = i % 2 == 0 ? radius : radius * InnerShare;
                Vector2 corner = center + new Vector2(Mathf.Sin(angle), -Mathf.Cos(angle)) * length;
                if (i == 0) painter.MoveTo(corner);
                else painter.LineTo(corner);
            }
            painter.ClosePath();
            painter.Fill();
        }
    }
}
