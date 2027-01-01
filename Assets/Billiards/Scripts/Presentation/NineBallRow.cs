using Billiards.Core;
using UnityEngine.UIElements;

namespace Billiards.Presentation
{
    /// <summary>Balls 1 to 9 in the middle of the top bar, with a ring around the one to hit first.</summary>
    public sealed class NineBallRow
    {
        private const int BallCount = 9;

        private readonly VisualElement row;
        private readonly BallPip[] pips = new BallPip[BallCount];

        public NineBallRow(VisualElement row)
        {
            this.row = row;
            row.Clear();
            for (int i = 0; i < BallCount; i++)
            {
                pips[i] = new BallPip();
                row.Add(pips[i]);
            }
        }

        public void SetVisible(bool isVisible)
        {
            row.EnableInClassList("hidden", !isVisible);
        }

        public void Show(MatchSnapshot match)
        {
            int target = match.LowestBall();
            for (int i = 0; i < BallCount; i++)
            {
                int ballId = i + 1;
                pips[i].ShowBall(match.Mode, ballId, !match.IsPocketed(ballId));
                pips[i].SetTarget(ballId == target);
            }
        }
    }
}
