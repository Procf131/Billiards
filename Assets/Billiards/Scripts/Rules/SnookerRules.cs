using System.Collections.Generic;
using Billiards.Core;
using UnityEngine;

namespace Billiards.Rules
{
    /// <summary>
    /// One frame of snooker after the WPBSA rules (rulebook 2024-25, section 3).
    ///
    /// Order: a red, any colour, a red, any colour... After a red the first colour hit counts as nominated.
    ///   The colour after the last red is still free, then the colours follow in order of value and stay down.
    /// Points: red 1, yellow 2, green 3, brown 4, blue 5, pink 6, black 7. Several reds in one shot all count.
    ///   A scoring shot keeps the turn. There is no cushion rule: just touching the ball on is enough.
    /// Fouls: scratch, a ball off the table, the cue ball hit twice, nothing hit, a ball hit first or dropped that
    ///   is not on. They score nothing for the shooter and give the opponent the value of the ball on or of the
    ///   highest ball involved, at least 4. After a red, a foul before any colour was hit costs 7. Colours that
    ///   dropped or flew off return, reds don't. If the cue ball is gone it is played from the D. The opponent may
    ///   make the offender play again.
    /// Free ball: when a foul leaves the next player snookered, any ball may be played as the ball on, for the
    ///   value of the ball on. If it drops it returns. Hiding the opponent behind it is a foul.
    /// Touching ball: a ball on that the cue ball rests against counts as hit, so the player may play away from it.
    /// End: the first pot or foul with only the black left. On equal points the black returns and is played from
    ///   the D. The player who did not break off goes first (the rules draw lots, but a referee without chance
    ///   can be copied for the computer to think ahead, and nobody can steer this one).
    ///
    /// Left out: "foul and a miss" with balls put back and its warnings, giving up a frame, stalemate, moving a
    ///   touching ball (push stroke), hitting two balls at the same moment. Jumping over a ball is a foul in the
    ///   real rules, but a ShotReport doesn't tell what the cue ball flew over, so here it is allowed.
    /// </summary>
    public sealed class SnookerRules : IPoolRules
    {
        private const int MinPenalty = 4;
        private const int NoColourNominatedPenalty = 7;

        // Every bit above the black.
        private const int UnusedBalls = ~0x3FFFFF;

        private readonly int breakingPlayer;
        private MatchSnapshot state;

        public SnookerRules(int breakingPlayer)
        {
            this.breakingPlayer = breakingPlayer;
            state = RackState.NewRack(GameMode.Snooker, breakingPlayer, BallInHand.InTheD, UnusedBalls);
            state.BallOn = BallOn.Red;
        }

        private SnookerRules(SnookerRules original)
        {
            breakingPlayer = original.breakingPlayer;
            state = original.state.Copy();
        }

        public MatchSnapshot Snapshot => state;

        public IPoolRules Clone()
        {
            return new SnookerRules(this);
        }

        public bool IsLegalFirstContact(int ballId)
        {
            if (state.Phase == MatchPhase.RackOver || ballId <= BallSet.Cue) return false;
            return state.FreeBall || state.TouchingBall >= 0 || IsBallOn(ballId);
        }

        public bool Choose(TurnChoice choice)
        {
            state.AcceptChoice(choice);
            if (choice == TurnChoice.OffenderPlaysAgain)
            {
                state.StartNextTurn(false, state.BallInHand);
                state.FreeBall = false;
            }
            return false;
        }

        public TurnResult Resolve(ShotReport report)
        {
            state.ThrowIfNotReadyForShot();

            TurnResult result = state.NewResult();
            bool onlyBlackLeft = state.LowestBall() == SnookerSet.Black;
            int played = BallPlayed(report);

            result.Foul = JudgeFoul(report, played);
            bool foul = result.Foul != Foul.None;
            if (foul) result.PenaltyPoints = PenaltyFor(report, played);
            else result.Points = PointsFor(report, played);

            AddPoints(result.Shooter, result.Points);
            AddPoints(RackState.Opponent(result.Shooter), result.PenaltyPoints);
            state.BreakPoints = result.Points > 0 ? state.BreakPoints + result.Points : 0;

            List<int> returning = report.Pocketed.FindAll(id => SnookerSet.IsColour(id) && (foul || !StaysDown(id)));
            returning.AddRange(report.OffTable.FindAll(SnookerSet.IsColour));
            state.TakeOffTable(report);

            if (onlyBlackLeft && (foul || result.Points > 0)) FinishFrame(ref result);
            else StartNextShot(report, returning, ref result);
            return result;
        }

        // --- Judging the shot ---

        /// <summary>The ball that counts as hit first. Playing away from a touching ball counts as hitting it.</summary>
        private int BallPlayed(ShotReport report)
        {
            bool playedAway = state.TouchingBall >= 0 && !IsBallOn(report.FirstContact);
            return playedAway ? state.TouchingBall : report.FirstContact;
        }

        private Foul JudgeFoul(ShotReport report, int played)
        {
            Foul strokeFoul = FoulJudge.JudgeStroke(report);
            if (strokeFoul != Foul.None) return strokeFoul;

            if (played < 0) return Foul.NoContact;
            if (!IsLegalFirstContact(played)) return Foul.WrongBallFirst;
            if (report.Pocketed.Exists(id => !MayDrop(id, played))) return Foul.WrongBallPotted;
            return HidesBehindFreeBall(report, played) ? Foul.SnookeredByFreeBall : Foul.None;
        }

        /// <summary>After a red only the colour that was hit may drop, otherwise the ball on and a free ball.</summary>
        private bool MayDrop(int ballId, int played)
        {
            return ballId == played || (state.BallOn != BallOn.AnyColour && IsBallOn(ballId));
        }

