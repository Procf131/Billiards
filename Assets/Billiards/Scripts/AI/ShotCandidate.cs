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

        /// <summary>Degrees the butt goes up on purpose, on top of what the stance needs. Only tricks do that.</summary>
        public float RaisedBy;

        /// <summary>Angle for CueStrike.Elevation. Follows from the stance, see <see cref="BridgeHand"/>.</summary>
        public float StrikeElevation;
        public Stance Stance;

        /// <summary>The next ball is so close that the cue might touch the cue ball twice, which is a foul.</summary>
        public bool RisksDoubleHit;
        public ShotCall Call;

        /// <summary>The geometry behind a direct pot. Empty for every other shot.</summary>
        public PotLine Pot;

        /// <summary>Estimated chance to make the pot with this player's stroke. 0 when it is not a pot.</summary>
        public float PotChance;

        /// <summary>Chance that the aim error doesn't make the cue ball miss its target completely. Only for safeties.</summary>
        public float HitChance;

        /// <summary>How much bigger than usual the aim error gets, because of a raised cue or a poor bridge.</summary>
        public float ErrorScale;

        /// <summary>Verdict after simulation, on the scale of <see cref="ShotJudge"/>. Higher is better.</summary>
        public float Value;

        public bool IsPot => PotChance > 0f;
    }
}
