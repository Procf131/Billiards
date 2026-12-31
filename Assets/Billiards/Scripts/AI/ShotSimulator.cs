using System;
using System.Collections;
using System.Collections.Generic;
using Billiards.Core;
using Billiards.Rules;
using Billiards.Simulation;
using UnityEngine;

namespace Billiards.AI
{
    /// <summary>
    /// The computer's private table: plays one shot with the real physics without touching the visible game.
    /// </summary>
    public sealed class ShotSimulator
    {
        private const float SliceSeconds = 0.05f;
        private const float MaxShotSeconds = 15f;

        // At this speed a ball rolls less than one more centimetre, so waiting for it is wasted time.
        private const float CreepSpeed = 0.04f;

        private readonly BallState[] table;
        private readonly IPoolRules rules;
        private readonly Func<float, float> speedForPower;
        private readonly TableSimulation simulation;
        private readonly ShotRecorder recorder = new ShotRecorder();
        private readonly List<SimEvent> events = new List<SimEvent>(64);
        private bool cueBallTouched;

        public ShotSimulator(BallState[] table, IPoolRules rules, PhysicsParams physics, Func<float, float> speedForPower)
        {
            this.table = table;
            this.rules = rules;
            this.speedForPower = speedForPower;
            simulation = new TableSimulation(physics);
        }

        /// <summary>What happened in the last finished shot.</summary>
        public ShotReport Report { get; private set; }

        /// <summary>Balls at the end of the last finished shot, indexed by ball id.</summary>
        public BallState[] Balls { get; } = new BallState[BallSet.Count];

        /// <summary>Plays the shot in short slices, so the caller can stop for this frame after any MoveNext.</summary>
        public IEnumerator Play(ShotCandidate shot)
        {
            ResetTable(shot.CuePosition);
            recorder.Begin(shot.Call);
            simulation.Strike(new CueStrike
            {
                Direction = shot.Direction,
                Speed = speedForPower(shot.Power01),
                TipOffset = shot.TipOffset
            });

            cueBallTouched = false;
            bool finished = false;
            for (float time = 0f; time < MaxShotSeconds && !finished; time += SliceSeconds)
            {
                events.Clear();
                simulation.Advance(SliceSeconds, events);
                finished = RecordUntilFoul(shot.Call) || IsSettled();
                yield return null;
            }

            Report = recorder.Finish();
            for (int id = 0; id < Balls.Length; id++) Balls[id] = simulation.GetBall(id);
        }

        /// <summary>Returns true as soon as the shot is certainly a foul: the rest of it no longer matters.</summary>
        private bool RecordUntilFoul(ShotCall call)
        {
            foreach (SimEvent simEvent in events)
            {
                recorder.Record(simEvent);
                if (simEvent.Type == SimEventType.BallPocketed && simEvent.BallId == BallSet.Cue) return true;
                if (simEvent.Type != SimEventType.BallHitBall || cueBallTouched) continue;

                // Nothing else can move before the cue ball does, so the first ball hit is always its own.
                cueBallTouched = true;
                int hit = simEvent.BallId == BallSet.Cue ? simEvent.OtherId : simEvent.BallId;
                if (!call.PushOut && !rules.IsLegalFirstContact(hit)) return true;
            }
            return false;
        }

        private void ResetTable(Vector2 cuePosition)
        {
            for (int id = 1; id < table.Length; id++)
            {
                if (table[id].InPlay) simulation.PlaceBall(id, table[id].Position);
                else simulation.RemoveBall(id);
            }
            simulation.PlaceBall(BallSet.Cue, cuePosition);
        }

        private bool IsSettled()
        {
            for (int id = 0; id < BallSet.Count; id++)
            {
                BallState ball = simulation.GetBall(id);
                if (!ball.InPlay) continue;

                // Spin counts too: a stunned cue ball stands still for a moment before draw pulls it back.
                var rollSpin = new Vector2(ball.AngularVelocity.x, ball.AngularVelocity.z);
                if (ball.Velocity.magnitude > CreepSpeed) return false;
                if (rollSpin.magnitude * TableSpec.BallRadius > CreepSpeed) return false;
            }
            return true;
        }
    }
}
