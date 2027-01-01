using Billiards.Game;
using Billiards.Progress;
using UnityEngine;
using UnityEngine.UIElements;

namespace Billiards.Presentation
{
    /// <summary>
    /// The tricks that were found for a player with the help "Trick play", one card at a time: what it is, where
    /// it ends and how to hit it. Once a card is taken, it also marks the right power on the power bar.
    /// </summary>
    public sealed class TrickCard : MonoBehaviour
    {
        [SerializeField] private UIDocument document;
        [SerializeField] private GameController game;

        private StarRow stars;
        private VisualElement card;
        private Label nameLabel;
        private Label detailsLabel;
        private Label pointsLabel;
        private VisualElement powerWindow;

        private void OnEnable()
        {
            VisualElement root = document.rootVisualElement;
            card = root.Q<VisualElement>("trickCard");
            nameLabel = card.Q<Label>("trickNameLabel");
            detailsLabel = card.Q<Label>("trickDetailsLabel");
            pointsLabel = card.Q<Label>("trickPointsLabel");
            powerWindow = root.Q<VisualElement>("powerWindow");
            card.Q<StarRow>()?.RemoveFromHierarchy();
            stars = new StarRow();
            card.Insert(card.IndexOf(nameLabel) + 1, stars);

            game.StateChanged += Refresh;
            game.Tricks.Changed += Refresh;
        }

        private void OnDisable()
        {
            game.StateChanged -= Refresh;
            game.Tricks.Changed -= Refresh;
        }

        private void Refresh()
        {
            TrickPlay tricks = game.Tricks;
            bool isAiming = game.Stage == TurnStage.Aiming && !game.IsWatching;
            bool isPutAway = tricks.Stage == TrickStage.None && tricks.Offers.Count > 0 && !game.IsSandbox; // there it costs nothing to look again
            bool isVisible = isAiming && (tricks.Stage != TrickStage.None || isPutAway);

            card.EnableInClassList("hidden", !isVisible);
            powerWindow.EnableInClassList("hidden", !isAiming || tricks.Stage != TrickStage.Ready);
            if (!isVisible) return;

            if (tricks.Current.HasValue) ShowTrick(tricks.Current.Value, tricks.Stage == TrickStage.Ready);
            else ShowNotice(isPutAway ? TrickStage.None : tricks.Stage);
        }

        private void ShowTrick(SuggestedShot trick, bool isTaken)
        {
            nameLabel.text = trick.Name;
            stars.Show(trick.Stars);
            stars.RemoveFromClassList("hidden");
            detailsLabel.text = isTaken
                ? "Aim along the line and let go in the green"
                : TrickText.Describe(trick, game.Settings.Mode);
            pointsLabel.text = $"+{trick.Points}";
            if (isTaken) MarkPower(trick);
        }

        private void MarkPower(SuggestedShot trick)
        {
            float from = Mathf.Max(0f, trick.Power01 - trick.PowerTolerance);
            float to = Mathf.Min(1f, trick.Power01 + trick.PowerTolerance);
            powerWindow.style.left = Length.Percent(from * 100f);
            powerWindow.style.width = Length.Percent((to - from) * 100f);
        }

        private void ShowNotice(TrickStage stage)
        {
            nameLabel.text = "Trick play";
            stars.AddToClassList("hidden");
            pointsLabel.text = "";
            switch (stage)
            {
                case TrickStage.Searching: detailsLabel.text = "Looking for tricks on this table..."; break;
                case TrickStage.NothingFound: detailsLabel.text = game.IsSandbox ? "No good trick here. Aim at another ball or move one." : $"No good trick on this table. You get {PerkBank.PriceOf(Perk.TrickPlay)} points back."; break;
                default: detailsLabel.text = $"Press {KeyMap.LabelOf(GameAction.Perk2)} to see the tricks again"; break;
            }
        }
    }
}
