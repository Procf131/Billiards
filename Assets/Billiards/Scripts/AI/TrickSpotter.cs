using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Billiards.Core;
using Billiards.Progress;
using UnityEngine;

namespace Billiards.AI
{
    /// <summary>
    /// Finds up to three trick shots that a person can make, of different kinds if the table allows it.
    /// Geometry proposes, the most impressive first; the simulation corrects the aim until the ball drops and
    /// then measures how much aim and power may be off. The real referee and the real scorer have the last word.
    /// </summary>
    public sealed class TrickSpotter
    {
        public const int MaxTricks = 3;

        /// <summary>Less room than this would feel like luck. The game snaps the aim, so that part can be tight.</summary>
        public const float MinAimTolerance = 0.05f;
        public const float MinPowerTolerance = 0.03f;

        private const float MaxCorrection = 3f;
        private const int MaxAttempts = 6;

        // Steps to both sides, small at first because most windows are small.
        private static readonly float[] AimSteps = { 0.05f, 0.12f, 0.25f, 0.4f, 0.6f };
        private static readonly float[] PowerSteps = { 0.03f, 0.05f, 0.08f, 0.12f };

        // If a trick doesn't work out, it is often just too hard or too soft.
        private static readonly float[] SpeedFactors = { 1f, 0.75f, 1.35f };

        private readonly Situation situation;
        private readonly TrickGenerator generator;
        private readonly ShotSimulator simulator;
        private readonly BridgeHand hand;
        private readonly List<TrickShot> found = new List<TrickShot>();

        // Results of the last ZeroIn and MeasureWindow; iterators can't return values.
        private bool isReachable;
        private bool isSolved;
        private ShotCandidate solved;
        private float windowCentre;
        private float windowHalf;

        public TrickSpotter(Situation situation)
        {
            this.situation = situation;
            generator = new TrickGenerator(situation);
            simulator = new ShotSimulator(situation);
            hand = new BridgeHand(situation.CopyTable(), situation);
        }

        /// <summary>Grows while searching. The most impressive ideas are tried first, so they also come first.</summary>
        public IReadOnlyList<TrickShot> Found => found;

        /// <summary>Works in short slices like <see cref="ShotPlanner.Think"/>. Can be stopped at any time.</summary>
        public IEnumerator Search()
        {
            var ideas = new List<TrickShot>();
            for (int ball = 1; ball < BallSet.Count; ball++)
            {
                for (int pocket = 0; pocket < Table.Geometry.Pockets.Length; pocket++)
                {
                    ideas.AddRange(generator.For(ball, pocket).Where(idea => idea.AimTolerance >= MinAimTolerance));
                    yield return null;
                }
            }
            ideas.Sort((a, b) => Appeal(b).CompareTo(Appeal(a)));

            // First one of each kind, then whatever else there is.
            var moreOfTheSame = new List<TrickShot>();
            foreach (TrickShot idea in ideas)
            {
                if (found.Count == MaxTricks) yield break;
                if (found.Exists(trick => trick.Kind == idea.Kind))
                {
                    moreOfTheSame.Add(idea);
                    continue;
                }
                IEnumerator trial = TryIdea(idea);
                while (trial.MoveNext()) yield return null;
            }
            foreach (TrickShot idea in moreOfTheSame)
            {
                if (found.Count == MaxTricks) yield break;
                if (found.Exists(trick => IsNearlyTheSame(trick, idea))) continue;
                IEnumerator trial = TryIdea(idea);
                while (trial.MoveNext()) yield return null;
            }
        }

        // Spectacular beats safe, but something that hardly ever works isn't worth the time to try it out.
        private static float Appeal(TrickShot idea)
        {
            return StyleOf(idea.Kind) * Mathf.Sqrt(Mathf.Min(idea.AimTolerance, 0.5f));
        }

        private static float StyleOf(TrickKind kind)
        {
            switch (kind)
            {
                case TrickKind.Jump: return 4f;
                case TrickKind.Swerve: return 3f;
                case TrickKind.Carom: return 2f;
                case TrickKind.Kick: return 1.7f;
                case TrickKind.Combination: return 1.4f;
                case TrickKind.Bank: return 1.3f;
                default: return 0.5f;
            }
        }

        private static bool IsNearlyTheSame(TrickShot a, TrickShot b)
        {
            return a.Kind == b.Kind && a.Shot.Call.BallId == b.Shot.Call.BallId
                && Vector2.Angle(a.Shot.Direction, b.Shot.Direction) < 5f;
        }

