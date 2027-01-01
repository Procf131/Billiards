using System.Collections.Generic;
using Billiards.Core;
using Billiards.Game;
using Billiards.Progress;
using UnityEngine;
using UnityEngine.UIElements;

namespace Billiards.Presentation
{
    /// <summary>
    /// The short, big headline after a trick or at a milestone of a streak. It shows up in the half of the
    /// screen where the cue ball is not.
    /// </summary>
    public sealed class TrickBanner : MonoBehaviour
    {
        private const long VisibleMilliseconds = 1900;

        [SerializeField] private UIDocument document;
        [SerializeField] private GameController game;
        [SerializeField] private Camera view;
        [SerializeField] private SoundPlayer sounds;

        private VisualElement banner;
        private Label headline;
        private Label details;
        private IVisualElementScheduledItem hideTimer;
        private string earnedHeadline;
        private string earnedDetails;
        private string plannedTrick;

        private void OnEnable()
        {
            banner = document.rootVisualElement.Q<VisualElement>("trickBanner");
            headline = banner.Q<Label>("bannerHeadline");
            details = banner.Q<Label>("bannerDetails");
            hideTimer = banner.schedule.Execute(() => banner.RemoveFromClassList("banner--visible"));
            hideTimer.Pause();
            game.TricksScored += OnTricksScored;
            game.TrickSucceeded += OnTrickSucceeded;
            game.PerkWon += OnPerkWon;
            game.SecondChanceUsed += OnSecondChanceUsed;
            game.StateChanged += OnStateChanged;
        }

        private void OnDisable()
        {
            hideTimer.Pause();
            game.TricksScored -= OnTricksScored;
            game.TrickSucceeded -= OnTrickSucceeded;
            game.PerkWon -= OnPerkWon;
            game.SecondChanceUsed -= OnSecondChanceUsed;
            game.StateChanged -= OnStateChanged;
        }

        private void OnTricksScored(int points, IReadOnlyList<TrickAward> awards)
        {
            if (awards.Count == 0) return;
            earnedHeadline = TrickText.Headline(awards);
            earnedDetails = $"+{points} points";
        }

        // A trick from the cards that worked. Its name is the headline, whatever else the shot was worth.
        private void OnTrickSucceeded(SuggestedShot trick)
        {
            plannedTrick = trick.Name + "!";
        }

        private void OnPerkWon(Perk perk)
        {
            string streak = game.Perks.StreakOf(game.Match.CurrentPlayer) + " in a row";
            earnedDetails = earnedHeadline == null
                ? TrickText.FreeHelp(perk)
                : $"{earnedDetails}, {streak}! {TrickText.FreeHelp(perk)}";
            earnedHeadline ??= streak;
            sounds.PlayStreak();
        }

        private void OnSecondChanceUsed()
        {
            earnedHeadline = "Second chance";
            earnedDetails = "That never happened. Try again!";
            sounds.PlayPerk();
        }

        // One shot can earn several things. The StateChanged after it tells about all of them in one go.
        private void OnStateChanged()
        {
            if (earnedHeadline == null && plannedTrick == null) return;

            Show(plannedTrick ?? earnedHeadline, earnedDetails);
            earnedHeadline = null;
            earnedDetails = "";
            plannedTrick = null;
        }

        private void Show(string title, string text)
        {
            headline.text = title;
            details.text = text;
            banner.EnableInClassList("banner--low", IsCueBallInUpperHalf());
            banner.AddToClassList("banner--visible");
            hideTimer.ExecuteLater(VisibleMilliseconds);
        }

        private bool IsCueBallInUpperHalf()
        {
            Vector2 cueBall = game.GetBall(BallSet.Cue).Position;
            return view.WorldToViewportPoint(TableSpace.ToWorld(cueBall)).y > 0.5f;
        }
    }
}
