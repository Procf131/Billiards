using Billiards.Core;
using Billiards.Progress;
using UnityEngine;

namespace Billiards.Game
{
    public enum DecisionKind
    {
        StartMatch,
        NextRack,
        PlaceCueBall,
        LiftCueBall,
        BuyPerk,
        RefundPerk,
        Shoot,
        FinishShot,
        Choose,

        /// <summary>A guest wants the next rack or match. Only the host can deal it.</summary>
        AskToContinue,

        /// <summary>Other house rules from now on. Only the host can decide that.</summary>
        ChangeRules
    }

    /// <summary>
    /// Something a player or chance decided. Everything else in a match follows from these, so two games that
    /// carry out the same decisions in the same order show the same match. Only the fields of the kind are used.
    /// </summary>
    public sealed class Decision
    {
        public DecisionKind Kind;

        /// <summary>StartMatch and ChangeRules.</summary>
        public MatchSettings Settings;
        public int FirstBreaker;

        /// <summary>Everything that racks balls: StartMatch, NextRack, Choose.</summary>
        public int Seed;

        /// <summary>PlaceCueBall.</summary>
        public Vector2 Position;

        /// <summary>BuyPerk and RefundPerk, for the current player.</summary>
        public Perk Perk;

        /// <summary>Shoot.</summary>
        public PlayedShot Shot;

        /// <summary>FinishShot.</summary>
        public ShotOutcome Outcome;

        /// <summary>Choose.</summary>
        public TurnChoice Choice;
    }
}
