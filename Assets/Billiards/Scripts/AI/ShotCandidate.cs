using Billiards.Core;
using UnityEngine;

namespace Billiards.AI
{
    /// <summary>One shot the computer could play, and what it thinks of it.</summary>
    public struct ShotCandidate
    {
        /// <summary>Where the cue ball is struck from. With ball in hand this is where to place it.</summary>
        public Vector2 CuePosition;
        public Vector2 Direction;
        public float Power01;
        public Vector2 TipOffset;
        public ShotCall Call;

        /// <summary>Estimated chance to pot the called ball with this player's aim error. 0 when not a pot attempt.</summary>
        public float PotChance;

        /// <summary>Slowest cue ball speed that still gets the called ball into the pocket, m/s.</summary>
        public float SpeedToReach;

        /// <summary>Verdict after simulation, on the scale of <see cref="ShotJudge"/>. Higher is better.</summary>
        public float Value;
    }
}
