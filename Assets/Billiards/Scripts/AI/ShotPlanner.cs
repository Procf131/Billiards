using System.Collections;
using System.Collections.Generic;
using Billiards.Core;
using Billiards.Rules;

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
        private const float HopelessChance = 0.1f;
        private const int SafetiesPerPot = 3;
        private const int PotsPerSlice = 16;

        // Multiples of the slowest speed that reaches the pocket. More speed moves the cue ball further.
        private static readonly float[] SpeedFactors = { 1f, 1.6f, 2.5f };
        private static readonly float[] FollowAndDraw = { 0.6f, -0.75f };

        private readonly Situation situation;
        private readonly ComputerDifficulty difficulty;
        private readonly ShotGenerator generator;
        private readonly ShotSimulator simulator;

        public ShotPlanner(Situation situation, ComputerDifficulty difficulty)
        {
            this.situation = situation;
            this.difficulty = difficulty;
            generator = new ShotGenerator(situation, difficulty.AimErrorDegrees);
            simulator = new ShotSimulator(situation);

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
            if (canPlaceCueBall || ShotJudge.BestPotValue(rules, balls, aimErrorDegrees) >= ShotJudge.FairChance)
            {
                return TurnChoice.PlayOn;
            }

            foreach (TurnChoice choice in match.Choices)
            {
                bool handsItOver = choice == TurnChoice.PassBack || choice == TurnChoice.OffenderPlaysAgain;
                if (handsItOver || choice == TurnChoice.RerackAndBreak) return choice;
            }
            return TurnChoice.PlayOn;
        }

        /// <summary>
        /// Every MoveNext runs one short slice (a fraction of a millisecond). Call it until it returns false,
        /// or stop earlier and play <see cref="Best"/>.
        /// </summary>
        public IEnumerator Think()
        {
            if (situation.Match.Phase == MatchPhase.Break && situation.Match.Mode != GameMode.Snooker)
            {
                // The outcome of a power break is a lottery for a human stroke, so there is nothing to plan. In
                // snooker the first shot is a careful safety like any other.
                Best = generator.Break();
                yield break;
            }

            int looked = 0;
            var pots = new List<ShotCandidate>();
            foreach (ShotCandidate pot in generator.Pots())
            {
                if (pot.PotChance > HopelessChance) pots.Add(pot);
                if (++looked % PotsPerSlice == 0) yield return null;
            }
            pots.Sort((a, b) => Promise(b).CompareTo(Promise(a)));

            foreach (ShotCandidate shot in ShotsToTry(pots))
            {
                if (shot.RisksDoubleHit) continue;
                IEnumerator play = simulator.Play(shot);
                while (play.MoveNext()) yield return null;
                KeepIfBest(simulator.Shot);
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
                foreach (float factor in SpeedFactors) yield return generator.Vary(pots[i], factor, 0f);
            }

            if (Best.Value > DecentValue)
            {
                // The pot is settled. Only see whether follow or draw leaves an easier next shot.
                ShotCandidate pot = Best;
                foreach (float spin in FollowAndDraw) yield return generator.Vary(pot, 1f, spin);
                yield break;
            }

            if (situation.Match.PushOutAvailable || situation.Match.TouchingBall > 0)
            {
                foreach (ShotCandidate roll in generator.FreeRolls()) yield return roll;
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

        private float Promise(ShotCandidate pot)
        {
            return pot.PotChance * ShotJudge.WorthOfBall(situation.Match.Mode, pot.Pot.Ball);
        }

        /// <summary>Lets a copy of the referee judge the shot that was just simulated.</summary>
        private void KeepIfBest(ShotCandidate shot)
        {
            IPoolRules referee = situation.Rules.Clone();
            TurnResult result = referee.Resolve(simulator.Report);
            simulator.Respot(result.Respots, referee.Snapshot.BallInHand != BallInHand.None);
            shot.Value = ShotJudge.Evaluate(shot, result, referee, simulator.Balls, difficulty.AimErrorDegrees);
            if (shot.Value > Best.Value) Best = shot;
        }
    }
}
