using Billiards.Core;
using UnityEngine.UIElements;

namespace Billiards.Presentation
{
    /// <summary>
    /// One side of the top bar: name, racks won, whether the player sees aim lines, and what counts in this
    /// game: the balls that are left in 8-ball, the points in snooker.
    /// </summary>
    public sealed class PlayerPanel
    {
        private const int GroupSize = 7;
        private const int FirstSolid = 1;
        private const int FirstStripe = 9;

        private readonly VisualElement root;
        private readonly Label nameLabel;
        private readonly Label detailLabel;
        private readonly Label racksLabel;
        private readonly Label pointsLabel;
        private readonly Label modeLabel;
        private readonly EyeIcon eye = new EyeIcon();
        private readonly VisualElement pipRow;
        private readonly BallPip[] groupPips = new BallPip[GroupSize];
        private readonly BallPip eightPip = new BallPip();

        private int shownRacks = -1;
        private int shownRaceTo = -1;
        private int shownPoints = -1;

        public PlayerPanel(VisualElement root)
        {
            this.root = root;
            nameLabel = root.Q<Label>("nameLabel");
            detailLabel = root.Q<Label>("detailLabel");
            racksLabel = root.Q<Label>("racksLabel");
            pointsLabel = root.Q<Label>("pointsLabel");
            modeLabel = root.Q<Label>("modeLabel");
            pipRow = root.Q<VisualElement>("pipRow");
            AddPips();
            AddEye();
        }

        public void ShowTurn(string playerName, bool isActive)
        {
            nameLabel.text = playerName;
            root.EnableInClassList("player--active", isActive);
        }

        public void ShowRacks(int racksWon, int raceTo)
        {
            // Building the text allocates, and refreshes can come every frame.
            if (racksWon == shownRacks && raceTo == shownRaceTo) return;

            shownRacks = racksWon;
            shownRaceTo = raceTo;
            racksLabel.text = racksWon + " / " + raceTo;
        }

        /// <param name="seesLines">Right now, not just allowed to.</param>
        public void ShowLines(string modeName, bool seesLines)
        {
            modeLabel.text = modeName;
            eye.SetOn(seesLines);
        }

        public void ShowEightBall(int player, MatchSnapshot match)
        {
            BallGroup group = match.GroupOf(player);
            ShowDetail(NameOf(group), false);
            ShowPips(true);
            ShowGroupPips(group, match);
            eightPip.ShowBall(match.Mode, BallSet.Eight, !match.IsPocketed(BallSet.Eight));
            eightPip.SetTarget(match.IsOnEight(player));
        }

        public void ShowNineBall(int player, MatchSnapshot match)
        {
            bool onTwoFouls = HudText.IsOnTwoFouls(match, player);
            ShowDetail(onTwoFouls ? "2 fouls" : "", onTwoFouls);
            ShowPips(false);
            pointsLabel.AddToClassList("hidden");
        }

        public void ShowSnooker(int player, MatchSnapshot match)
        {
            ShowDetail("", false);
            ShowPips(false);

            int points = match.PointsOf(player);
            if (points == shownPoints) return;
            shownPoints = points;
            pointsLabel.text = points.ToString();
        }

        private void ShowDetail(string text, bool isWarning)
        {
            detailLabel.text = text;
            detailLabel.EnableInClassList("player__detail--warning", isWarning);
        }

        // Balls and points share the same place.
        private void ShowPips(bool isVisible)
        {
            pipRow.EnableInClassList("hidden", !isVisible);
            pointsLabel.EnableInClassList("hidden", isVisible);
        }

        private void AddEye()
        {
            VisualElement row = root.Q<VisualElement>("linesRow");
            row.Q<EyeIcon>()?.RemoveFromHierarchy();
            row.Insert(0, eye);
        }

        private void AddPips()
        {
            pipRow.Clear();
            for (int i = 0; i < GroupSize; i++)
            {
                groupPips[i] = new BallPip();
                pipRow.Add(groupPips[i]);
            }

            eightPip.AddToClassList("pip--eight");
            pipRow.Add(eightPip);
        }

        private void ShowGroupPips(BallGroup group, MatchSnapshot match)
        {
            int firstBall = group == BallGroup.Stripes ? FirstStripe : FirstSolid;
            for (int i = 0; i < GroupSize; i++)
            {
                int ballId = firstBall + i;
                if (group == BallGroup.None) groupPips[i].ShowUnassigned();
                else groupPips[i].ShowBall(match.Mode, ballId, !match.IsPocketed(ballId));
            }
        }

        private static string NameOf(BallGroup group)
        {
            switch (group)
            {
                case BallGroup.Solids: return "Solids";
                case BallGroup.Stripes: return "Stripes";
                default: return "Open table";
            }
        }
    }
}