        private int PointsFor(ShotReport report, int played)
        {
            // Without a foul only balls dropped that were allowed to. Reds count one by one, and so does a free
            // ball next to them. A free ball and a colour on together count once.
            if (report.Pocketed.Count == 0) return 0;
            return state.BallOn == BallOn.Red ? report.Pocketed.Count : ValueOfBallOn(played);
        }

        private int PenaltyFor(ShotReport report, int played)
        {
            int penalty = Mathf.Max(MinPenalty, ValueOfBallOn(played));
            if (!IsLegalFirstContact(played)) penalty = Mathf.Max(penalty, SnookerSet.ValueOf(played));
            foreach (int id in report.Pocketed)
            {
                if (!MayDrop(id, played)) penalty = Mathf.Max(penalty, SnookerSet.ValueOf(id));
            }
            foreach (int id in report.OffTable) penalty = Mathf.Max(penalty, SnookerSet.ValueOf(id));
            return penalty;
        }

        private int ValueOfBallOn(int played)
        {
            switch (state.BallOn)
            {
                case BallOn.Red: return 1;
                case BallOn.AnyColour: return SnookerSet.IsColour(played) ? SnookerSet.ValueOf(played) : NoColourNominatedPenalty;
                default: return SnookerSet.ValueOf(ColourOf(state.BallOn));
            }
        }

        /// <summary>WPBSA 3.12b: a free ball that scored nothing must not hide the balls on, unless just two balls are left.</summary>
        private bool HidesBehindFreeBall(ShotReport report, int played)
        {
            bool playedFreeBall = state.FreeBall && !IsBallOn(played);
            if (!playedFreeBall || report.Pocketed.Count > 0 || report.RestPositions == null) return false;
            if (state.LowestBall() >= SnookerSet.Pink) return false;

            var layout = new SnookerLayout(report.RestPositions, state.PocketedMask);
            return layout.IsSnookered(IsBallOn) && !layout.IsSnookered(IsBallOn, played);
        }

        // --- Moving on ---

        private bool StaysDown(int colour)
        {
            return state.BallOn != BallOn.AnyColour && IsBallOn(colour);
        }

        private void StartNextShot(ShotReport report, List<int> returning, ref TurnResult result)
        {
            bool foul = result.Foul != Foul.None;
            bool pottedRed = result.Points > 0 && state.BallOn == BallOn.Red;
            bool cueBallIsGone = FoulJudge.HasLeftTable(report, BallSet.Cue);

            result.TurnContinues = result.Points > 0;
            state.StartNextTurn(result.TurnContinues, cueBallIsGone ? BallInHand.InTheD : BallInHand.None);
            returning.Sort((a, b) => b.CompareTo(a)); // the most valuable colour first; JudgePosition may refine this
            state.Respot(ref result, returning.ToArray());

            int lowest = state.LowestBall();
            bool redsLeft = SnookerSet.IsRed(lowest);
            state.BallOn = pottedRed ? BallOn.AnyColour : redsLeft ? BallOn.Red : BallOnFor(lowest);
            state.Phase = pottedRed || redsLeft ? MatchPhase.Reds : MatchPhase.Colours;

            if (foul) state.Choices = new[] { TurnChoice.PlayOn, TurnChoice.OffenderPlaysAgain };
            JudgePosition(report, ref result);
        }

        /// <summary>Comes last, because the colours have to be back and the next ball on has to be known.</summary>
        private void JudgePosition(ShotReport report, ref TurnResult result)
        {
            state.FreeBall = false;
            state.TouchingBall = RackState.NoBall;
            if (report.RestPositions == null) return;

            // Returning colours are off the table until the layout has put them back.
            int offTheTable = state.PocketedMask | RackState.BitsOf(report.Pocketed) | RackState.BitsOf(report.OffTable);
            var layout = new SnookerLayout(report.RestPositions, offTheTable);
            result.Respots = layout.Respot(result.Respots);

            state.FreeBall = result.Foul != Foul.None && layout.IsSnookered(IsBallOn);
            state.TouchingBall = layout.FindTouchingBall(IsBallOn);
        }

        private void FinishFrame(ref TurnResult result)
        {
            if (state.Player0Points != state.Player1Points)
            {
                int winner = state.Player0Points > state.Player1Points ? 0 : 1;
                state.EndRack(ref result, winner, RackEnd.MorePoints);
                return;
            }

            state.Respot(ref result, SnookerSet.Black);
            state.CurrentPlayer = RackState.Opponent(breakingPlayer);
            state.BallInHand = BallInHand.InTheD;
            state.BreakPoints = 0;
            state.TouchingBall = RackState.NoBall;
        }

        private void AddPoints(int player, int points)
        {
            if (player == 0) state.Player0Points += points;
            else state.Player1Points += points;
        }

        // --- Ball on ---

        private bool IsBallOn(int ballId)
        {
            switch (state.BallOn)
            {
                case BallOn.None: return false;
                case BallOn.Red: return SnookerSet.IsRed(ballId);
                case BallOn.AnyColour: return SnookerSet.IsColour(ballId);
                default: return ballId == ColourOf(state.BallOn);
            }
        }

        // BallOn lists the colours in the same order as SnookerSet.
        private static int ColourOf(BallOn on)
        {
            return SnookerSet.Yellow + (on - BallOn.Yellow);
        }

        private static BallOn BallOnFor(int colour)
        {
            return BallOn.Yellow + (colour - SnookerSet.Yellow);
        }
    }
}
