using System;
using System.Collections.Generic;
using Billiards.Core;

namespace Billiards.Rules
{
    /// <summary>
    /// Bookkeeping on a MatchSnapshot that is identical in every game.
    /// The snapshot is a struct, so it is passed by ref; otherwise only a copy would change.
    /// </summary>
    internal static class RackState
    {
        public const int Nobody = -1;
        public const int NoBall = -1;

        public static int Opponent(int player)
        {
            return 1 - player;
        }

        public static MatchSnapshot NewRack(GameMode mode, int breakingPlayer, BallInHand ballInHand, int unusedBalls)
        {
            return new MatchSnapshot
            {
                Mode = mode,
                Phase = MatchPhase.Break,
                CurrentPlayer = breakingPlayer,
                BallInHand = ballInHand,
                PocketedMask = unusedBalls,
                TouchingBall = NoBall,
                Winner = Nobody
            };
        }

        public static TurnResult NewResult(this ref MatchSnapshot state)
        {
            return new TurnResult
            {
                Shooter = state.CurrentPlayer,
                WasBreak = state.Phase == MatchPhase.Break,
                Respots = Array.Empty<int>(),
                Winner = Nobody
            };
        }

        public static void ThrowIfNotReadyForShot(this ref MatchSnapshot state)
        {
            if (state.Phase == MatchPhase.RackOver) throw new InvalidOperationException("The rack is over.");
            if (state.HasChoices) throw new InvalidOperationException("The current player must choose first.");
        }

        /// <summary>Checks that the choice was really offered, then clears the offer.</summary>
        public static void AcceptChoice(this ref MatchSnapshot state, TurnChoice choice)
        {
            if (!state.HasChoices || Array.IndexOf(state.Choices, choice) < 0)
            {
                throw new InvalidOperationException(choice + " is not on offer.");
            }
            state.Choices = null;
        }

        /// <summary>Balls that dropped or flew off the table are gone, unless they are respotted afterwards.</summary>
        public static void TakeOffTable(this ref MatchSnapshot state, ShotReport report)
        {
            state.PocketedMask |= BitsOf(report.Pocketed) | BitsOf(report.OffTable);
            state.PocketedMask &= ~(1 << BallSet.Cue); // the cue ball always comes back
        }

        public static int BitsOf(List<int> ballIds)
        {
            int bits = 0;
            foreach (int id in ballIds) bits |= 1 << id;
            return bits;
        }

        public static void Respot(this ref MatchSnapshot state, ref TurnResult result, params int[] ballIds)
        {
            foreach (int id in ballIds) state.PocketedMask &= ~(1 << id);
            result.Respots = ballIds;
        }

        public static void StartNextTurn(this ref MatchSnapshot state, bool samePlayer, BallInHand ballInHand)
        {
            if (!samePlayer) state.CurrentPlayer = Opponent(state.CurrentPlayer);
            state.BallInHand = ballInHand;
        }

        public static void EndRack(this ref MatchSnapshot state, ref TurnResult result, int winner, RackEnd end)
        {
            result.Winner = winner;
            result.End = end;

            state.Winner = winner;
            state.End = end;
            state.Phase = MatchPhase.RackOver;
            state.BallInHand = BallInHand.None;
            state.PushOutAvailable = false;
        }

        /// <summary>Copying the struct alone would leave both copies pointing at the same Choices array.</summary>
        public static MatchSnapshot Copy(this ref MatchSnapshot state)
        {
            MatchSnapshot copy = state;
            if (state.Choices != null) copy.Choices = (TurnChoice[])state.Choices.Clone();
            return copy;
        }
    }
}
