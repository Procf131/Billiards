using UnityEngine;
using UnityEngine.UIElements;

namespace Billiards.Presentation
{
    /// <summary>
    /// Good shots in a row as seven dots. The bigger ones are the shots that bring free help. Painted in the
    /// text colour of the element.
    /// </summary>
    public sealed class StreakMeter : VisualElement
    {
        private const float SmallRadius = 4f;
        private const float RewardRadius = 7f;

        private int streak;

        public StreakMeter()
        {
            AddToClassList("streak");
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        public void Show(int newStreak)
        {
            if (newStreak == streak) return;

            streak = newStreak;
            MarkDirtyRepaint();
        }

        private void Draw(MeshGenerationContext context)
        {
            Painter2D painter = context.painter2D;
            Color color = resolvedStyle.color;
            float step = contentRect.width / StreakRewards.Longest;
            for (int shot = 1; shot <= StreakRewards.Longest; shot++)
            {
                var center = new Vector2((shot - 0.5f) * step, contentRect.height * 0.5f);
                float radius = StreakRewards.At(shot).HasValue ? RewardRadius : SmallRadius;
                bool reached = shot <= streak;
                BallPainter.FillCircle(painter, center, radius, BallPainter.WithAlpha(color, reached ? 1f : 0.12f));
            }
        }
    }
}
