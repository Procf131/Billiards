using Billiards.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Billiards.Presentation
{
    /// <summary>Draws flat pool balls into the UI. The colours come straight from Palette.</summary>
    internal static class BallPainter
    {
        private const float OutlineWidth = 1.5f;
        private const float StripeHalfAngle = 33f;

        public static void DrawBall(Painter2D painter, Vector2 center, float radius, int ballId)
        {
            Color color = Palette.BallColor(ballId);
            bool striped = BallSet.GroupOf(ballId) == BallGroup.Stripes;

            FillCircle(painter, center, radius, striped ? Palette.Ivory : color);
            if (striped) FillStripe(painter, center, radius, color);
            if (ballId == BallSet.Eight) FillCircle(painter, center, radius * 0.42f, Palette.Ivory);
            DrawOutline(painter, center, radius);
        }

        public static void FillCircle(Painter2D painter, Vector2 center, float radius, Color color)
        {
            painter.fillColor = color;
            painter.BeginPath();
            painter.Arc(center, radius, Angle.Degrees(0f), Angle.Degrees(360f));
            painter.Fill();
        }

        /// <summary>Keeps dark balls visible on dark panels.</summary>
        public static void DrawOutline(Painter2D painter, Vector2 center, float radius)
        {
            painter.strokeColor = WithAlpha(Palette.Ivory, 0.35f);
            painter.lineWidth = OutlineWidth;
            painter.BeginPath();
            painter.Arc(center, radius, Angle.Degrees(0f), Angle.Degrees(360f));
            painter.ClosePath();
            painter.Stroke();
        }

        public static Color WithAlpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }

        // Two opposite arcs in one path: the straight lines joining them are the edges of the band.
        private static void FillStripe(Painter2D painter, Vector2 center, float radius, Color color)
        {
            painter.fillColor = color;
            painter.BeginPath();
            painter.Arc(center, radius, Angle.Degrees(-StripeHalfAngle), Angle.Degrees(StripeHalfAngle));
            painter.Arc(center, radius, Angle.Degrees(180f - StripeHalfAngle), Angle.Degrees(180f + StripeHalfAngle));
            painter.ClosePath();
            painter.Fill();
        }
    }
}
