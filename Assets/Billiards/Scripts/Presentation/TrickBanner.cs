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

        private readonly int[] lastStreaks = new int[2];
        private VisualElement banner;
        private Label headline;
        private Label details;
        private IVisualElementScheduledItem hideTimer;
        private string earnedHeadline;
        private string earnedDetails;

        private void OnEnable()
        {
            banner = document.rootVisualElement.Q<VisualElement>("trickBanner");
            headline = banner.Q<Label>("bannerHeadline");
            details = banner.Q<Label>("bannerDetails");
            hideTimer = banner.schedule.Execute(() => banner.RemoveFromClassList("banner--visible"));
            hideTimer.Pause();
            game.TricksScored += OnTricksScored;
            game.StateChanged += OnStateChanged;
        }

        private void OnDisable()
        {
            hideTimer.Pause();
            game.TricksScored -= OnTricksScored;
            game.StateChanged -= OnStateChanged;
        }

        private void OnTricksScored(int points, IReadOnlyList<TrickAward> awards)
        {
            if (awards.Count == 0) return;
            earnedHeadline = TrickText.Headline(awards);
            earnedDetails = $"+{points} points";
        }

        // Waits for the StateChanged after the shot, to tell about trick and streak in one go.
        private void OnStateChanged()
        {
            if (game.Perks == null) return;

            int milestone = FindMilestone();
            if (earnedHeadline == null && milestone == 0) return;

            string reward = milestone == 0 ? null : TrickText.FreeHelp(StreakRewards.At(milestone).Value);
            if (earnedHeadline == null) Show(milestone + " in a row", reward);
            else Show(earnedHeadline, reward == null ? earnedDetails : earnedDetails + ", " + reward);
            earnedHeadline = null;
        }

        /// <summary>A streak that just reached a reward, or 0.</summary>
        private int FindMilestone()
        {
            int milestone = 0;
            for (int player = 0; player < lastStreaks.Length; player++)
            {
                int streak = game.Perks.StreakOf(player);
                if (streak > lastStreaks[player] && StreakRewards.At(streak).HasValue) milestone = streak;
                lastStreaks[player] = streak;
            }
            return milestone;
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
