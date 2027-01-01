using Billiards.Core;

namespace Billiards.Game
{
    /// <summary>
    /// Everything that decides how a shot runs. Every shot, from the mouse, the computer or later a network,
    /// reaches the table as one of these. The same shot on the same table always gives the same result.
    /// </summary>
    public struct PlayedShot
    {
        public CueStrike Strike;
        public ShotCall Call;

        /// <summary>Strike.Speed as a position of the power bar. Only for cue, sound and camera.</summary>
        public float Power01;

        /// <summary>Angle the cue is shown at. Strike.Elevation is only the part that affects the ball.</summary>
        public float CueElevation;
    }
}
