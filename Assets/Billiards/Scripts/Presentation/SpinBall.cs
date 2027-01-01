using Billiards.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Billiards.Presentation
{
    /// <summary>
    /// The cue ball seen from the cue, with a red dot where the tip will hit. With realistic cueing it can also
    /// show in red where the tip would slip with this bridge hand.
    /// </summary>
    public sealed class SpinBall : VisualElement
    {
        // How far from the centre a full safe hit is drawn, as a share of the ball radius. The simple dial is
        // stretched for precision; the realistic one needs room outside for the miscue zone.
        private const float SimpleReach = 0.76f;
        private const float RealisticReach = 0.6f;
        private const int OutlineSteps = 48;

        private bool isRealistic;
        private bool showsSlipZone;
        private Stance stance = Stance.Free;
        private Vector2 tip;
        private Vector2? suggestion;

        public SpinBall()
        {
            AddToClassList("spin-ball");
            generateVisualContent += Draw;
        }

        private float Radius => contentRect.width * 0.5f;
        private float UnitLength => Radius * (isRealistic ? RealisticReach : SimpleReach);

        /// <summary>Safe to call every frame: repaints only when something changed.</summary>
        public void Show(Vector2 newTip, bool realistic, bool showSlipZone, Stance newStance, Vector2? newSuggestion)
        {
            bool sameLimits = newStance.MaxSide == stance.MaxSide
                && newStance.MaxFollow == stance.MaxFollow
                && newStance.MaxDraw == stance.MaxDraw;
            if (newTip == tip && realistic == isRealistic && showSlipZone == showsSlipZone && sameLimits && newSuggestion == suggestion) return;

            tip = newTip;
            isRealistic = realistic;
            showsSlipZone = showSlipZone;
            stance = newStance;
            suggestion = newSuggestion;
            MarkDirtyRepaint();
        }

        /// <summary>Tip position under a point of this element, in units of CueStrike.TipOffset.</summary>
        public Vector2 TipAt(Vector2 localPosition)
        {
            // UI y points down, follow is up.
            Vector2 fromCenter = localPosition - contentRect.center;
            return new Vector2(fromCenter.x, -fromCenter.y) / UnitLength;
        }

        private void Draw(MeshGenerationContext context)
        {
            Painter2D painter = context.painter2D;
            Vector2 center = contentRect.center;

            BallPainter.FillCircle(painter, center, Radius, Palette.Ivory);
            if (isRealistic && showsSlipZone) DrawSlipZone(painter, center);
            DrawCross(painter, center);
            if (suggestion.HasValue) DrawSuggestion(painter, PointOf(suggestion.Value));
            BallPainter.FillCircle(painter, PointOf(tip), Radius * 0.12f, Palette.Danger);
        }

        private Vector2 PointOf(Vector2 tipOffset)
        {
            return contentRect.center + new Vector2(tipOffset.x, -tipOffset.y) * UnitLength;
        }

        // The ball with a hole in it.
        private void DrawSlipZone(Painter2D painter, Vector2 center)
        {
            painter.fillColor = BallPainter.WithAlpha(Palette.Danger, 0.6f);
            painter.BeginPath();
            painter.Arc(center, Radius, Angle.Degrees(0f), Angle.Degrees(360f));
            painter.ClosePath();
            for (int i = 0; i <= OutlineSteps; i++)
            {
                float angle = 2f * Mathf.PI * i / OutlineSteps;
                var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                Vector2 point = PointOf(direction * stance.GripTowards(direction));
                if (i == 0) painter.MoveTo(point);
                else painter.LineTo(point);
            }
            painter.ClosePath();
            painter.Fill(FillRule.OddEven);
        }

        private void DrawCross(Painter2D painter, Vector2 center)
        {
            float arm = Radius * 0.76f;
            painter.strokeColor = BallPainter.WithAlpha(Palette.Wood, 0.35f);
            painter.lineWidth = 1.5f;
            painter.BeginPath();
            painter.MoveTo(new Vector2(center.x - arm, center.y));
            painter.LineTo(new Vector2(center.x + arm, center.y));
            painter.MoveTo(new Vector2(center.x, center.y - arm));
            painter.LineTo(new Vector2(center.x, center.y + arm));
            painter.Stroke();
        }

        private void DrawSuggestion(Painter2D painter, Vector2 point)
        {
            painter.strokeColor = Palette.Danger;
            painter.lineWidth = 2.5f;
            painter.BeginPath();
            painter.Arc(point, Radius * 0.17f, Angle.Degrees(0f), Angle.Degrees(360f));
            painter.ClosePath();
            painter.Stroke();
        }
    }
}
