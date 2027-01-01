using Billiards.Core;
using Billiards.Rules;
using UnityEngine;
using static Billiards.Tests.Rules.Shots;

namespace Billiards.Tests.Rules
{
    /// <summary>Snooker frames that are already at an interesting point, reached through normal play only.</summary>
    internal static class SnookerFrames
    {
        public const int Yellow = SnookerSet.Yellow;
        public const int Green = SnookerSet.Green;
        public const int Brown = SnookerSet.Brown;
        public const int Blue = SnookerSet.Blue;
        public const int Pink = SnookerSet.Pink;
        public const int Black = SnookerSet.Black;

        /// <summary>Player 0 has potted red 1 and is on a colour.</summary>
        public static SnookerRules AfterARed()
        {
            var rules = new SnookerRules(0);
            rules.Resolve(Pot(1));
            return rules;
        }

        /// <summary>Red 15 is the only one left. Player 0 is on it, 0 : 4.</summary>
        public static SnookerRules OnTheLastRed()
        {
            var rules = new SnookerRules(0);
            rules.Resolve(Hit(Yellow).AndDrop(1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14));
            rules.Choose(TurnChoice.OffenderPlaysAgain);
            return rules;
        }

        /// <summary>All reds are gone and player 0 is on this colour, having potted the ones before it.</summary>
        public static SnookerRules OnColour(int colour)
        {
            SnookerRules rules = OnTheLastRed();
            rules.Resolve(Hit(Yellow).AndDrop(15));
            rules.Choose(TurnChoice.OffenderPlaysAgain);
            for (int id = Yellow; id < colour; id++) rules.Resolve(Pot(id));
            return rules;
        }

        /// <summary>Only the black is left. The player who did not break off is at the table and 11 : 18 behind.</summary>
        public static SnookerRules OnTheBlackSevenBehind(int breakingPlayer = 0)
        {
            var rules = new SnookerRules(breakingPlayer);
            rules.Resolve(Hit(1));
            rules.Resolve(Hit(1).AndDrop(1, 2, 3, 4, 5));
            rules.Resolve(Hit(Yellow));
            rules.Resolve(Hit(Yellow).AndDrop(6, 7, 8, 9, 10, 11, 12, 13, 14, 15));
            rules.Choose(TurnChoice.PlayOn);
            rules.Resolve(Pot(Yellow));
            rules.Resolve(Hit(Green));
            for (int id = Green; id <= Pink; id++) rules.Resolve(Pot(id));
            rules.Resolve(Hit(Black));
            return rules;
        }

        /// <summary>Says where the balls lie after the shot. Balls that are not mentioned are where they started.</summary>
        public static ShotReport Leaving(this ShotReport shot, params (int ball, float x, float y)[] moved)
        {
            shot.RestPositions = RackBuilder.Build(GameMode.Snooker, 1);
            foreach ((int ball, float x, float y) in moved) shot.RestPositions[ball] = new Vector2(x, y);
            return shot;
        }
    }
}
