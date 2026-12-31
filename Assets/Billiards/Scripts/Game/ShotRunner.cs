using System;
using System.Collections.Generic;
using Billiards.Core;
using Billiards.Rules;
using Billiards.Simulation;

namespace Billiards.Game
{
    /// <summary>Plays one released shot: cue forward, impact, then the simulation until everything rests.</summary>
    internal sealed class ShotRunner
    {
        private readonly PhysicsConfig physics;
        private readonly CueView cueView;
        private readonly BallViews ballViews;
        private readonly CameraRig cameraRig;
        private readonly ShotRecorder recorder = new ShotRecorder();
        private readonly List<SimEvent> simEvents = new List<SimEvent>();

        private TableSimulation simulation;
        private CueStrike strike;
        private float power;

        public ShotRunner(PhysicsConfig physics, CueView cueView, BallViews ballViews, CameraRig cameraRig)
        {
            this.physics = physics;
            this.cueView = cueView;
            this.ballViews = ballViews;
            this.cameraRig = cameraRig;
        }

        public event Action<SimEvent> SimulationEvent;
        public event Action<float> CueStruck;

        /// <summary>True until the tip reaches the cue ball, so that cue, ball and sound agree on the moment of impact.</summary>
        public bool IsWaitingForTip { get; private set; }

        public void Begin(TableSimulation table, CueStrike cueStrike, float power01, ShotCall call)
        {
            simulation = table;
            strike = cueStrike;
            power = power01;
            IsWaitingForTip = true;
            recorder.Begin(call);
            cueView.Aim(table.GetBall(BallSet.Cue).Position, strike.Direction, strike.TipOffset, power);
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

        public ShotReport Finish()
        {
            return recorder.Finish();
        }

        private void StrikeCueBall()
        {
            IsWaitingForTip = false;
            simulation.Strike(strike);
            cameraRig.Kick(strike.Direction, power);
            CueStruck?.Invoke(power);
        }

        private void AdvanceSimulation(float deltaTime)
        {
            simEvents.Clear();
            simulation.Parameters = physics.Parameters;
            simulation.Advance(deltaTime, simEvents);

            foreach (SimEvent simEvent in simEvents)
            {
                recorder.Record(simEvent);
                if (simEvent.Type == SimEventType.BallPocketed) ballViews.Drop(simEvent.BallId, simEvent.Position);
                SimulationEvent?.Invoke(simEvent);
            }
        }
    }
}
