using System.Collections.Generic;
using Billiards.Core;
using Billiards.Rules;
using UnityEngine;

namespace Billiards.Tests.Rules
{
    /// <summary>
    /// Tells the story of one shot, step by step, on the pool table. By default the cue ball is played along +x.
    /// </summary>
    internal sealed class TrickShot
    {
        // Pocket indices of TableGeometry.
        public const int TopLeft = 0;
        public const int TopMiddle = 1;
        public const int TopRight = 2;

        private readonly List<SimEvent> events = new List<SimEvent>();
        private ShotCall call = ShotCall.None;

        public CueStrike Strike = new CueStrike { Direction = Vector2.right, Speed = 2f };

        public static Vector2 PocketAt(int index)
        {
            return Table.Geometry.Pockets[index].Center;
        }

        public TrickShot CueHits(int ball, float x, float y)
        {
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

        public TrickShot FliesOver(int ball, int other)
        {
            return Happens(SimEventType.BallPassedOver, ball, other, Vector2.zero);
        }

        public TrickShot Drops(int ball, int pocket)
        {
            return Happens(SimEventType.BallPocketed, ball, pocket, PocketAt(pocket));
        }

        public TrickShot Calling(int pocket)
        {
            call.PocketIndex = pocket;
            return this;
        }

        public Trick Tricks()
        {
            var recorder = new ShotRecorder();
            recorder.Begin(call, Strike);
            foreach (SimEvent simEvent in events) recorder.Record(simEvent);
            return recorder.Finish().Tricks;
        }

        private TrickShot Happens(SimEventType type, int ball, int other, Vector2 position)
        {
            events.Add(new SimEvent { Type = type, BallId = ball, OtherId = other, Position = position, Speed = 1f });
            return this;
        }
    }
}
