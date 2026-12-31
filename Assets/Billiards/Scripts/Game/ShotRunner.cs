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
        private readonly CueView cueView;
        private readonly BallViews ballViews;
        private readonly CameraRig cameraRig;
        private readonly ShotRecorder recorder = new ShotRecorder();
        private readonly List<SimEvent> newEvents = new List<SimEvent>();
        private readonly List<SimEvent> events = new List<SimEvent>();
        private readonly System.Random random = new System.Random();

        private TableSimulation simulation;
        private float power;
        private bool tipSlips;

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

        /// <summary>The stroke as the player intended it, and everything that has happened since.</summary>
        public CueStrike Strike { get; private set; }
        public IReadOnlyList<SimEvent> Events => events;

        /// <param name="miscueRisk">0 = the tip always holds, 1 = it certainly slips.</param>
        public void Begin(TableSimulation table, CueStrike strike, float power01, ShotCall call, float miscueRisk)
        {
            simulation = table;
            Strike = strike;
            power = power01;
            tipSlips = random.NextDouble() < miscueRisk;
            events.Clear();
            recorder.Begin(call);
            IsWaitingForTip = true;
            cueView.Aim(table.GetBall(BallSet.Cue).Position, strike, power01);
        }

        /// <summary>Returns true when the shot is over.</summary>
        public bool Tick(float deltaTime)
        {
            // The cue keeps moving after the impact, so it is ticked during the whole shot.
            if (cueView.TickStrike(deltaTime)) StrikeCueBall();
            else if (!IsWaitingForTip) AdvanceSimulation(deltaTime);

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

        private void StrikeCueBall()
        {
            IsWaitingForTip = false;
            simulation.Strike(tipSlips ? Miscue.Slip(Strike, random) : Strike);
            cameraRig.Kick(Strike.Direction, power);
            CueStruck?.Invoke(power, tipSlips);
        }

        private void AdvanceSimulation(float deltaTime)
        {
            newEvents.Clear();
            simulation.Advance(deltaTime, newEvents);
            foreach (SimEvent simEvent in newEvents)
            {
                events.Add(simEvent);
                recorder.Record(simEvent);
                if (simEvent.Type == SimEventType.BallPocketed) ballViews.Drop(simEvent.BallId, simEvent.Position);
                SimulationEvent?.Invoke(simEvent);
            }
        }
    }
}
