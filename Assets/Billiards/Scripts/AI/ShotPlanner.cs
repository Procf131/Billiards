using System;
using System.Collections;
using System.Collections.Generic;
using Billiards.Core;
using Billiards.Rules;
using UnityEngine;

namespace Billiards.AI
{
    /// <summary>
    /// Decides one shot: list what geometry allows, play each option on a private table, let a copy of the
    /// referee judge it, keep the best. The same input always gives the same shot.
    /// </summary>
    public sealed class ShotPlanner
    {
        // Roughly a pot that works 4 times out of 10. Below this, safeties are worth a look too.
        private const float DecentValue = 0.2f;
        private const int SafetiesPerPot = 3;
        private const int PotsPerSlice = 16;

        // Multiples of the slowest speed that reaches the pocket. More speed moves the cue ball further.
        private static readonly float[] SpeedFactors = { 1f, 1.6f, 2.5f };
        private static readonly float[] FollowAndDraw = { 0.6f, -0.6f };

        private readonly IPoolRules rules;
        private readonly ComputerDifficulty difficulty;
        private readonly ShotGenerator generator;
        private readonly ShotSimulator simulator;

        /// <param name="balls">Indexed by ball id. The planner keeps the array, so don't change it while thinking.</param>
        /// <param name="ballInHand">True when the cue ball still has to be placed.</param>
        public ShotPlanner(BallState[] balls, IPoolRules rules, PhysicsParams physics,
            Func<float, float> speedForPower, ComputerDifficulty difficulty, bool ballInHand)
        {
            this.rules = rules;
            this.difficulty = difficulty;
            generator = new ShotGenerator(balls, rules, physics, speedForPower, difficulty.AimErrorDegrees, ballInHand);
            simulator = new ShotSimulator(balls, rules, physics, speedForPower);

            ShotCandidate fallback = generator.LastResort();
            fallback.Value = float.NegativeInfinity;
            Best = fallback;
        }

        /// <summary>Best shot found so far. Playable at any moment, so thinking can be cut short.</summary>
        public ShotCandidate Best { get; private set; }

        /// <summary>
        /// Simple answer to the referee's question: shoot if the table offers a fair shot, otherwise make it
        /// somebody else's problem.
        /// </summary>
        public static TurnChoice Choose(IPoolRules rules, BallState[] balls, float aimErrorDegrees)
        {
            MatchSnapshot match = rules.Snapshot;
            bool canPlaceCueBall = match.BallInHand != BallInHand.None;
            if (canPlaceCueBall || ShotJudge.BestPotChance(rules, balls, aimErrorDegrees) >= ShotJudge.FairChance)
            {
                return TurnChoice.PlayOn;
            }

            foreach (TurnChoice choice in match.Choices)
            {
                if (choice == TurnChoice.PassBack || choice == TurnChoice.RerackAndBreak) return choice;
            }
            return TurnChoice.PlayOn;
        }

        /// <summary>
        /// Every MoveNext runs one short slice (a fraction of a millisecond). Call it until it returns false,
        /// or stop earlier and play <see cref="Best"/>.
        /// </summary>
        public IEnumerator Think()
        {
            if (rules.Snapshot.Phase == MatchPhase.Break)
            {
                // The outcome of a break is a lottery for a human stroke, so there is nothing to plan.
                Best = generator.Break();
                yield break;
            }

            var pots = new List<ShotCandidate>();
            foreach (ShotCandidate pot in generator.Pots())
            {
                pots.Add(pot);
                if (pots.Count % PotsPerSlice == 0) yield return null;
            }
            pots.Sort((a, b) => b.PotChance.CompareTo(a.PotChance));

            foreach (ShotCandidate shot in ShotsToTry(pots))
            {
                IEnumerator play = simulator.Play(shot);
                while (play.MoveNext()) yield return null;
                KeepIfBest(shot);
            }
        }

        /// <summary>
        /// Lazy on purpose: each shot is simulated and judged before the next one is asked for, so the later
        /// stages can look at <see cref="Best"/> and only run when they are needed.
        /// </summary>
        private IEnumerable<ShotCandidate> ShotsToTry(List<ShotCandidate> pots)
        {
            for (int i = 0; i < pots.Count && i < difficulty.SimulatedCandidates; i++)
            {
                foreach (float factor in SpeedFactors) yield return WithSpeed(pots[i], pots[i].SpeedToReach * factor);
            }

            if (Best.Value > DecentValue)
            {
                // The pot is settled. Only see whether follow or draw leaves an easier next shot.
                ShotCandidate pot = Best;
                foreach (float spin in FollowAndDraw)
                {
                    pot.TipOffset = new Vector2(0f, spin);
                    yield return pot;
                }
                yield break;
            }

            if (rules.Snapshot.PushOutAvailable)
            {
                foreach (ShotCandidate pushOut in generator.PushOuts()) yield return pushOut;
            }

            int safetiesLeft = difficulty.SimulatedCandidates * SafetiesPerPot;
            foreach (ShotCandidate safety in generator.Safeties())
            {
                if (safetiesLeft-- == 0) break;
                yield return safety;
            }

            foreach (ShotCandidate kick in generator.Kicks())
            {
                // Kicks are a way out of a foul, not a choice: stop as soon as anything legal is known.
                if (Best.Value > ShotJudge.FoulValue) yield break;
                yield return kick;
            }
        }

        private ShotCandidate WithSpeed(ShotCandidate shot, float speed)
        {
            shot.Power01 = generator.PowerForSpeed(speed);
            return shot;
        }

        /// <summary>Lets a copy of the referee judge the shot that was just simulated.</summary>
        private void KeepIfBest(ShotCandidate shot)
        {
            IPoolRules referee = rules.Clone();
            TurnResult result = referee.Resolve(simulator.Report);

            // A ball that drops by accident during a safety could drop again, but don't count on it.
            float successChance = shot.PotChance > 0f ? shot.PotChance : ShotJudge.FlukeChance;
            shot.Value = ShotJudge.Evaluate(result, referee, simulator.Balls, successChance, difficulty.AimErrorDegrees);
            if (shot.Value > Best.Value) Best = shot;
        }
    }
}
