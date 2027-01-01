using System.Collections.Generic;
using Billiards.Core;

namespace Billiards.Rules
{
    /// <summary>
    /// 8-ball after the WPA rules, slightly simplified.
    ///
    /// Break: from behind the head string. Legal if an object ball drops or 4 object balls reach a cushion.
    ///   Dropped balls stay down and keep the turn, but never decide groups. After an illegal break the
    ///   opponent may play on or have the balls racked again. A scratch gives the opponent the cue ball
    ///   behind the head string, and so does any other foul of the stroke (the rules would also let them leave
    ///   it where it lies). An eight that is gone is respotted and the next player may ask for a new rack.
    /// Open table: any ball but the eight may be hit first. The first ball made decides the groups.
    ///   If a whole group is already gone, a player may claim it for one shot by hitting the eight first.
    /// Groups assigned: hit your own group first, or the eight once an earlier shot cleared your group.
    /// Making a ball: with a call for every shot only an own ball in the called pocket counts (naming the ball is
    ///   optional), and a safety never does. Otherwise every legally dropped own ball counts. It keeps the turn.
    /// Fouls: the opponent gets the cue ball anywhere. Balls dropped on a foul stay down but don't count.
    ///   Balls that fly off the table are a foul and stay out. Hitting the cue ball twice is a foul.
    ///   From behind the head string, the first ball hit must not be behind it as well.
    /// Eight ball: making it after an earlier shot cleared the group wins; losing it any other way loses.
    /// </summary>
    public sealed class EightBallRules : IPoolRules
    {
        // Bits 1-7 and 9-15 of PocketedMask.
        private const int AllSolids = 0x00FE;
        private const int AllStripes = 0xFE00;
        private const int UnusedBalls = ~0xFFFF;

        private CallRule calls;
        private MatchSnapshot state;

        public EightBallRules(int breakingPlayer, CallRule calls)
        {
            this.calls = calls;
            state = NewRack(breakingPlayer);
        }

        private EightBallRules(EightBallRules original)
        {
            calls = original.calls;
            state = original.state.Copy();
        }

        public MatchSnapshot Snapshot
        {
            get
            {
                MatchSnapshot snapshot = state;
                snapshot.MustCallPocket = MustCallPocket;
                return snapshot;
            }
        }

        /// <summary>From the next shot on. Only between two shots.</summary>
        public void ChangeCalls(CallRule rule)
        {
            calls = rule;
        }

        private bool MustCallPocket
        {
            get
            {
                if (state.Phase == MatchPhase.Break || state.Phase == MatchPhase.RackOver) return false;
                return calls == CallRule.EveryShot
                    || (calls == CallRule.EightOnly && IsLegalFirstContact(BallSet.Eight));
            }
        }

        public IPoolRules Clone()
        {
            return new EightBallRules(this);
        }

        public bool IsLegalFirstContact(int ballId)
        {
            if (state.Phase == MatchPhase.RackOver) return false;
            if (state.Phase == MatchPhase.Break) return ballId > BallSet.Cue;
            if (ballId == BallSet.Eight) return state.IsOnEight(state.CurrentPlayer) || CanClaimClearedGroup;
            return IsShootersBall(ballId);
        }

        public bool Choose(TurnChoice choice)
        {
            state.AcceptChoice(choice);
            switch (choice)
            {
                case TurnChoice.RerackAndBreak:
                    state = NewRack(state.CurrentPlayer);
                    return true;
                case TurnChoice.RerackOpponentBreaks:
                    state = NewRack(RackState.Opponent(state.CurrentPlayer));
                    return true;
                default:
                    return false;
            }
        }

        public TurnResult Resolve(ShotReport report)
        {
            state.ThrowIfNotReadyForShot();
            return state.Phase == MatchPhase.Break ? ResolveBreak(report) : ResolveShot(report);
        }

        private TurnResult ResolveBreak(ShotReport report)
        {
            TurnResult result = state.NewResult();
            result.Foul = FoulJudge.JudgeBreak(report, IsLegalFirstContact(report.FirstContact));
            result.TurnContinues = result.Foul == Foul.None && FoulJudge.DroppedObjectBall(report);

            bool strokeFoul = FoulJudge.JudgeStroke(report) != Foul.None;
            state.Phase = MatchPhase.OpenTable;
            state.TakeOffTable(report);
            state.StartNextTurn(result.TurnContinues, strokeFoul ? BallInHand.BehindHeadString : BallInHand.None);

            bool eightIsGone = FoulJudge.HasLeftTable(report, BallSet.Eight);
            if (eightIsGone) state.Respot(ref result, BallSet.Eight);

            if (result.Foul == Foul.IllegalBreak)
            {
                state.Choices = new[]
                {
                    TurnChoice.PlayOn, TurnChoice.RerackAndBreak, TurnChoice.RerackOpponentBreaks
                };
            }
            else if (eightIsGone)
            {
                state.Choices = new[] { TurnChoice.PlayOn, TurnChoice.RerackAndBreak };
            }
            return result;
        }

