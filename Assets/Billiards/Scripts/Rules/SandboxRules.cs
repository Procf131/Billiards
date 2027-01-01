using System;
using Billiards.Core;

namespace Billiards.Rules
{
    /// <summary>Free play: one player, no fouls, no turns and no end. The white may be moved before every shot.</summary>
    public sealed class SandboxRules : IPoolRules
    {
        private const int Player = 0;

        private MatchSnapshot state;

        public SandboxRules()
        {
            state = RackState.NewRack(GameMode.Sandbox, Player, BallInHand.Anywhere, 0);
            state.Phase = MatchPhase.OpenTable;
        }

        public MatchSnapshot Snapshot => state;

        public bool IsLegalFirstContact(int ballId)
        {
            return ballId > BallSet.Cue;
        }

        public TurnResult Resolve(ShotReport report)
        {
            TurnResult result = state.NewResult();
            result.TurnContinues = true;
            return result;
        }

        /// <summary>The sandbox never offers a choice, so this always throws.</summary>
        public bool Choose(TurnChoice choice)
        {
            throw new InvalidOperationException(choice + " is not on offer.");
        }

        public IPoolRules Clone()
        {
            return new SandboxRules();
        }
    }
}
