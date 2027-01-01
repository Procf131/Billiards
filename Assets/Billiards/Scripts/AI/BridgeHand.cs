using Billiards.Core;
using Billiards.Simulation;
using UnityEngine;

namespace Billiards.AI
{
    /// <summary>
    /// Gets into position for a shot: picks a bridge, asks what the cue can do from there, and trims the shot
    /// to that. The same judge limits the human players.
    /// </summary>
    public sealed class BridgeHand
    {
        private const float SpinThatNeedsABridge = 0.3f;

        // Up to a few degrees the cue counts as level. 20 degrees more, or half the steadiness, double every error.
        private const float LevelElevation = 6f;
        private const float ElevationThatDoublesError = 20f;
        private const float ShakinessThatDoublesError = 0.5f;

        private readonly TableSimulation table;
        private readonly Situation situation;

        /// <param name="table">Holds the object balls. The cue ball gets moved around on it.</param>
        public BridgeHand(TableSimulation table, Situation situation)
        {
            this.table = table;
            this.situation = situation;
        }

        /// <summary>Call this again after changing power, spin or direction.</summary>
        public ShotCandidate TakeStance(ShotCandidate shot)
        {
            table.PlaceBall(BallSet.Cue, shot.CuePosition);
            Stance stance = StanceJudge.Judge(table, shot.Direction, PreferredBridge(shot.TipOffset),
                situation.RightHanded, situation.RealisticCue, shot.TipOffset, shot.RaisedBy);

            float cueAngle = stance.MinElevation + shot.RaisedBy;
            shot.StrikeElevation = cueAngle;
            if (!situation.RealisticCue)
            {
                shot.StrikeElevation = RelaxedStroke.StrikeElevation(stance.MinElevation, shot.RaisedBy);
                stance.MaxPower = RelaxedStroke.MaxPower(cueAngle);
            }

            shot.Stance = stance;
            shot.Power01 = Mathf.Min(shot.Power01, stance.MaxPower);
            shot.TipOffset.x = Mathf.Clamp(shot.TipOffset.x, -stance.MaxSide, stance.MaxSide);
            shot.TipOffset.y = Mathf.Clamp(shot.TipOffset.y, -stance.MaxDraw, stance.MaxFollow);
            shot.TipOffset = Vector2.ClampMagnitude(shot.TipOffset, 1f); // further out the tip slips off
            shot.ErrorScale = ErrorScale(stance, cueAngle);
            shot.RisksDoubleHit = CueImpact.RisksDoubleHit(table, situation.StrikeFor(shot));
            return shot;
        }

        private static Bridge PreferredBridge(Vector2 tipOffset)
        {
            if (tipOffset.y > SpinThatNeedsABridge) return Bridge.HighOpen;
            if (tipOffset.y < -SpinThatNeedsABridge) return Bridge.Open;
            return Bridge.Closed;
        }

        private static float ErrorScale(Stance stance, float cueAngle)
        {
            float fromElevation = Mathf.Max(0f, cueAngle - LevelElevation) / ElevationThatDoublesError;
            float fromShakiness = (1f - stance.Steadiness) / ShakinessThatDoublesError;
            return 1f + Mathf.Max(fromElevation, fromShakiness);
        }
    }
}
