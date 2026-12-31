using System;
using Billiards.Core;

namespace Billiards.Game
{
    /// <summary>A shot somebody recommends, complete enough to play it.</summary>
    public struct SuggestedShot
    {
        /// <summary>Direction, speed, tip position and cue angle.</summary>
        public CueStrike Strike;

        /// <summary>The same speed as a position of the power bar, 0..1.</summary>
        public float Power01;
        public ShotCall Call;
    }

    /// <summary>
    /// Finds spectacular shots for the player who bought that help. The computer opponent implements it and
    /// registers itself at GameController.TrickSpotter, because the game loop doesn't know the computer.
    /// </summary>
    public interface ITrickSpotter
    {
        /// <summary>
        /// Starts looking at the table as it is now. Calls back at most once, any number of frames later; not at
        /// all if there is nothing to show. Asking again drops the search before.
        /// </summary>
        void FindTrickShot(Action<SuggestedShot> found);
    }
}
