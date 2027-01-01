using Billiards.Core;

namespace Billiards.Game
{
    /// <summary>
    /// Decides what the camera shows: the player's own choice as far as the match leaves one, and the top view
    /// whenever the table has to be seen as a whole.
    /// </summary>
    internal sealed class ViewControl
    {
        private CameraView chosen = CameraView.TopDown;

        public ViewRule Rule { get; set; } = ViewRule.Both;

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

        public CameraMode ModeFor(TurnStage stage, bool isCueBallStruck)
        {
            if (stage == TurnStage.Menu) return CameraMode.Menu;

            bool needsOverview = stage == TurnStage.Choosing || stage == TurnStage.PlacingCueBall;
            if (Current == CameraView.TopDown || needsOverview || KeyBindings.IsHeld(GameAction.Peek)) return CameraMode.TopDown;

            bool isBehindCueBall = stage == TurnStage.Aiming || (stage == TurnStage.Simulating && !isCueBallStruck);
            return isBehindCueBall ? CameraMode.Sights : CameraMode.Watch;
        }
    }
}
