using System.Collections;
using System.Collections.Generic;
using Billiards.Core;
using Billiards.Rules;
using UnityEngine;

namespace Billiards.AI
{
    /// <summary>
    /// Finds a trick shot that a person can actually make. Geometry proposes, most impressive and forgiving
    /// first; then the simulation swings the aim from side to side to find the window in which the shot works.
    /// The first idea with a window that is wide enough wins.
    /// </summary>
    public sealed class TrickSpotter
    {
        /// <summary>A trick is only shown if the aim may be off by this much to either side.</summary>
        public const float MinToleranceDegrees = 0.25f;

        // Geometry can be off by about this much, because cushions and spinning balls don't behave ideally.
        private const float SearchDegrees = 1.2f;
        private const int MaxIdeas = 20;
        private const float MaxSeconds = 5f;

        private readonly Situation situation;
        private readonly ShotSimulator simulator;
        private readonly BridgeHand hand;

        public TrickSpotter(Situation situation)
        {
            this.situation = situation;
            simulator = new ShotSimulator(situation);
            hand = new BridgeHand(situation.CopyTable(), situation);
        }

        /// <summary>Null until a trick has been found.</summary>
        public TrickShot? Found { get; private set; }

        /// <summary>Works in short slices like <see cref="ShotPlanner.Think"/>. Can be stopped at any time.</summary>
        public IEnumerator Search()
        {
            var ideas = new List<TrickShot>();
            foreach (TrickShot idea in new TrickGenerator(situation).All())
            {
                if (idea.ToleranceDegrees >= MinToleranceDegrees) ideas.Add(idea);
                yield return null;
            }
            ideas.Sort((a, b) => Appeal(b).CompareTo(Appeal(a)));

            for (int i = 0; i < ideas.Count && i < MaxIdeas && Found == null; i++)
            {
                IEnumerator trial = TryIdea(ideas[i]);
                while (trial.MoveNext()) yield return null;
            }
        }

        // More forgiveness than this makes no difference to a person, so then the better style decides.
        private static float Appeal(TrickShot idea)
        {
            return idea.Style * Mathf.Min(idea.ToleranceDegrees, 1f);
        }

        private IEnumerator TryIdea(TrickShot idea)
        {
            // First make sure that the first ball goes where it should, then search around that aim.
            IEnumerator practice = simulator.Practise(hand.TakeStance(idea.Shot));
            while (practice.MoveNext()) yield return null;
            if (!simulator.AimIsGood) yield break;
            idea.Shot = simulator.Shot;

            // The window is about two tolerances wide, so steps of one tolerance cannot jump over it.
            float step = Mathf.Clamp(idea.ToleranceDegrees, MinToleranceDegrees, 0.6f);
            int reach = Mathf.CeilToInt(SearchDegrees / step);
            for (int i = 0; i <= 2 * reach; i++)
            {
                // 0, 1, -1, 2, -2 ...: most ideas are nearly right to begin with.
                int offset = i % 2 == 0 ? -i / 2 : (i + 1) / 2;
                IEnumerator attempt = simulator.TryCall(Turned(idea.Shot, offset * step), MaxSeconds);
                while (attempt.MoveNext()) yield return null;
                if (!simulator.MadeCall) continue;

                IEnumerator check = FindWindow(idea, offset * step);
                while (check.MoveNext()) yield return null;
                yield break;
            }
        }

        /// <summary>Starting from an aim that works, walks to both sides until it stops working.</summary>
        private IEnumerator FindWindow(TrickShot idea, float works)
        {
            const float step = 0.1f;
            float left = works;
            float right = works;
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 1; i <= 6; i++)
                {
                    IEnumerator attempt = simulator.TryCall(Turned(idea.Shot, works + side * i * step), MaxSeconds);
                    while (attempt.MoveNext()) yield return null;
                    if (!simulator.MadeCall) break;
                    if (side < 0) left = works - i * step;
                    else right = works + i * step;
                }
            }

            idea.ToleranceDegrees = (right - left) * 0.5f;
            if (idea.ToleranceDegrees < MinToleranceDegrees - 0.001f) yield break;

            idea.Shot = Turned(idea.Shot, (left + right) * 0.5f);
            IEnumerator play = simulator.Play(idea.Shot);
            while (play.MoveNext()) yield return null;
            if (IsRewarded()) Found = idea;
        }

        /// <summary>The referee has the last word: the trick must keep the turn or win.</summary>
        private bool IsRewarded()
        {
            TurnResult result = situation.Rules.Clone().Resolve(simulator.Report);
            return result.TurnContinues || result.Winner == result.Shooter;
        }

        private static ShotCandidate Turned(ShotCandidate shot, float degrees)
        {
            shot.Direction = ShotGeometry.Rotate(shot.Direction, degrees);
            return shot;
        }
    }
}
