using Billiards.Core;
using UnityEngine.UIElements;

namespace Billiards.Presentation
{
    /// <summary>Snooker facts in the middle of the top bar: ball on, current break, points left on the table.</summary>
    public sealed class SnookerRow
    {
        private const int ColourCount = 6;

        private readonly VisualElement row;
        private readonly Label ballOnLabel;
        private readonly Label breakLabel;
        private readonly Label pointsLeftLabel;
        private readonly BallPip[] pips = new BallPip[ColourCount];

        private int shownBreak = -1;
        private int shownPointsLeft = -1;

        public SnookerRow(VisualElement row)
        {
            this.row = row;
            ballOnLabel = row.Q<Label>("ballOnLabel");
            breakLabel = row.Q<Label>("breakLabel");
            pointsLeftLabel = row.Q<Label>("pointsLeftLabel");

            VisualElement pipRow = row.Q<VisualElement>("ballOnPips");
            pipRow.Clear();
            for (int i = 0; i < ColourCount; i++)
            {
                pips[i] = new BallPip();
                pipRow.Add(pips[i]);
            }
        }

        public void SetVisible(bool isVisible)
        {
            row.EnableInClassList("hidden", !isVisible);
        }

        public void Show(MatchSnapshot match)
        {
            ShowBallOn(match);

            // Building texts allocates, and refreshes can come every frame.
            int pointsLeft = SnookerText.PointsLeft(match);
            if (match.BreakPoints != shownBreak)
            {
                shownBreak = match.BreakPoints;
                breakLabel.text = "Break " + shownBreak;
            }
            if (pointsLeft != shownPointsLeft)
            {
                shownPointsLeft = pointsLeft;
                pointsLeftLabel.text = pointsLeft + " left";
            }
        }

        // One dot for a red or a certain colour, all six when any colour will do.
        private void ShowBallOn(MatchSnapshot match)
        {
            bool anyColour = match.BallOn == BallOn.AnyColour;
            int single = SnookerText.BallIdOf(match.BallOn);
            for (int i = 0; i < ColourCount; i++)
            {
                bool isVisible = anyColour || (i == 0 && single > 0);
                pips[i].EnableInClassList("hidden", !isVisible);
                if (isVisible) pips[i].ShowBall(GameMode.Snooker, anyColour ? SnookerSet.Yellow + i : single, true);
            }

            ballOnLabel.text = SnookerText.BallOnName(match);
            ballOnLabel.EnableInClassList("facts__text--accent", match.FreeBall);
        }
    }
}
