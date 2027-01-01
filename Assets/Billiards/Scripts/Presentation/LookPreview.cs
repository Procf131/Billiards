using Billiards.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Billiards.Presentation
{
    /// <summary>Fills the sample on the Look page with the painted pieces that UXML cannot contain.</summary>
    internal static class LookPreview
    {
        private const int BallCount = 7;

        public static void Build(VisualElement page)
        {
            VisualElement pips = page.Q<VisualElement>("previewPips");
            pips.Clear();
            for (int id = 1; id <= BallCount; id++)
            {
                var pip = new BallPip();
                pip.ShowBall(GameMode.EightBall, id, id % 3 != 0);
                pips.Add(pip);
            }

            VisualElement spin = page.Q<VisualElement>("previewSpin");
            spin.Clear();
            var ball = new SpinBall { pickingMode = PickingMode.Ignore };
            ball.Show(new Vector2(0.4f, 0.5f), false, false, Stance.Free, null);
            spin.Add(ball);
        }
    }
}
