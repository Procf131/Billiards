using System;
using System.Collections.Generic;
using Billiards.Core;
using UnityEngine;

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

        /// <summary>Most trick points for a single shot.</summary>
        public int BestTrickPoints;
    }

    [Serializable]
    public sealed class PlayerRecord
    {
        public string Name;
        public List<ModeRecord> Modes = new List<ModeRecord>();
    }

    /// <summary>
    /// Scores that survive the end of a match and of the program. Plain data, the caller stores the JSON.
    /// The JSON holds the public fields and their names, so renaming one loses what players have saved.
    /// </summary>
    [Serializable]
    public sealed class PlayerRecords
    {
        private static readonly string[] DefaultNames = { "Player 1", "Player 2", "Computer" };

        /// <summary>Entry 0 is player 1, 1 is player 2, 2 is the computer.</summary>
        public List<PlayerRecord> Players = new List<PlayerRecord>();

        /// <summary>Never throws: missing or damaged text gives empty records.</summary>
        public static PlayerRecords FromJson(string json)
        {
            PlayerRecords records = null;
            try
            {
                records = JsonUtility.FromJson<PlayerRecords>(json); // null for empty text
            }
            catch (ArgumentException)
            {
                // Damaged text. Losing the scores is bad, not being able to start the game is worse.
            }

            if (records == null) records = new PlayerRecords();
            records.FillGaps();
            return records;
        }

        public string ToJson()
        {
            return JsonUtility.ToJson(this);
        }

        /// <summary>Never null; creates the entry on first use.</summary>
        public ModeRecord Of(int entry, GameMode mode)
        {
            FillGaps();
            List<ModeRecord> modes = Players[entry].Modes;
            ModeRecord record = modes.Find(candidate => candidate.Mode == mode);
            if (record == null)
            {
                record = new ModeRecord { Mode = mode };
                modes.Add(record);
            }
            return record;
        }

        /// <param name="runSoFar">Balls potted in this visit up to now; in snooker the points of the break.</param>
        /// <param name="trickPoints">Trick points of this shot, 0 when the match is played without them.</param>
        public void AddShot(int entry, GameMode mode, int ballsPotted, bool foul, int runSoFar, int trickPoints)
        {
            ModeRecord record = Of(entry, mode);
            record.BallsPotted += ballsPotted;
            if (foul) record.Fouls++;
            record.BestRun = Mathf.Max(record.BestRun, runSoFar);
            record.BestTrickPoints = Mathf.Max(record.BestTrickPoints, trickPoints);
        }

        public void AddRack(int winner, GameMode mode)
        {
            Of(winner, mode).RacksWon++;
        }

        public void AddMatch(int winner, int loser, GameMode mode)
        {
            Of(winner, mode).MatchesPlayed++;
            Of(winner, mode).MatchesWon++;
            Of(loser, mode).MatchesPlayed++;
        }

        /// <summary>Clears the scores and keeps the names.</summary>
        public void Reset()
        {
            foreach (PlayerRecord player in Players) player.Modes.Clear();
        }

        // Saved text can come from an older version or have been edited, so anything may be missing.
        private void FillGaps()
        {
            if (Players == null) Players = new List<PlayerRecord>();
            while (Players.Count < DefaultNames.Length) Players.Add(new PlayerRecord());

            for (int i = 0; i < DefaultNames.Length; i++)
            {
                if (Players[i] == null) Players[i] = new PlayerRecord();
                if (string.IsNullOrEmpty(Players[i].Name)) Players[i].Name = DefaultNames[i];
                if (Players[i].Modes == null) Players[i].Modes = new List<ModeRecord>();
                Players[i].Modes.RemoveAll(record => record == null);
            }
        }
    }
}
