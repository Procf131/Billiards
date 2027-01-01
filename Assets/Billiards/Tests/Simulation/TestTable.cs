using System;
using System.Collections.Generic;
using Billiards.Core;
using Billiards.Simulation;
using UnityEngine;

namespace Billiards.Tests.Simulation
{
    /// <summary>A table with a few shortcuts that keep the tests readable.</summary>
    internal sealed class TestTable
    {
        public readonly TableSimulation Simulation;
        public readonly List<SimEvent> Events = new List<SimEvent>();

        public TestTable() : this(PhysicsParams.Default)
        {
        }

        public TestTable(PhysicsParams parameters)
        {
            Simulation = new TableSimulation(parameters);
        }

        public BallState Cue => Simulation.GetBall(BallSet.Cue);

        public void Shoot(Vector2 from, Vector2 direction, float speed, Vector2 tip = default)
        {
            Simulation.PlaceBall(BallSet.Cue, from);
            Strike(direction, speed, tip);
        }

        public void Strike(Vector2 direction, float speed, Vector2 tip = default, float elevation = 0f)
        {
            Simulation.Strike(new CueStrike { Direction = direction, Speed = speed, TipOffset = tip, Elevation = elevation });
        }

        /// <summary>Runs until the condition holds. Returns the simulated seconds, or fails after the limit.</summary>
        public float RunUntil(Func<bool> condition, float limitSeconds = 30f)
        {
            int limit = Mathf.RoundToInt(limitSeconds / TableSimulation.StepSeconds);
            for (int step = 0; step < limit; step++)
            {
                if (condition()) return step * TableSimulation.StepSeconds;
                Simulation.Advance(TableSimulation.StepSeconds, Events);
            }
            throw new TimeoutException($"Condition not met within {limitSeconds} s of simulated time.");
        }

        public float RunUntilStill(float limitSeconds = 30f)
        {
            return RunUntil(() => !Simulation.AnyMoving, limitSeconds);
        }

        public SimEvent RunUntilFirst(SimEventType type)
        {
            RunUntil(() => Events.Exists(e => e.Type == type));
            return Events.Find(e => e.Type == type);
        }

        public void RunFor(float seconds)
        {
            float end = seconds - TableSimulation.StepSeconds * 0.5f;
            for (float t = 0f; t < end; t += TableSimulation.StepSeconds)
                Simulation.Advance(TableSimulation.StepSeconds, Events);
        }

        /// <summary>Kinetic plus rotational energy of all balls in play, per unit of ball mass.</summary>
        public float Energy()
        {
            float inertia = 0.4f * Table.Spec.BallRadius * Table.Spec.BallRadius;
            float energy = 0f;
            for (int id = 0; id < BallSet.Count; id++)
            {
                BallState ball = Simulation.GetBall(id);
                energy += 0.5f * (ball.Velocity.sqrMagnitude + inertia * ball.AngularVelocity.sqrMagnitude);
            }
            return energy;
        }

        /// <summary>Slip of the lowest point over the cloth, from the convention written in Core.</summary>
        public static Vector2 Slip(BallState ball)
        {
            Vector3 contact = Vector3.down * Table.Spec.BallRadius;
            return ball.Velocity + TableSpace.ToTable(Vector3.Cross(ball.AngularVelocity, contact));
        }

        /// <summary>The shooter's right-hand side in table space.</summary>
        public static Vector2 RightOf(Vector2 direction)
        {
            return new Vector2(direction.y, -direction.x);
        }
    }
}
