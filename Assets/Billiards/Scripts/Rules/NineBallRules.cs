using Billiards.Core;

namespace Billiards.Rules
{
    /// <summary>
    /// 9-ball after the WPA rules.
    ///
    /// Every shot: hit the lowest ball on the table first. Any legally dropped ball keeps the turn, no calling.
    /// Break: from behind the head string; an object ball must drop or 4 object balls must reach a cushion.
    ///   On a weak break (fewer than 3 object balls dropped or crossed the head string) drops don't count,
    ///   and the opponent may shoot or hand the shot back. Handed back, the breaker may push out.
    /// Nine ball: dropping it legally wins at any time, even on the break or off another ball. On a foul, a
    ///   push-out or a weak break it is respotted. Other balls always stay down.
    /// Fouls: the opponent gets the cue ball anywhere. Three in a row by one player, with no legal shot of
    ///   their own in between, lose the rack.
    /// Push-out: the first shot after a good break may be announced as a push-out. Then only a scratch
    ///   is a foul, the turn passes, and the opponent may shoot or hand the shot back.
    /// </summary>
    public sealed class NineBallRules : IPoolRules
    {
        private const int FoulsToLose = 3;
        private const int MinActiveBallsOnBreak = 3;

        // Every bit from ball 10 up: balls this game doesn't use count as gone from the start.
        private const int UnusedBalls = ~0x3FF;

        private MatchSnapshot state;
        private bool passBackAllowsPushOut;

        public NineBallRules(int breakingPlayer)
        {
            state = new MatchSnapshot
            {
                Mode = GameMode.NineBall,
                Phase = MatchPhase.Break,
                CurrentPlayer = breakingPlayer,
                BallInHand = BallInHand.BehindHeadString,
                Winner = RackState.Nobody,
                PocketedMask = UnusedBalls
            };
        }

        private NineBallRules(NineBallRules original)
        {
            state = original.state.Copy();
            passBackAllowsPushOut = original.passBackAllowsPushOut;
        }

        public MatchSnapshot Snapshot => state;

        public IPoolRules Clone()
        {
            return new NineBallRules(this);
        }

        public bool IsLegalFirstContact(int ballId)
        {
            return state.Phase != MatchPhase.RackOver && ballId == state.LowestBall();
        }

        /// <summary>The only choice in 9-ball is who shoots next, so it never needs a new rack.</summary>
        public bool Choose(TurnChoice choice)
        {
            state.AcceptChoice(choice);
            if (choice == TurnChoice.PassBack)
            {
                state.StartNextTurn(false, BallInHand.None);
                state.PushOutAvailable = passBackAllowsPushOut;
            }
            return false;
        }

        public TurnResult Resolve(ShotReport report)
        {
            state.ThrowIfNotReadyForShot();

            bool isBreak = state.Phase == MatchPhase.Break;
            TurnResult result = state.NewResult();
            result.WasPushOut = report.Call.PushOut && state.PushOutAvailable;
            result.Foul = JudgeFoul(report, result.WasPushOut);
            bool foul = result.Foul != Foul.None;
            result.WasWeakBreak = isBreak && !foul && IsWeakBreak(report);

            bool opponentDecides = !foul && (result.WasPushOut || result.WasWeakBreak);
            bool dropsCount = !foul && !opponentDecides;

            state.PushOutAvailable = isBreak && dropsCount;
            passBackAllowsPushOut = result.WasWeakBreak;
            state.Phase = MatchPhase.Rotation;
            state.MarkPocketed(report.Pocketed);
            CountFoul(result.Shooter, foul);

            bool nineDropped = report.Pocketed.Contains(BallSet.Nine);
            if (nineDropped && dropsCount)
            {
                state.EndRack(ref result, result.Shooter, RackEnd.NineBallPotted);
                return result;
            }
            if (nineDropped) state.Respot(ref result, BallSet.Nine);

            if (state.FoulsOf(result.Shooter) == FoulsToLose)
            {
                state.EndRack(ref result, RackState.Opponent(result.Shooter), RackEnd.ThreeFouls);
                return result;
            }

            result.TurnContinues = dropsCount && FoulJudge.DroppedObjectBall(report);
            state.StartNextTurn(result.TurnContinues, foul ? BallInHand.Anywhere : BallInHand.None);
            if (opponentDecides) state.Choices = new[] { TurnChoice.PlayOn, TurnChoice.PassBack };
            return result;
        }

        private Foul JudgeFoul(ShotReport report, bool isPushOut)
        {
            if (isPushOut) return FoulJudge.Scratched(report) ? Foul.Scratch : Foul.None;

            bool legalFirstContact = IsLegalFirstContact(report.FirstContact);
            return state.Phase == MatchPhase.Break
                ? FoulJudge.JudgeBreak(report, legalFirstContact)
                : FoulJudge.JudgeShot(report, state.BallInHand, legalFirstContact);
        }

        /// <summary>Only for foul-free breaks, so Pocketed holds no cue ball. The recorder never counts a ball twice.</summary>
        private static bool IsWeakBreak(ShotReport report)
        {
            return report.Pocketed.Count + report.ObjectBallsPastHeadString < MinActiveBallsOnBreak;
        }

        /// <summary>A push-out needs no special case: it only follows a legal break, when both counts are still 0.</summary>
        private void CountFoul(int shooter, bool foul)
        {
            int inARow = foul ? state.FoulsOf(shooter) + 1 : 0;
            if (shooter == 0) state.Player0Fouls = inARow;
            else state.Player1Fouls = inARow;
        }
    }
}
