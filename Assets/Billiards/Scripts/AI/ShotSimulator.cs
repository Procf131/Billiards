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
        private const float MaxTrialSeconds = 5f;

        // This far beyond its closest point a ball won't come back to its goal.
        private const float PastTargetDistance = 0.25f;

        // At this speed a ball rolls less than one more centimetre, so waiting for it is wasted time.
        private const float CreepSpeed = 0.04f;

        // Short, because the object ball must be looked at right after contact, before it reaches anything else.
        private const float ContactSliceSeconds = 0.002f;
        private const int ContactSlicesPerYield = 25;
        private const float MaxSecondsToContact = 4f;
        private const int MaxCorrections = 5;
        private const float MaxCorrectionDegrees = 10f;
        private const float GoodEnoughDegrees = 0.1f;

        private readonly Situation situation;
        private readonly TableSimulation simulation;
        private readonly ShotRecorder recorder = new ShotRecorder();
        private readonly List<SimEvent> events = new List<SimEvent>(64);
        private readonly List<SimEvent> history = new List<SimEvent>(256);
        private bool cueBallTouched;
        private int practiceContact;

        public ShotSimulator(Situation situation)
        {
            this.situation = situation;
            simulation = new TableSimulation(situation.Physics);
        }

        /// <summary>The last shot, with the aim corrected if it was a pot.</summary>
        public ShotCandidate Shot { get; private set; }

        /// <summary>True if <see cref="Practise"/> ended with the ball leaving in the wanted direction.</summary>
        public bool AimIsGood { get; private set; }

        /// <summary>Did the called ball drop in the called pocket? From <see cref="TryCall"/>.</summary>
        public bool MadeCall { get; private set; }

        /// <summary>
        /// How close the called ball came to its pocket in <see cref="TryCall"/>, in metres. Positive when it
        /// passed with the pocket on its left. Two of these tell where to aim. MaxValue if it never got on its way.
        /// </summary>
        public float Miss { get; private set; }

        /// <summary>Everything that happened in the last shot from <see cref="Play"/>, in time order.</summary>
        public IReadOnlyList<SimEvent> History => history;

        /// <summary>The last shot in the language of the physics.</summary>
        public CueStrike Stroke => new CueStrike
        {
            Direction = Shot.Direction,
            Speed = situation.SpeedForPower(Shot.Power01),
            TipOffset = Shot.TipOffset,
            Elevation = Shot.StrikeElevation
        };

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

            StartShot();
            recorder.Begin(shot.Call);
            cueBallTouched = false;
            history.Clear();
            bool foul = false;
            for (float time = 0f; time < MaxShotSeconds && !foul; time += SliceSeconds)
            {
                events.Clear();
                simulation.Advance(SliceSeconds, events);
                history.AddRange(events);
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
        /// called, or by how much it misses, and stops as soon as that is known.
        /// </summary>
        /// <param name="banks">Cushions the called ball has to touch first. Before that it can't be near its goal.</param>
        public IEnumerator TryCall(ShotCandidate shot, int banks)
        {
            Shot = shot;
            MadeCall = false;
            Miss = float.MaxValue;
            StartShot();
            recorder.Begin(shot.Call);
            cueBallTouched = false;

            Vector2 mouth = ShotGeometry.MouthCenter(Table.Geometry.Pockets[shot.Call.PocketIndex]);
            Vector2 before = simulation.GetBall(shot.Call.BallId).Position;
            for (float time = 0f; time < MaxTrialSeconds; time += SliceSeconds)
            {
                events.Clear();
                simulation.Advance(SliceSeconds, events);
                if (RecordUntilFoul(shot.Call)) yield break;

                BallState ball = simulation.GetBall(shot.Call.BallId);
                if (!ball.InPlay)
                {
                    MadeCall = events.Exists(e => e.Type == SimEventType.BallPocketed
                        && e.BallId == ball.Id && e.OtherId == shot.Call.PocketIndex);
                    yield break;
                }

                if (banks > 0) banks -= events.FindAll(e => e.Type == SimEventType.BallHitCushion && e.BallId == ball.Id).Count;
                else MeasureMiss(before, ball.Position, mouth);
                before = ball.Position;

                bool isPastIt = Vector2.Distance(ball.Position, mouth) > Mathf.Abs(Miss) + PastTargetDistance;
                if (isPastIt || IsSettled()) yield break;
                yield return null;
            }
        }

        /// <summary>Keeps the closest pass of a ball that moved from one point to the other.</summary>
        private void MeasureMiss(Vector2 from, Vector2 to, Vector2 goal)
        {
            Vector2 path = to - from;
            if (path.sqrMagnitude < 1e-8f) return;

            float along = Mathf.Clamp01(Vector2.Dot(goal - from, path) / path.sqrMagnitude);
            Vector2 toGoal = goal - (from + path * along);
            if (toGoal.magnitude >= Mathf.Abs(Miss)) return;

            bool isOnTheLeft = path.x * toGoal.y - path.y * toGoal.x > 0f;
            Miss = isOnTheLeft ? toGoal.magnitude : -toGoal.magnitude;
        }

        /// <summary>
        /// Geometry alone misses: side spin pushes the cue ball off the aim line, cushions are no perfect mirrors
        /// and friction between the balls throws the object ball. So do what a player does: hit it, look which way
        /// the ball in <see cref="ShotCandidate.Pot"/> really leaves, correct the aim, repeat. The corrected shot
        /// is in <see cref="Shot"/>.
        /// </summary>
        public IEnumerator Practise(ShotCandidate shot)
        {
            Shot = shot;
            AimIsGood = false;
            for (int i = 0; i <= MaxCorrections; i++)
            {
                IEnumerator practice = StrikeUntilContact(shot.Pot);
                while (practice.MoveNext()) yield return null;

                float correction = CorrectionFor(shot.Pot);
                AimIsGood = practiceContact == shot.Pot.Ball && Mathf.Abs(correction * shot.Pot.Leverage) < GoodEnoughDegrees;
                if (AimIsGood || i == MaxCorrections || Mathf.Abs(correction) > MaxCorrectionDegrees) yield break;

                shot.Direction = ShotGeometry.Rotate(shot.Direction, correction);
                Shot = shot;
            }
        }

        /// <summary>Degrees to turn the aim after a practice stroke, or infinity if there is nothing to learn from it.</summary>
        private float CorrectionFor(PotLine pot)
        {
            if (practiceContact == pot.Ball)
            {
                float miss = Vector2.SignedAngle(pot.ObjectDirection, simulation.GetBall(pot.Ball).Velocity);
                return miss / pot.Leverage;
            }

            bool sawNothing = practiceContact >= 0 || Miss == float.MaxValue;
            return sawNothing ? float.PositiveInfinity : Miss / pot.CueDistance * Mathf.Rad2Deg * Mathf.Sign(pot.Leverage);
        }

        /// <summary>
        /// Stops at the first ball contact. If there is none, <see cref="Miss"/> tells how far the cue ball passed
        /// from where it should have hit.
        /// </summary>
        private IEnumerator StrikeUntilContact(PotLine pot)
        {
            StartShot();
            practiceContact = -1;
            Miss = float.MaxValue;
            Vector2 ghost = ShotGeometry.GhostBall(situation.Balls[pot.Ball].Position, pot.ObjectDirection);
            int cushionsToGo = pot.CueCushions;
            Vector2 before = Shot.CuePosition;

            int slices = (int)(MaxSecondsToContact / ContactSliceSeconds);
            for (int i = 1; i <= slices; i++)
            {
                events.Clear();
                simulation.Advance(ContactSliceSeconds, events);
                foreach (SimEvent simEvent in events)
                {
                    if (simEvent.Type == SimEventType.BallHitCushion) cushionsToGo--;
                    if (simEvent.Type != SimEventType.BallHitBall) continue;
                    practiceContact = simEvent.OtherId;
                    yield break;
                }

                BallState cueBall = simulation.GetBall(BallSet.Cue);
                if (!cueBall.InPlay) yield break;
                if (cushionsToGo <= 0) MeasureMiss(before, cueBall.Position, ghost);
                before = cueBall.Position;
                if (Vector2.Distance(before, ghost) > Mathf.Abs(Miss) + PastTargetDistance) yield break;
                if (i % ContactSlicesPerYield == 0) yield return null;
            }
        }

        private void StartShot()
        {
            for (int id = 1; id < BallSet.Count; id++)
            {
                BallState ball = situation.Balls[id];
                if (ball.InPlay) simulation.PlaceBall(id, ball.Position);
                else simulation.RemoveBall(id);
            }
            simulation.PlaceBall(BallSet.Cue, Shot.CuePosition);
            simulation.Strike(Stroke);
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
