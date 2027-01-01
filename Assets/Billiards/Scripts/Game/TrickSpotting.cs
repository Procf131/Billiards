using System;
using Billiards.Core;

namespace Billiards.Game
{
    /// <summary>A trick shot on the present table, complete enough to play it.</summary>
    public struct SuggestedShot
    {
        /// <summary>For the player, for example "Bank shot".</summary>
        public string Name;

        /// <summary>The ball the trick is about and the pocket it ends in, or -1.</summary>
        public int BallId;
        public int PocketIndex;

        /// <summary>How impressive it is, 1 to 3.</summary>
        public int Stars;

        /// <summary>Roughly what it earns, without streak or doubling.</summary>
        public int Points;

        /// <summary>Direction, speed, tip position and cue angle.</summary>
        public CueStrike Strike;
        public ShotCall Call;

        /// <summary>The same speed as a position of the power bar, 0..1.</summary>
        public float Power01;

        /// <summary>How far power and aim may be off so that it still works: to either side, in 0..1 and in degrees.</summary>
        public float PowerTolerance;
        public float AimTolerance;
    }

    /// <summary>
    /// Finds spectacular shots for the player who bought that help. The computer opponent implements it and
    /// registers itself at GameController.TrickSpotter, because the game loop doesn't know the computer.
    /// </summary>
    public interface ITrickSpotter
    {
        /// <summary>
        /// Starts looking at the table as it is now. Calls back once per trick, up to three times, the most
        /// impressive first, over about 1.5 seconds. Asking again drops the search before.
        /// </summary>
        /// <param name="ball">Tricks that pot this ball, -1 = any. If there is none, others are offered.</param>
        /// <param name="pocket">And only into this pocket, -1 = any.</param>
        void FindTrickShots(Action<SuggestedShot> found, int ball, int pocket);
    }
}
