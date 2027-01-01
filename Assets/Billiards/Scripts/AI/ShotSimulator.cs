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
        private const float MaxShotSeconds = 20f;

        // At this speed a ball rolls less than one more centimetre, so waiting for it is wasted time.
        private const float CreepSpeed = 0.04f;

        // Short, because the object ball must be looked at right after contact, before it reaches anything else.
        private const float ContactSliceSeconds = 0.002f;
        private const int ContactSlicesPerYield = 25;
        private const float MaxSecondsToContact = 4f;
        private const int MaxCorrections = 4;
        private const float GoodEnoughDegrees = 0.1f;

        private readonly Situation situation;
        private readonly TableSimulation simulation;
        private readonly ShotRecorder recorder = new ShotRecorder();
        private readonly List<SimEvent> events = new List<SimEvent>(64);
        private bool cueBallTouched;

        public ShotSimulator(Situation situation)
        {
            this.situation = situation;
            simulation = new TableSimulation(situation.Physics);
        }

        /// <summary>The last shot, with the aim corrected if it was a pot.</summary>
        public ShotCandidate Shot { get; private set; }

        /// <summary>True if <see cref="Practise"/> ended with the ball leaving in the wanted direction.</summary>
        public bool AimIsGood { get; private set; }

        /// <summary>Result of <see cref="TryCall"/>.</summary>
        public bool MadeCall { get; private set; }

        /// <summary>What happened in the last finished shot.</summary>
        public ShotReport Report { get; private set; }

        /// <summary>Balls at the end of the last finished shot, indexed by ball id.</summary>
        public BallState[] Balls { get; } = new BallState[BallSet.Count];

        /// <summary>Plays the shot in short slices, so the caller can stop for this frame after any MoveNext.</summary>
        public IEnumerator Play(ShotCandidate shot)
        {
            Shot = shot;
            if (shot.IsPot)
            {
                IEnumerator practice = Practise(shot);
                while (practice.MoveNext()) yield return null;
            }

            Strike();
            recorder.Begin(shot.Call);
            cueBallTouched = false;
            bool foul = false;
            for (float time = 0f; time < MaxShotSeconds && !foul; time += SliceSeconds)
            {
                events.Clear();
                simulation.Advance(SliceSeconds, events);
                foul = RecordUntilFoul(shot.Call);
                if (!foul && IsSettled()) break;
                yield return null;
            }

            for (int id = 0; id < Balls.Length; id++) Balls[id] = simulation.GetBall(id);
            Report = recorder.Finish();
            if (!foul) Report.RestPositions = Array.ConvertAll(Balls, ball => ball.Position);
        }

        /// <summary>Puts balls back after the referee has judged the last shot, so the next position is complete.</summary>
        public void Respot(int[] ballIds, bool isCueBallInHand)
        {
            // In hand, the cue ball gets lifted anyway and is in nobody's way.
            Vector2? cueBall = null;
            if (!isCueBallInHand) cueBall = Balls[BallSet.Cue].Position;

            foreach (int id in ballIds)
            {
                Vector2 spot = Spotting.FindSpot(id, situation.Match.Mode, point => simulation.IsFree(point, BallSet.Cue), cueBall);
                simulation.PlaceBall(id, spot);
                Balls[id] = simulation.GetBall(id);
            }
        }

        /// <summary>
        /// Shorter version for trying out many aims: only finds out whether the called ball drops where it was
        /// called, and stops as soon as that is known. The answer is in <see cref="MadeCall"/>.
        /// </summary>
        public IEnumerator TryCall(ShotCandidate shot, float maxSeconds)
        {
            Shot = shot;
            MadeCall = false;
            Strike();
            recorder.Begin(shot.Call);
            cueBallTouched = false;
            for (float time = 0f; time < maxSeconds; time += SliceSeconds)
            {
                events.Clear();
                simulation.Advance(SliceSeconds, events);
                if (RecordUntilFoul(shot.Call)) yield break;
                foreach (SimEvent simEvent in events)
                {
                    if (simEvent.Type != SimEventType.BallPocketed || simEvent.BallId != shot.Call.BallId) continue;
                    MadeCall = simEvent.OtherId == shot.Call.PocketIndex;
                    yield break;
                }
                yield return null;
            }
        }

        /// <summary>
        /// Geometry alone misses with realistic physics: side spin pushes the cue ball off the aim line and
        /// friction between the balls throws the object ball. So do what a player does: hit it, look which way
        /// the ball in <see cref="ShotCandidate.Pot"/> really leaves, correct the aim, repeat. The corrected
        /// shot is in <see cref="Shot"/>.
        /// </summary>
        public IEnumerator Practise(ShotCandidate shot)
        {
            Shot = shot;
            AimIsGood = false;
            for (int i = 0; i <= MaxCorrections; i++)
            {
                IEnumerator practice = StrikeUntilContact();
                while (practice.MoveNext()) yield return null;

                Vector2 velocity = simulation.GetBall(shot.Pot.Ball).Velocity;
                if (velocity == Vector2.zero) yield break; // hit something else, or nothing

                float miss = Vector2.SignedAngle(shot.Pot.ObjectDirection, velocity);
                AimIsGood = Mathf.Abs(miss) < GoodEnoughDegrees;
                if (AimIsGood || i == MaxCorrections) yield break;

                shot.Direction = ShotGeometry.Rotate(shot.Direction, miss / shot.Pot.Leverage);
                Shot = shot;
            }
        }

        private IEnumerator StrikeUntilContact()
        {
            Strike();
            int slices = (int)(MaxSecondsToContact / ContactSliceSeconds);
            for (int i = 1; i <= slices; i++)
            {
                events.Clear();
                simulation.Advance(ContactSliceSeconds, events);
                foreach (SimEvent simEvent in events)
                {
                    if (simEvent.Type == SimEventType.BallHitBall) yield break;
                }
                if (i % ContactSlicesPerYield == 0) yield return null;
            }
        }

        private void Strike()
        {
            for (int id = 1; id < BallSet.Count; id++)
            {
                BallState ball = situation.Balls[id];
                if (ball.InPlay) simulation.PlaceBall(id, ball.Position);
                else simulation.RemoveBall(id);
            }
            simulation.PlaceBall(BallSet.Cue, Shot.CuePosition);
            simulation.Strike(new CueStrike
            {
                Direction = Shot.Direction,
                Speed = situation.SpeedForPower(Shot.Power01),
                TipOffset = Shot.TipOffset,
                Elevation = Shot.Elevation
            });
        }

        /// <summary>Returns true as soon as the shot is certainly a foul: the rest of it no longer matters.</summary>
        private bool RecordUntilFoul(ShotCall call)
        {
            // In snooker a touching ball counts as hit before the shot has even started.
            bool mayHitAnything = call.PushOut || situation.Match.TouchingBall > 0;
            foreach (SimEvent simEvent in events)
            {
                recorder.Record(simEvent);
                if (simEvent.Type == SimEventType.BallPocketed && simEvent.BallId == BallSet.Cue) return true;
                if (simEvent.Type != SimEventType.BallHitBall || cueBallTouched) continue;

                // Nothing else can move before the cue ball does, so the first ball hit is always its own.
                cueBallTouched = true;
                int hit = simEvent.BallId == BallSet.Cue ? simEvent.OtherId : simEvent.BallId;
                if (!mayHitAnything && !situation.Rules.IsLegalFirstContact(hit)) return true;
            }
            return false;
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
                if (rollSpin.magnitude * Table.Spec.BallRadius > CreepSpeed) return false;
            }
            return true;
        }
    }
}
