using Billiards.Core;

namespace Billiards.Game
{
    /// <summary>
    /// Decides what the camera shows: the player's own choice as far as the match leaves one. Putting down the
    /// cue ball has a choice of its own, because most people want to see the whole table for it.
    /// </summary>
    internal sealed class ViewControl
    {
        private CameraView chosen = CameraView.TopDown;

        public ViewRule Rule { get; set; } = ViewRule.Both;

        /// <summary>The player has left the cue to look at the table.</summary>
        public bool IsWalking { get; set; }

        public CameraView Current
        {
            get
            {
                switch (Rule)
                {
                    case ViewRule.TopDownOnly: return CameraView.TopDown;
                    case ViewRule.SightsOnly: return CameraView.Sights;
                    default: return chosen;
                }
            }
        }

        /// <summary>Who plays down the cue takes the white in the hand and walks, unless they prefer the view from above.</summary>
        public CameraView ForPlacing => PlayerOptions.PlaceByHand ? Current : CameraView.TopDown;

        public CameraView Other => Current == CameraView.TopDown ? CameraView.Sights : CameraView.TopDown;

        /// <summary>In a match without the top view, peeking is for looking only.</summary>
        public bool IsOnlyLooking => Rule == ViewRule.SightsOnly && KeyBindings.IsHeld(GameAction.Peek);

        /// <summary>Returns false if the match doesn't allow another view, or nothing changes.</summary>
        public bool Choose(CameraView view)
        {
            if (Rule != ViewRule.Both || view == chosen) return false;
            chosen = view;
            return true;
        }

        /// <summary>The other view for putting down the cue ball. Returns false if the match doesn't allow it.</summary>
        public bool SwitchForPlacing()
        {
            if (Current == CameraView.TopDown) return false;
            PlayerOptions.PlaceByHand = !PlayerOptions.PlaceByHand;
            return true;
        }

        public CameraMode ModeFor(TurnStage stage, bool isCueBallStruck)
        {
            if (stage == TurnStage.Menu) return CameraMode.Menu;

            CameraView view = stage == TurnStage.PlacingCueBall ? ForPlacing : Current;
            if (KeyBindings.IsHeld(GameAction.Peek)) return CameraMode.TopDown;
            if (IsWalking) return CameraMode.Walk;
            if (view == CameraView.TopDown) return CameraMode.TopDown;

            bool isRunning = stage == TurnStage.Simulating && isCueBallStruck;
            bool isOver = stage == TurnStage.RackOver || stage == TurnStage.MatchOver;
            return isRunning || isOver ? CameraMode.Watch : CameraMode.Sights;
        }
    }
}
