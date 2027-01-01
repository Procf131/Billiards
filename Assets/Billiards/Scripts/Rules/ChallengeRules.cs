using System.Linq;
using Billiards.Core;
using UnityEngine;

namespace Billiards.Rules
{
    /// <summary>
    /// One attempt at a trick shot challenge.
    ///
    /// Player 0 is always at the table and may hit any ball first. The attempt is solved when every target has
    ///   dropped, in the demanded pocket if there is one. Missing only costs a shot; the balls stay where they are.
    /// It fails on a scratch, a ball off the table or a double hit, when a target drops into the wrong pocket, and
    ///   when no shots are left.
    /// Stars: three, minus one for every shot after the first, minus one if none of the shots was done the intended
    ///   way. A solved attempt is always worth at least one.
    /// A failed attempt is won by player 1, who stands for the table.
    /// </summary>
    public sealed class ChallengeRules : IPoolRules
    {
        private const int Player = 0;
        private const int TheTable = 1;

        private readonly ChallengeLevel level;
        private MatchSnapshot state;
        private bool doneTheIntendedWay;

        public ChallengeRules(ChallengeLevel level)
        {
            this.level = level;
            int unusedBalls = ~0;
            foreach (int id in level.Balls.Keys) unusedBalls &= ~(1 << id);

            state = RackState.NewRack(GameMode.Challenge, Player, level.CueBallInHand, unusedBalls);
            state.Phase = MatchPhase.Challenge;
            state.ShotsLeft = level.MaxShots;
        }

        private ChallengeRules(ChallengeRules original)
        {
            level = original.level; // never changes, so both can share it
            state = original.state.Copy();
            doneTheIntendedWay = original.doneTheIntendedWay;
        }

        public MatchSnapshot Snapshot => state;

        public IPoolRules Clone()
        {
            return new ChallengeRules(this);
        }

        public bool IsLegalFirstContact(int ballId)
        {
            return state.Phase != MatchPhase.RackOver && ballId > BallSet.Cue && !state.IsPocketed(ballId);
        }

        /// <summary>A challenge never offers a choice, so this always throws.</summary>
        public bool Choose(TurnChoice choice)
        {
            state.AcceptChoice(choice);
            return false;
        }

        public TurnResult Resolve(ShotReport report)
        {
            state.ThrowIfNotReadyForShot();

            TurnResult result = state.NewResult();
            result.Foul = FoulJudge.JudgeStroke(report);
            state.TakeOffTable(report);
            state.BallInHand = BallInHand.None;
            state.ShotsLeft--;
            doneTheIntendedWay |= IsIntendedWay(report);

            bool isSolved = level.Targets.All(state.IsPocketed);
            if (result.Foul != Foul.None || AnyTargetInWrongPocket(report))
            {
                state.EndRack(ref result, TheTable, RackEnd.ChallengeFailed);
            }
            else if (isSolved)
            {
                state.Stars = CountStars();
                state.EndRack(ref result, Player, RackEnd.ChallengeSolved);
            }
            else if (state.ShotsLeft == 0)
            {
                state.EndRack(ref result, TheTable, RackEnd.ChallengeFailed);
            }
            else
            {
                result.TurnContinues = true;
            }
            return result;
        }

        private bool AnyTargetInWrongPocket(ShotReport report)
        {
            if (level.Pocket == ChallengeLevel.AnyPocket) return false;
            return level.Targets.Any(id => report.Pocketed.Contains(id) && report.PocketOf(id) != level.Pocket);
        }

        private bool IsIntendedWay(ShotReport report)
        {
            bool hasTrick = level.Tricks == Trick.None || (report.Tricks & level.Tricks) != 0;
            bool pottedEnough = level.Targets.Count(report.Pocketed.Contains) >= level.BallsInOneShot;
            return hasTrick && pottedEnough && IsCueBallInGoal(report);
        }

        private bool IsCueBallInGoal(ShotReport report)
        {
            if (level.CueBallGoal == null) return true;
            if (report.RestPositions == null) return false;

            Vector2 cueBall = report.RestPositions[BallSet.Cue];
            return Vector2.Distance(cueBall, level.CueBallGoal.Value) <= level.CueBallGoalRadius;
        }

        private int CountStars()
        {
            int furtherShots = level.MaxShots - state.ShotsLeft - 1;
            int stars = ChallengeLevel.MaxStars - furtherShots - (doneTheIntendedWay ? 0 : 1);
            return Mathf.Max(1, stars);
        }
    }
}
