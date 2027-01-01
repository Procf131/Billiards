using Billiards.Core;

namespace Billiards.Game
{
    /// <summary>Which view is shown: the player's own choice as far as the rules of the match leave one.</summary>
    internal sealed class ViewChoice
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

        /// <summary>Returns false if the match doesn't allow another view, or nothing changes.</summary>
        public bool Choose(CameraView view)
        {
            if (Rule != ViewRule.Both || view == chosen) return false;
            chosen = view;
            return true;
        }
    }
}
