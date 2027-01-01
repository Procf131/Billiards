using System.Collections.Generic;
using System.Linq;
using Billiards.Core;
using Billiards.Progress;
using UnityEngine;

namespace Billiards.Tests.Progress
{
    /// <summary>
    /// Tells the story of one shot, step by step, on the pool table. By default the cue ball is played along +x,
    /// and the shot is legal and keeps the turn.
    /// </summary>
    internal sealed class TrickShot
    {
        // Pocket indices of TableGeometry.
        public const int TopLeft = 0;
        public const int TopMiddle = 1;
        public const int TopRight = 2;

        private readonly List<SimEvent> events = new List<SimEvent>();
        private readonly ShotReport report = new ShotReport();

        public CueStrike Strike = new CueStrike { Direction = Vector2.right, Speed = 2f };
        public TurnResult Result = new TurnResult { TurnContinues = true, Winner = -1, Respots = new int[0] };

        public static Vector2 PocketAt(int index)
        {
            return Table.Geometry.Pockets[index].Center;
        }

        public TrickShot CueHits(int ball, float x, float y)
        {
            if (report.FirstContact < 0) report.FirstContact = ball;
            return Happens(SimEventType.BallHitBall, BallSet.Cue, ball, new Vector2(x, y));
        }

        public TrickShot BallHits(int ball, int other, float x, float y)
        {
            return Happens(SimEventType.BallHitBall, ball, other, new Vector2(x, y));
        }

        public TrickShot HitsCushion(int ball, float x, float y)
        {
            return Happens(SimEventType.BallHitCushion, ball, -1, new Vector2(x, y));
        }

        /// <param name="height">How high the ball was, in ball radii.</param>
        public TrickShot LandsFrom(int ball, float height)
        {
            Happens(SimEventType.BallLanded, ball, -1, Vector2.zero);
            SimEvent landing = events[events.Count - 1];
            landing.Speed = Mathf.Sqrt(2f * PhysicsParams.Default.Gravity * height * Table.Spec.BallRadius);
            events[events.Count - 1] = landing;
            return this;
        }

        public TrickShot Drops(int ball, int pocket)
        {
            report.Pocketed.Add(ball);
            report.PocketedIn.Add(pocket);
            return Happens(SimEventType.BallPocketed, ball, pocket, PocketAt(pocket));
        }

        public TrickShot Calling(int pocket)
        {
            report.Call.PocketIndex = pocket;
            return this;
        }

        public string[] Awards()
        {
            return Score().Select(award => award.Name).ToArray();
        }

        public List<TrickAward> Score()
        {
            return TrickScorer.Score(events, Strike, report, Result);
        }

        private TrickShot Happens(SimEventType type, int ball, int other, Vector2 position)
        {
            events.Add(new SimEvent { Type = type, BallId = ball, OtherId = other, Position = position, Speed = 1f });
            return this;
        }
    }
}
