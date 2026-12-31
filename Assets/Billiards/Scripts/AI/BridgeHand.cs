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
        // The computer is right-handed; its hand doesn't depend on the options of the human player.
        private const bool RightHanded = true;
        private const float SpinThatNeedsABridge = 0.3f;

        // With the butt up 20 degrees, or at half steadiness, every error is twice as big.
        private const float ElevationThatDoublesError = 20f;
        private const float ShakinessThatDoublesError = 0.5f;

        private readonly TableSimulation table;
        private readonly bool realisticCue;

        /// <param name="table">Holds the object balls. The cue ball gets moved around on it.</param>
        public BridgeHand(TableSimulation table, bool realisticCue)
        {
            this.table = table;
            this.realisticCue = realisticCue;
        }

        /// <summary>Call this again after changing power, spin or direction.</summary>
        public ShotCandidate TakeStance(ShotCandidate shot)
        {
            table.PlaceBall(BallSet.Cue, shot.CuePosition);
            Stance stance = StanceJudge.Judge(table, shot.Direction, PreferredBridge(shot.TipOffset), RightHanded, realisticCue);

            shot.Stance = stance;
            shot.Elevation = Mathf.Max(shot.Elevation, stance.MinElevation);
            shot.Power01 = Mathf.Min(shot.Power01, stance.MaxPower);
            shot.TipOffset.x = Mathf.Clamp(shot.TipOffset.x, -stance.MaxSide, stance.MaxSide);
            shot.TipOffset.y = Mathf.Clamp(shot.TipOffset.y, -stance.MaxDraw, stance.MaxFollow);
            shot.ErrorScale = ErrorScale(stance, shot.Elevation);
            return shot;
        }

        private static Bridge PreferredBridge(Vector2 tipOffset)
        {
            if (tipOffset.y > SpinThatNeedsABridge) return Bridge.HighOpen;
            if (tipOffset.y < -SpinThatNeedsABridge) return Bridge.Open;
            return Bridge.Closed;
        }

        private static float ErrorScale(Stance stance, float elevation)
        {
            float fromElevation = elevation / ElevationThatDoublesError;
            float fromShakiness = (1f - stance.Steadiness) / ShakinessThatDoublesError;
            return 1f + Mathf.Max(fromElevation, fromShakiness);
        }
    }
}
