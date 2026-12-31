using System;
using System.Collections.Generic;
using Billiards.Core;

namespace Billiards.Progress
{
    /// <summary>What one player has done in one kind of game since the last reset.</summary>
    [Serializable]
    public sealed class ModeRecord
    {
        public GameMode Mode;
        public int MatchesPlayed;
        public int MatchesWon;
        public int RacksWon;
        public int BallsPotted;
        public int Fouls;

        /// <summary>Most balls potted in one visit. In snooker the highest break in points.</summary>
        public int BestRun;
        public int BestTrickPoints;
    }

    [Serializable]
    public sealed class PlayerRecord
    {
        public string Name;
        public List<ModeRecord> Modes = new List<ModeRecord>();
    }

    /// <summary>Scores that survive the end of a match and of the program. Plain data, the caller stores the JSON.</summary>
    [Serializable]
    public sealed class PlayerRecords
    {
        /// <summary>Entry 0 is player 1, 1 is player 2, 2 is the computer.</summary>
        public List<PlayerRecord> Players = new List<PlayerRecord>();

        public static PlayerRecords FromJson(string json) { return new PlayerRecords(); }
        public string ToJson() { return ""; }

        /// <summary>Never null; creates the entry on first use.</summary>
        public ModeRecord Of(int entry, GameMode mode) { return new ModeRecord { Mode = mode }; }

        public void AddShot(int entry, GameMode mode, int ballsPotted, bool foul, int runSoFar, int trickPoints) { }
        public void AddRack(int winner, GameMode mode) { }
        public void AddMatch(int winner, int loser, GameMode mode) { }
        public void Reset() { }
    }
}
