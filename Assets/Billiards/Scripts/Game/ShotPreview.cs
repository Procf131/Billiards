using System.Collections.Generic;
using System.Diagnostics;
using Billiards.Core;
using Billiards.Simulation;
using UnityEngine;

namespace Billiards.Game
{
    /// <summary>
    /// Plays a shot on a copy of the table and records where the cue ball and the first ball it hits go. It gets
    /// a fixed slice of time per frame: while the aim moves the paths may stay short, and as soon as it rests
    /// they grow to full length. That way long lines never cost the game its frame rate.
    /// </summary>
    internal sealed class ShotPreview
    {
        private const double MillisecondsPerFrame = 3.0;
        private const float MaxSeconds = 8f; // of play
        private const float SampleSeconds = 0.004f;

        private readonly TableSimulation copy = new TableSimulation(PhysicsParams.Default);
        private readonly List<SimEvent> events = new List<SimEvent>();
        private readonly Vector2[] startPositions = new Vector2[BallSet.Count];

        private CueStrike strike;
        private float played = MaxSeconds;

        public BallPath CueBall { get; } = new BallPath();
        public BallPath ObjectBall { get; } = new BallPath();

        /// <summary>
        /// Cushions the cue ball plays before it hits a ball. The first spot is where the cue has to point; the
        /// ball itself touches a little beside it, because it is round and may swerve.
        /// </summary>
        public CushionSpots CueCushions { get; } = new CushionSpots();

        /// <summary>Where the first ball that is hit touches cushions.</summary>
        public CushionSpots ObjectCushions { get; } = new CushionSpots();

        /// <summary>First ball that is hit, or -1.</summary>
        public int ObjectBallId { get; private set; } = -1;

        /// <summary>Centre of the cue ball at the first contact.</summary>
        public Vector2 ContactPosition { get; private set; }

        /// <summary>The paths are complete.</summary>
        public bool IsFinished => played >= MaxSeconds;

        public bool CueBallDrops => !copy.GetBall(BallSet.Cue).InPlay;

        /// <summary>Call every frame with the shot to show.</summary>
        public void Update(TableSimulation table, CueStrike shot)
        {
            if (!IsSameShot(table, shot)) Restart(table, shot);

            Stopwatch watch = Stopwatch.StartNew();
            while (played < MaxSeconds && watch.Elapsed.TotalMilliseconds < MillisecondsPerFrame)
            {
                played += SampleSeconds;
                PlayOneSample();
                if (!AnyShownBallMoves()) played = MaxSeconds;
            }
        }

        // Object balls only move during a shot, and nothing is previewed then, so the cue ball tells enough.
        private bool IsSameShot(TableSimulation table, CueStrike shot)
        {
            return CueBall.Count > 0
                && table.GetBall(BallSet.Cue).Position == startPositions[BallSet.Cue]
                && shot.Direction == strike.Direction
                && shot.TipOffset == strike.TipOffset
                && Mathf.Approximately(shot.Speed, strike.Speed)
                && Mathf.Approximately(shot.Elevation, strike.Elevation);
        }

        /// <summary>Forgets the shot. Call when a new turn starts.</summary>
        public void Clear()
        {
            CueBall.Clear();
            ObjectBall.Clear();
            CueCushions.Clear();
            ObjectCushions.Clear();
        }

        private void Restart(TableSimulation table, CueStrike shot)
        {
            copy.CopyFrom(table);
            for (int id = 0; id < BallSet.Count; id++) startPositions[id] = table.GetBall(id).Position;

            Clear();
            CueBall.Add(startPositions[BallSet.Cue]);
            ObjectBallId = -1;
            strike = shot;
            played = 0f;
            copy.Strike(shot);
        }

        private void PlayOneSample()
        {
            events.Clear();
            copy.Advance(SampleSeconds, events);
            foreach (SimEvent simEvent in events)
            {
                bool isFirstHit = ObjectBallId < 0 && simEvent.Type == SimEventType.BallHitBall && simEvent.BallId == BallSet.Cue;
                if (isFirstHit) StartObjectBall(simEvent);
                else if (simEvent.Type == SimEventType.BallHitCushion) NoteCushion(simEvent);
            }

            CueBall.Add(copy.GetBall(BallSet.Cue).Position);
            if (ObjectBallId >= 0) ObjectBall.Add(copy.GetBall(ObjectBallId).Position);
        }

        private void StartObjectBall(SimEvent hit)
        {
            ObjectBallId = hit.OtherId;
            Vector2 objectBall = startPositions[ObjectBallId];
            ContactPosition = hit.Position * 2f - objectBall; // the contact lies halfway between the centres
            CueBall.Add(ContactPosition);
            ObjectBall.Add(objectBall);
        }

        private void NoteCushion(SimEvent hit)
        {
            bool isOnTheWay = hit.BallId == BallSet.Cue && ObjectBallId < 0;
            if (isOnTheWay) CueCushions.Add(hit.Position, CueCushions.Count == 0 ? SpotAhead() : hit.Position);
            else if (hit.BallId == ObjectBallId) ObjectCushions.Add(hit.Position, hit.Position);
        }

        // Where a straight line from the cue meets the edge of the playing area.
        private Vector2 SpotAhead()
        {
            Vector2 from = startPositions[BallSet.Cue];
            Vector2 along = strike.Direction;
            float toEnd = DistanceToEdge(from.x, along.x, Table.Spec.HalfLength);
            float toSide = DistanceToEdge(from.y, along.y, Table.Spec.HalfWidth);
            return from + along * Mathf.Min(toEnd, toSide);
        }

        private static float DistanceToEdge(float from, float along, float edge)
        {
            return Mathf.Approximately(along, 0f) ? float.MaxValue : (Mathf.Sign(along) * edge - from) / along;
        }

        private bool AnyShownBallMoves()
        {
            return Moves(BallSet.Cue) || (ObjectBallId >= 0 && Moves(ObjectBallId));
        }

        private bool Moves(int ballId)
        {
            BallState ball = copy.GetBall(ballId);
            return ball.InPlay && ball.Velocity != Vector2.zero;
        }
    }
}
