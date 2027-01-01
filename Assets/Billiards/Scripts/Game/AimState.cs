using Billiards.Core;
using UnityEngine;

namespace Billiards.Game
{
    /// <summary>What a player is doing before the shot, so that somebody at another computer can watch.</summary>
    public struct AimState
    {
        /// <summary>Only matters while the cue ball is being placed.</summary>
        public Vector2 CueBall;
        public Vector2 Direction;
        public Vector2 Tip;
        public float Power;

        /// <summary>Degrees the player adds to the angle the stance needs.</summary>
        public float RaisedBy;
        public Bridge Bridge;
        public ShotCall Call;

        /// <summary>A step from this one to the other. Hides that only a few of them arrive per second.</summary>
        public AimState Towards(AimState other, float share)
        {
            AimState next = other;
            next.CueBall = Vector2.Lerp(CueBall, other.CueBall, share);
            float turn = Vector2.SignedAngle(Direction, other.Direction) * share * Mathf.Deg2Rad;
            float cos = Mathf.Cos(turn);
            float sin = Mathf.Sin(turn);
            next.Direction = new Vector2(Direction.x * cos - Direction.y * sin, Direction.x * sin + Direction.y * cos).normalized;
            next.Tip = Vector2.Lerp(Tip, other.Tip, share);
            next.Power = Mathf.Lerp(Power, other.Power, share);
            next.RaisedBy = Mathf.Lerp(RaisedBy, other.RaisedBy, share);
            return next;
        }
    }
}
