using System;
using System.Collections.Generic;
using Billiards.Game;
using Billiards.Progress;
using UnityEngine.UIElements;

namespace Billiards.Presentation
{
    /// <summary>One player's trick points: the balance, what it can buy, and what the last shot earned.</summary>
    public sealed class PlayerTricks
    {
        private const long AwardsVisibleMilliseconds = 5000;

        // The hotkeys belong to the perks in this order.
        private static readonly Perk[] Perks = { Perk.LongLines, Perk.TrickSpotter, Perk.SteadyHand };
        private static readonly GameAction[] Keys = { GameAction.Perk1, GameAction.Perk2, GameAction.Perk3 };

        private readonly VisualElement root;
        private readonly Label pointsLabel;
        private readonly VisualElement perkList;
        private readonly VisualElement awardList;
        private readonly Button[] perkButtons = new Button[Perks.Length];
        private readonly IVisualElementScheduledItem hideAwards;
        private int shownPoints = -1;
        private int shownStreak = -1;

        public PlayerTricks(VisualElement root, Action<Perk> buy)
        {
            this.root = root;
            pointsLabel = root.Q<Label>("trickPointsLabel");
            perkList = root.Q<VisualElement>("perkList");
            awardList = root.Q<VisualElement>("awardList");
            hideAwards = awardList.schedule.Execute(() => awardList.RemoveFromClassList("awards--visible"));
            hideAwards.Pause();

            perkList.Clear();
            for (int i = 0; i < Perks.Length; i++)
            {
                perkButtons[i] = BuildPerk(Perks[i], Keys[i], buy);
                perkList.Add(perkButtons[i]);
            }
        }

        public void SetVisible(bool isVisible)
        {
            root.EnableInClassList("hidden", !isVisible);
        }

        /// <param name="mayBuy">Only the player who is about to shoot sees the shop.</param>
        public void Show(PerkBank bank, int player, bool mayBuy)
        {
            ShowPoints(bank.PointsOf(player), bank.StreakOf(player));
            perkList.EnableInClassList("hidden", !mayBuy);
            if (!mayBuy) return;

            for (int i = 0; i < Perks.Length; i++)
            {
                bool isBought = bank.IsActive(player, Perks[i]);
                perkButtons[i].EnableInClassList("perk--bought", isBought);
                perkButtons[i].SetEnabled(isBought || bank.CanBuy(player, Perks[i]));
            }
        }

        public void ShowAwards(int totalPoints, IReadOnlyList<TrickAward> awards)
        {
            awardList.Clear();
            foreach (TrickAward award in awards) AddAward($"+{award.Points} {award.Name}");
            if (awards.Count > 1) AddAward($"= {totalPoints}");
            awardList.AddToClassList("awards--visible");
            hideAwards.ExecuteLater(AwardsVisibleMilliseconds);
        }

        private void ShowPoints(int points, int streak)
        {
            if (points == shownPoints && streak == shownStreak) return;

            shownPoints = points;
            shownStreak = streak;
            pointsLabel.text = streak > 1 ? $"{points} pts, {streak} in a row" : $"{points} pts";
        }

        private void AddAward(string text)
        {
            var label = new Label(text) { pickingMode = PickingMode.Ignore };
            label.AddToClassList("award");
            awardList.Add(label);
        }

        private static Button BuildPerk(Perk perk, GameAction action, Action<Perk> buy)
        {
            var button = new Button(() => buy(perk)) { focusable = false };
            button.AddToClassList("perk");
            button.Add(MakeLabel("", "key", KeyCaps.NameFor(action)));
            button.Add(MakeLabel(TrickText.NameOf(perk), "perk__name", null));
            button.Add(MakeLabel(PerkBank.PriceOf(perk).ToString(), "perk__price", null));
            return button;
        }

        private static Label MakeLabel(string text, string className, string name)
        {
            var label = new Label(text) { name = name, pickingMode = PickingMode.Ignore };
            label.AddToClassList(className);
            return label;
        }
    }
}
