using Billiards.Core;
using UnityEngine.UIElements;

namespace Billiards.Presentation
{
    /// <summary>One side of the top bar: name, racks won, and in 8-ball the balls that player still needs.</summary>
    public sealed class PlayerPanel
    {
        private const int GroupSize = 7;
        private const int FirstSolid = 1;
        private const int FirstStripe = 9;

        private readonly VisualElement root;
        private readonly Label nameLabel;
        private readonly Label detailLabel;
        private readonly Label racksLabel;
        private readonly VisualElement pipRow;
        private readonly BallPip[] groupPips = new BallPip[GroupSize];
        private readonly BallPip eightPip = new BallPip();

        private int shownRacks = -1;
        private int shownRaceTo = -1;

        public PlayerPanel(VisualElement root)
        {
            this.root = root;
            nameLabel = root.Q<Label>("nameLabel");
            detailLabel = root.Q<Label>("detailLabel");
            racksLabel = root.Q<Label>("racksLabel");
            pipRow = root.Q<VisualElement>("pipRow");
            AddPips();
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

        public void ShowEightBall(int player, MatchSnapshot match)
        {
            BallGroup group = match.GroupOf(player);
            pipRow.RemoveFromClassList("hidden");
            detailLabel.text = NameOf(group);
            detailLabel.RemoveFromClassList("player__detail--warning");

            ShowGroupPips(group, match);
            eightPip.ShowBall(BallSet.Eight, !match.IsPocketed(BallSet.Eight));
            eightPip.SetTarget(match.IsOnEight(player));
        }

        public void ShowNineBall(int player, MatchSnapshot match)
        {
            bool onTwoFouls = HudText.IsOnTwoFouls(match, player);
            pipRow.AddToClassList("hidden");
            detailLabel.text = onTwoFouls ? "On two fouls" : "";
            detailLabel.EnableInClassList("player__detail--warning", onTwoFouls);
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
                else groupPips[i].ShowBall(ballId, !match.IsPocketed(ballId));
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
