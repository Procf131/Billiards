using System;
using Billiards.Core;
using Billiards.Rules;
using Billiards.Simulation;
using UnityEngine;

namespace Billiards.AI
{
    /// <summary>
    /// Everything there is to know about the moment a shot has to be found. The computer thinks over many
    /// frames, so this must be a copy that nobody changes in the meantime.
    /// </summary>
    public sealed class Situation
    {
        /// <param name="balls">Indexed by ball id.</param>
        /// <param name="speedForPower">Cue ball speed for a power of 0..1; has to rise with power.</param>
        /// <param name="ballInHand">True when the cue ball still has to be placed.</param>
        /// <param name="realisticCue">True when the bridge hand limits power, spin and steadiness.</param>
        public Situation(BallState[] balls, IPoolRules rules, PhysicsParams physics,
            Func<float, float> speedForPower, bool ballInHand, bool realisticCue, bool rightHanded = true)
        {
            Balls = balls;
            Rules = rules;
            Match = rules.Snapshot;
            Physics = physics;
            SpeedForPower = speedForPower;
            BallInHand = ballInHand;
            RealisticCue = realisticCue;
            RightHanded = rightHanded;
        }

        public BallState[] Balls { get; }
        public IPoolRules Rules { get; }
        public MatchSnapshot Match { get; }
        public PhysicsParams Physics { get; }
        public Func<float, float> SpeedForPower { get; }
        public bool BallInHand { get; }
        public bool RealisticCue { get; }
        public bool RightHanded { get; }

        public Vector2 CueBall => Balls[BallSet.Cue].Position;

        /// <summary>A private table with the same object balls on it.</summary>
        public TableSimulation CopyTable()
        {
            var table = new TableSimulation(Physics);
            for (int id = 1; id < Balls.Length; id++)
            {
                table.SetKind(id, Balls[id].Kind);
                if (Balls[id].InPlay) table.PlaceBall(id, Balls[id].Position);
            }
            return table;
        }

        /// <summary>May the shooter hit this ball first, and is it there?</summary>
        public bool IsOn(int ballId)
        {
            return Balls[ballId].InPlay && Rules.IsLegalFirstContact(ballId);
        }

        /// <summary>The shot in the language of the physics.</summary>
        public CueStrike StrikeFor(ShotCandidate shot)
        {
            return new CueStrike
            {
                Direction = shot.Direction,
                Speed = SpeedForPower(shot.Power01),
                TipOffset = shot.TipOffset,
                Elevation = shot.StrikeElevation
            };
        }

        /// <summary>Inverse of the game's power curve. The curve only rises, so halving the interval finds it.</summary>
        public float PowerForSpeed(float speed)
        {
            float low = 0f;
            float high = 1f;
            for (int i = 0; i < 12; i++)
            {
                float middle = (low + high) * 0.5f;
                if (SpeedForPower(middle) < speed) low = middle;
                else high = middle;
            }
            return high;
        }
    }
}