        private IEnumerator TryIdea(TrickShot idea)
        {
            int before = found.Count;
            foreach (float factor in SpeedFactors)
            {
                ShotCandidate shot = idea.Shot;
                shot.Power01 = situation.PowerForSpeed(situation.SpeedForPower(shot.Power01) * factor);
                idea.Shot = hand.TakeStance(shot);

                IEnumerator trial = TryAtThisSpeed(idea);
                while (trial.MoveNext()) yield return null;
                if (found.Count > before || !isReachable) yield break;
                idea.Shot = shot;
            }
        }

        private IEnumerator TryAtThisSpeed(TrickShot idea)
        {
            IEnumerator aiming = ZeroIn(idea);
            while (aiming.MoveNext()) yield return null;
            if (!isSolved) yield break;
            ShotCandidate shot = solved;

            IEnumerator measuring = MeasureWindow(idea.Banks, power => WithPower(shot, power), PowerSteps);
            while (measuring.MoveNext()) yield return null;
            if (windowHalf < MinPowerTolerance) yield break;
            idea.PowerTolerance = windowHalf;
            shot = WithPower(shot, windowCentre);

            measuring = MeasureWindow(idea.Banks, degrees => Turned(shot, degrees), AimSteps);
            while (measuring.MoveNext()) yield return null;
            if (windowHalf < MinAimTolerance) yield break;
            idea.AimTolerance = windowHalf;
            idea.Shot = Turned(shot, windowCentre);

            IEnumerator play = simulator.Play(idea.Shot);
            while (play.MoveNext()) yield return null;
            AddIfRewarded(idea);
        }

        /// <summary>
        /// Like zeroing in a gun: fire, fire again a little to the side, and work out from the two misses where to
        /// aim. Starts with the practice strokes, which already send the first ball the right way.
        /// </summary>
        private IEnumerator ZeroIn(TrickShot idea)
        {
            isSolved = false;
            IEnumerator practice = simulator.Practise(idea.Shot);
            while (practice.MoveNext()) yield return null;
            isReachable = simulator.AimIsGood;
            if (!isReachable) yield break;
            ShotCandidate shot = simulator.Shot;

            float lastMiss = float.MaxValue;
            float turn = 0.15f;
            for (int i = 0; i < MaxAttempts; i++)
            {
                IEnumerator attempt = simulator.TryCall(shot, idea.Banks);
                while (attempt.MoveNext()) yield return null;
                if (simulator.MadeCall)
                {
                    isSolved = true;
                    solved = shot;
                    yield break;
                }

                float miss = simulator.Miss;
                if (miss == float.MaxValue) yield break; // the ball was never touched
                if (i > 0)
                {
                    float change = miss - lastMiss;
                    if (Mathf.Abs(change) < 0.0005f) yield break;
                    turn *= -miss / change;
                    if (Mathf.Abs(turn) > MaxCorrection) yield break;
                }
                lastMiss = miss;
                shot = Turned(shot, turn);
            }
        }

        /// <summary>Walks away from a shot that works, to both sides, until it stops working.</summary>
        private IEnumerator MeasureWindow(int banks, Func<float, ShotCandidate> vary, float[] steps)
        {
            float low = 0f;
            float high = 0f;
            for (int side = -1; side <= 1; side += 2)
            {
                foreach (float step in steps)
                {
                    IEnumerator attempt = simulator.TryCall(vary(side * step), banks);
                    while (attempt.MoveNext()) yield return null;
                    if (!simulator.MadeCall) break;
                    if (side < 0) low = -step;
                    else high = step;
                }
            }
            windowCentre = (low + high) * 0.5f;
            windowHalf = (high - low) * 0.5f;
        }

        private void AddIfRewarded(TrickShot trick)
        {
            TurnResult result = situation.Rules.Clone().Resolve(simulator.Report);
            List<TrickAward> awards = TrickScorer.Score(simulator.History, simulator.Stroke, simulator.Report, result);
            if (awards.Count == 0) return; // not legal, or nothing special after all

            // Named after what it earns most for, so that the card and the banner afterwards agree.
            trick.Name = awards.OrderByDescending(award => award.Points).First().Name;
            trick.Points = awards.Sum(award => award.Points);
            trick.Stars = StarsFor(trick);
            found.Add(trick);
        }

        private static int StarsFor(TrickShot trick)
        {
            bool isForgiving = trick.AimTolerance >= 0.3f && trick.PowerTolerance >= 0.08f;
            bool isTouchy = trick.AimTolerance < 0.15f || trick.PowerTolerance < 0.05f;
            return isForgiving ? 1 : isTouchy ? 3 : 2;
        }

        private static ShotCandidate Turned(ShotCandidate shot, float degrees)
        {
            shot.Direction = ShotGeometry.Rotate(shot.Direction, degrees);
            return shot;
        }

        private static ShotCandidate WithPower(ShotCandidate shot, float change)
        {
            shot.Power01 = Mathf.Clamp(shot.Power01 + change, 0.01f, shot.Stance.MaxPower);
            return shot;
        }
    }
}
