using Billiards.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Billiards.Presentation
{
    /// <summary>
    /// The word "billiards" drawn from straight stems and circles, with an eight ball and a nine ball as the
    /// dots of the two i's. Sizes are in design units; the drawing scales with the width of the element.
    /// </summary>
    public sealed class Wordmark : VisualElement
    {
        private const float Stroke = 13f;
        private const float Half = Stroke * 0.5f;
        private const float BowlRadius = 22f; // of the middle of the stroke
        private const float LetterGap = 14f;

        // Heights above the line the letters stand on.
        private const float SmallLetter = 2f * BowlRadius + Stroke;
        private const float TallLetter = 90f;
        private const float DotHeight = 75f;
        private const float DotRadius = 12.5f;

        private const float BowlLetterWidth = SmallLetter;
        private const float WidthOfR = 37f;
        private const float WidthOfS = 46f;
        private const float WordWidth =
            3f * BowlLetterWidth + 4f * Stroke + WidthOfR + WidthOfS + 8f * LetterGap;

        private Painter2D painter;
        private float scale;
        private float x; // left edge of the next letter

        public Wordmark()
        {
            AddToClassList("wordmark");
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        private void Draw(MeshGenerationContext context)
        {
            painter = context.painter2D;
            scale = contentRect.width / WordWidth;
            x = 0f;

            DrawB();
            DrawI(BallSet.Eight);
            DrawL();
            DrawL();
            DrawI(BallSet.Nine);
            DrawA();
            DrawR();
            DrawD();
            DrawS();
        }

        private void DrawB()
        {
            DrawStem(x + Half, TallLetter);
            DrawBowl();
            Advance(BowlLetterWidth);
        }

        private void DrawD()
        {
            DrawBowl();
            DrawStem(x + BowlLetterWidth - Half, TallLetter);
            Advance(BowlLetterWidth);
        }

        private void DrawA()
        {
            DrawBowl();
            DrawStem(x + BowlLetterWidth - Half, SmallLetter);
            Advance(BowlLetterWidth);
        }

        private void DrawL()
        {
            DrawStem(x + Half, TallLetter);
            Advance(Stroke);
        }

        private void DrawI(int dotBall)
        {
            DrawStem(x + Half, SmallLetter);
            BallPainter.DrawBall(
                painter, At(x + Half, DotHeight), DotRadius * scale, GameMode.EightBall, dotBall, resolvedStyle.color);
            Advance(Stroke);
        }

        // The arm is the upper left part of the same circle the other letters use.
        private void DrawR()
        {
            DrawStem(x + Half, SmallLetter);
            BeginStroke();
            painter.Arc(BowlCenter(), BowlRadius * scale, Angle.Degrees(180f), Angle.Degrees(305f));
            painter.Stroke();
            Advance(WidthOfR);
        }

        // Three level lines joined by a half circle on the left and one on the right.
        private void DrawS()
        {
            const float radius = BowlRadius * 0.5f;
            const float top = SmallLetter - Half;
            const float bottom = Half;
            float left = x + Half + radius;
            float right = x + WidthOfS - Half - radius;

            BeginStroke();
            painter.MoveTo(At(x + WidthOfS - 3f, top));
            painter.LineTo(At(left, top));
            painter.Arc(At(left, top - radius), radius * scale,
                Angle.Degrees(270f), Angle.Degrees(90f), ArcDirection.CounterClockwise);
            painter.LineTo(At(right, bottom + 2f * radius));
            painter.Arc(At(right, bottom + radius), radius * scale, Angle.Degrees(270f), Angle.Degrees(450f));
            painter.LineTo(At(x + 1f, bottom));
            painter.Stroke();
        }

        private void DrawStem(float center, float height)
        {
            BeginStroke();
            painter.MoveTo(At(center, 0f));
            painter.LineTo(At(center, height));
            painter.Stroke();
        }

        private void DrawBowl()
        {
            BeginStroke();
            painter.Arc(BowlCenter(), BowlRadius * scale, Angle.Degrees(0f), Angle.Degrees(360f));
            painter.ClosePath();
            painter.Stroke();
        }

        // Set every time, because drawing a ball in between changes the pen.
        private void BeginStroke()
        {
            painter.strokeColor = resolvedStyle.color;
            painter.lineWidth = Stroke * scale;
            painter.lineCap = LineCap.Butt;
            painter.BeginPath();
        }

        private Vector2 BowlCenter()
        {
            return At(x + Half + BowlRadius, Half + BowlRadius);
        }

        // UI y points down, letters stand on a line and grow up.
        private Vector2 At(float designX, float height)
        {
            return new Vector2(designX, TallLetter - height) * scale;
        }

        private void Advance(float letterWidth)
        {
            x += letterWidth + LetterGap;
        }
    }
}