        private TurnResult ResolveShot(ShotReport report)
        {
            TurnResult result = state.NewResult();

            // Balls are taken off the table last: what was legal depends on the table before the shot.
            result.Foul = FoulJudge.JudgeShot(report, state.BallInHand, IsLegalFirstContact(report.FirstContact));
            if (FoulJudge.HasLeftTable(report, BallSet.Eight))
            {
                RackEnd end = JudgeEightBall(report, result.Foul);
                bool won = end == RackEnd.EightBallPotted;
                state.EndRack(ref result, won ? result.Shooter : RackState.Opponent(result.Shooter), end);
            }
            else
            {
                bool legal = result.Foul == Foul.None;
                if (legal) JudgeDroppedBalls(report, ref result);
                state.StartNextTurn(result.TurnContinues, legal ? BallInHand.None : BallInHand.Anywhere);
            }

            state.TakeOffTable(report);
            return result;
        }

        private RackEnd JudgeEightBall(ShotReport report, Foul foul)
        {
            if (report.OffTable.Contains(BallSet.Eight)) return RackEnd.FoulOnEightBall;

            bool claimedGroup = CanClaimClearedGroup && report.FirstContact == BallSet.Eight;
            if (!state.IsOnEight(state.CurrentPlayer) && !claimedGroup) return RackEnd.EightBallTooEarly;
            if (foul != Foul.None) return RackEnd.FoulOnEightBall;
            if (calls != CallRule.Off && !DroppedAsCalled(report, BallSet.Eight)) return RackEnd.EightBallWrongPocket;
            return RackEnd.EightBallPotted;
        }

        /// <summary>Decides whether the shooter made a ball, which keeps the turn and settles the groups.</summary>
        private void JudgeDroppedBalls(ShotReport report, ref TurnResult result)
        {
            List<int> ownBalls = report.Pocketed.FindAll(IsShootersBall);
            if (ownBalls.Count == 0) return;

            if (calls == CallRule.EveryShot)
            {
                ownBalls = ownBalls.FindAll(id => DroppedAsCalled(report, id));
                if (ownBalls.Count == 0)
                {
                    result.MissedCall = !report.Call.Safety;
                    return;
                }
            }

            result.TurnContinues = true;
            if (state.Phase == MatchPhase.OpenTable)
            {
                AssignGroups(BallSet.GroupOf(ownBalls[0]));
                result.GroupsJustAssigned = true;
            }
        }

        private void AssignGroups(BallGroup shooterGroup)
        {
            BallGroup otherGroup = BallSet.Opposite(shooterGroup);
            state.Player0Group = state.CurrentPlayer == 0 ? shooterGroup : otherGroup;
            state.Player1Group = state.CurrentPlayer == 1 ? shooterGroup : otherGroup;
            state.Phase = MatchPhase.GroupsAssigned;
        }

        private bool CanClaimClearedGroup => state.Phase == MatchPhase.OpenTable
            && (AreAllPocketed(AllSolids) || AreAllPocketed(AllStripes));

        private bool AreAllPocketed(int ballBits)
        {
            return (state.PocketedMask & ballBits) == ballBits;
        }

        /// <summary>A ball of the shooter's group; on an open table every solid and stripe counts.</summary>
        private bool IsShootersBall(int ballId)
        {
            BallGroup group = BallSet.GroupOf(ballId);
            return state.Phase == MatchPhase.OpenTable
                ? group != BallGroup.None
                : group == state.GroupOf(state.CurrentPlayer);
        }

        private static bool DroppedAsCalled(ShotReport report, int droppedBall)
        {
            ShotCall call = report.Call;
            return !call.Safety
                && (call.BallId < 0 || call.BallId == droppedBall)
                && call.PocketIndex == report.PocketOf(droppedBall);
        }

        private static MatchSnapshot NewRack(int breakingPlayer)
        {
            return RackState.NewRack(GameMode.EightBall, breakingPlayer, BallInHand.BehindHeadString, UnusedBalls);
        }
    }
}
