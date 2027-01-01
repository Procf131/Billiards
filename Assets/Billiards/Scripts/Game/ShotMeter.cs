using Billiards.Core;
using Billiards.Simulation;
using UnityEngine;

namespace Billiards.Game
{
    /// <summary>Measures a shot while it runs, to compare what was done with what came of it.</summary>
    public sealed class ShotMeter
    {
        private Vector2 lastPosition;
        private bool isRunning;

        public bool HasShot { get; private set; }
        public PlayedShot Shot { get; private set; }

        /// <summary>The first ball the white touched, or -1.</summary>
        public int FirstBall { get; private set; }
        public int Cushions { get; private set; }

        /// <summary>Way of the white in metres.</summary>
        public float Distance { get; private set; }

        /// <summary>How high the white jumped, in metres.</summary>
        public float Height { get; private set; }

        internal void Reset()
        {
            HasShot = false;
            isRunning = false;
        }

        internal void Begin(PlayedShot shot)
        {
            Shot = shot;
            HasShot = true;
            isRunning = false;
            FirstBall = -1;
            Cushions = 0;
            Distance = 0f;
            Height = 0f;
        }

        internal void Tick(TableSimulation table)
        {
            BallState white = table.GetBall(BallSet.Cue);
            if (!white.InPlay) return;
            if (isRunning) Distance += Vector2.Distance(white.Position, lastPosition);
            lastPosition = white.Position;
            isRunning = true;
            Height = Mathf.Max(Height, white.Height);
        }

        internal void Record(SimEvent simEvent)
        {
            bool isWhite = simEvent.BallId == BallSet.Cue || simEvent.Type == SimEventType.BallHitBall && simEvent.OtherId == BallSet.Cue;
            if (!isWhite) return;
            if (simEvent.Type == SimEventType.BallHitCushion) Cushions++;
            if (simEvent.Type == SimEventType.BallHitBall && FirstBall < 0) FirstBall = simEvent.BallId == BallSet.Cue ? simEvent.OtherId : simEvent.BallId;
        }
    }
}
