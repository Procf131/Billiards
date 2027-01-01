using Billiards.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Billiards.Presentation
{
    /// <summary>One small ball in the top bar: filled while it is on the table, hollow once potted.</summary>
    public sealed class BallPip : VisualElement
    {
        private const int NoBall = -1;

        // Room between the drawn ball and the element's edge; the USS background shows there as a ring.
        private const float RingWidth = 3f;

        private GameMode mode;
        private int ballId = NoBall;
        private bool onTable;

        public BallPip()
        {
            AddToClassList("pip");
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        public void ShowBall(GameMode newMode, int newBallId, bool isOnTable)
        {
            if (mode == newMode && ballId == newBallId && onTable == isOnTable) return;

            mode = newMode;
            ballId = newBallId;
            onTable = isOnTable;
            MarkDirtyRepaint();
        }

        /// <summary>A neutral placeholder while nobody has solids or stripes yet.</summary>
        public void ShowUnassigned()
        {
            ShowBall(mode, NoBall, false);
        }

        public void SetTarget(bool isTarget)
        {
            EnableInClassList("pip--target", isTarget);
        }

        private void Draw(MeshGenerationContext context)
        {
            Painter2D painter = context.painter2D;
            Vector2 center = contentRect.center;
            float radius = contentRect.width * 0.5f - RingWidth;
            Color outline = resolvedStyle.color;

            if (onTable)
            {
                BallPainter.DrawBall(painter, center, radius, mode, ballId, outline);
                return;
            }

            if (ballId == NoBall)
            {
                BallPainter.FillCircle(painter, center, radius, BallPainter.WithAlpha(outline, 0.05f));
            }
            BallPainter.DrawOutline(painter, center, radius, outline);
        }
    }
}
