using System.Collections.Generic;
using Billiards.Core;
using UnityEngine;

namespace Billiards.Rules
{
    /// <summary>
    /// One trick shot challenge: a layout, what has to drop, and how it is meant to be done. Plain data, filled in
    /// by <see cref="ChallengeCatalog"/>.
    /// </summary>
    public sealed class ChallengeLevel
    {
        public const int AnyPocket = -1;
        public const int MaxStars = 3;

        public string Name { get; set; }

        /// <summary>One friendly sentence about how to do it.</summary>
        public string Hint { get; set; }

        /// <summary>The intended way in words that continue "3 stars: in one shot". Empty if one shot is all it takes.</summary>
        public string Way { get; set; } = "";

        /// <summary>The player doesn't see what is in this level until it is unlocked.</summary>
        public bool IsSecret { get; set; }

        // --- Layout ---

        public TableSpec Spec { get; set; } = TableSpec.Pool;

        /// <summary>Position of every ball by id, the cue ball included.</summary>
        public Dictionary<int, Vector2> Balls { get; } = new Dictionary<int, Vector2>();

        /// <summary>Whether and where the player may move the cue ball before the first shot.</summary>
        public BallInHand CueBallInHand { get; set; } = BallInHand.None;

        // --- Goal ---

        /// <summary>Balls that have to drop.</summary>
        public int[] Targets { get; set; }

        /// <summary>Index in TableGeometry.Pockets that the targets have to go into, or AnyPocket.</summary>
        public int Pocket { get; set; } = AnyPocket;
        public int MaxShots { get; set; } = 3;

        // --- The intended way. All of it has to happen in one shot that pots a target. ---

        /// <summary>At least one of these has to be part of the shot. None means it doesn't matter.</summary>
        public Trick Tricks { get; set; } = Trick.None;

        /// <summary>How many targets have to drop together.</summary>
        public int BallsInOneShot { get; set; } = 1;

        /// <summary>Where the cue ball has to stop, if that matters. Worth drawing as a circle on the cloth.</summary>
        public Vector2? CueBallGoal { get; set; }
        public float CueBallGoalRadius { get; set; }

        /// <summary>How the stars are given, for the player.</summary>
        public string StarText => Way == ""
            ? "3 stars: in one shot. Every further shot costs a star."
            : $"3 stars: in one shot, {Way}. Every further shot costs a star, and so does doing it another way.";
    }
}
