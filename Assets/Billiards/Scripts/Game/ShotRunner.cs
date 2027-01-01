using System;
using System.Collections.Generic;
using Billiards.Core;
using Billiards.Rules;
using Billiards.Simulation;
using UnityEngine;

namespace Billiards.Game
{
    /// <summary>Plays one released shot: cue forward, impact, then the simulation until everything rests.</summary>
    internal sealed class ShotRunner
    {
        private const float MaxSlice = 0.05f; // seconds; the simulation refuses to catch up on much more at once

        private readonly CueView cueView;
        private readonly BallViews ballViews;
        private readonly CameraRig cameraRig;
        private readonly ShotRecorder recorder = new ShotRecorder();
        private readonly ShotClock clock = new ShotClock();
        private readonly List<SimEvent> newEvents = new List<SimEvent>();

        private TableSimulation simulation;
        private CueStrike strike;
        private float power;
        private bool hasHit;

        public ShotRunner(CueView cueView, BallViews ballViews, CameraRig cameraRig)
        {
            this.cueView = cueView;
            this.ballViews = ballViews;
            this.cameraRig = cameraRig;
        }

        public event Action<SimEvent> SimulationEvent;

        /// <summary>Power 0..1, and whether the tip slipped off the ball.</summary>
        public event Action<float, bool> CueStruck;

        /// <summary>True until the tip reaches the cue ball, so that cue, ball and sound agree on the moment of impact.</summary>
        public bool IsWaitingForTip { get; private set; }

        /// <summary>How fast the balls run, 1 = real time.</summary>
        public float TimeFactor => clock.Factor;

        public void Begin(TableSimulation table, PlayedShot shot)
        {
            simulation = table;
            strike = shot.Strike;
            power = shot.Power01;
            hasHit = false;
            clock.Reset();
            recorder.Begin(shot.Call, shot.Strike);
            IsWaitingForTip = true;
            cueView.Aim(table.GetBall(BallSet.Cue).Position, shot.Strike, shot.CueElevation, shot.Power01);
        }

        /// <summary>Returns true when the shot is over.</summary>
        /// <param name="isHurried">A player wants to see the end of it.</param>
        /// <param name="isGreatMoment">Worth slow motion.</param>
        public bool Tick(GameSpeed speed, bool isHurried, bool isGreatMoment, float deltaTime)
        {
            if (!IsWaitingForTip) clock.Tick(speed, hasHit, FastestBall(), isHurried, isGreatMoment, deltaTime);

            // The cue keeps moving after the impact, so it is ticked during the whole shot.
            if (cueView.TickStrike(deltaTime)) StrikeCueBall();
            else if (!IsWaitingForTip) AdvanceSimulation(deltaTime * clock.Factor);

            // Waiting for the drop lets the players see a scratch before the cue ball is back in hand.
            return !IsWaitingForTip && !simulation.AnyMoving && !ballViews.AnyDropping;
        }

        /// <summary>Facts for the referee. Call before any ball is put back on the table.</summary>
        public ShotReport Finish()
        {
            ShotReport report = recorder.Finish();
            report.RestPositions = new Vector2[BallSet.Count];
            for (int id = 0; id < BallSet.Count; id++) report.RestPositions[id] = simulation.GetBall(id).Position;
            return report;
        }

        private float FastestBall()
        {
            float fastest = 0f;
            for (int id = 0; id < BallSet.Count; id++)
            {
                BallState ball = simulation.GetBall(id);
                if (ball.InPlay) fastest = Mathf.Max(fastest, ball.Velocity.magnitude);
            }
            return fastest;
        }

        private void StrikeCueBall()
        {
            IsWaitingForTip = false;
            simulation.Strike(strike);
            cameraRig.Kick(strike.Direction, power);
            CueStruck?.Invoke(power, CueImpact.IsMiscue(strike));
        }

        private void AdvanceSimulation(float time)
        {
            newEvents.Clear();
            for (; time > 0f; time -= MaxSlice) simulation.Advance(Mathf.Min(time, MaxSlice), newEvents);

            foreach (SimEvent simEvent in newEvents)
            {
                recorder.Record(simEvent);
                hasHit |= simEvent.Type == SimEventType.BallHitBall || simEvent.Type == SimEventType.BallHitCushion;
                if (simEvent.Type == SimEventType.BallPocketed) ballViews.Drop(simEvent.BallId, simEvent.Position);
                if (simEvent.Type == SimEventType.BallOffTable) ballViews.FlyOff(simEvent.BallId);
                SimulationEvent?.Invoke(simEvent);
            }
        }
    }
}
