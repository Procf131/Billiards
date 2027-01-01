using System.IO;
using Billiards.Core;
using Billiards.Game;
using Billiards.Progress;
using UnityEngine;

namespace Billiards.Presentation
{
    /// <summary>
    /// Follows the match and writes the results into the records. They are saved after every rack, so a crash
    /// or a power cut costs one rack at most. Also counts the matches of this evening.
    /// </summary>
    public sealed class RecordKeeper : MonoBehaviour
    {
        private const string FileName = "records.json";
        private const int ComputerEntry = 2;

        [SerializeField] private GameController game;

        // First index: 0 = against a person, 1 = against the computer.
        private readonly int[,] matchesTonight = new int[2, 2];
        private int pottedThisShot;
        private int run;
        private int shooterEntry;

        public PlayerRecords Records { get; private set; }

        private static string FilePath => Path.Combine(Application.persistentDataPath, FileName);

        private void Awake()
        {
            Records = Load();
        }

        private void OnEnable()
        {
            game.CueStruck += OnCueStruck;
            game.SimulationEvent += OnSimulationEvent;
            game.TurnResolved += OnTurnResolved;
            game.TricksScored += OnTricksScored;
        }

        private void OnDisable()
        {
            game.CueStruck -= OnCueStruck;
            game.SimulationEvent -= OnSimulationEvent;
            game.TurnResolved -= OnTurnResolved;
            game.TricksScored -= OnTricksScored;
        }

        /// <summary>Matches won since the program started, against the current kind of opponent.</summary>
        public int MatchesTonight(int player)
        {
            return matchesTonight[OpponentKind, player];
        }

        public void DeleteAll()
        {
            Records.Reset();
            Save();
        }

        // Challenges are played alone and have records of their own, and the sandbox counts nothing.
        private bool IsCounted => game.Settings.Mode != GameMode.Challenge && game.Settings.Mode != GameMode.Sandbox && game.CountsForRecords;

        private int OpponentKind => game.Settings.ComputerPlaysPlayer2 ? 1 : 0;

        private void OnCueStruck(float power)
        {
            pottedThisShot = 0;
        }

        private void OnSimulationEvent(SimEvent simEvent)
        {
            bool isObjectBall = simEvent.Type == SimEventType.BallPocketed && simEvent.BallId != BallSet.Cue;
            if (isObjectBall) pottedThisShot++;
        }

        private void OnTurnResolved(TurnResult result)
        {
            if (!IsCounted) return;

            GameMode mode = game.Settings.Mode;
            bool foul = result.Foul != Foul.None;
            int potted = foul ? 0 : pottedThisShot;
            shooterEntry = EntryOf(result.Shooter);

            // A run is counted in balls, in snooker in points.
            run += mode == GameMode.Snooker ? result.Points : potted;
            Records.AddShot(shooterEntry, mode, potted, foul, run, 0);
            if (!result.TurnContinues) run = 0;
            if (result.Winner >= 0) EndRack(result.Winner, mode);
        }

        // Comes after the verdict. Everything else about this shot is already counted.
        private void OnTricksScored(int points, System.Collections.Generic.IReadOnlyList<TrickAward> awards)
        {
            if (IsCounted) Records.AddShot(shooterEntry, game.Settings.Mode, 0, false, 0, points);
        }

        private void EndRack(int winner, GameMode mode)
        {
            run = 0;
            Records.AddRack(EntryOf(winner), mode);
            if (game.RacksWon(winner) >= game.Settings.RaceTo)
            {
                Records.AddMatch(EntryOf(winner), EntryOf(1 - winner), mode);
                matchesTonight[OpponentKind, winner]++;
            }
            Save();
        }

        private int EntryOf(int player)
        {
            if (player == 1 && game.Settings.ComputerPlaysPlayer2) return ComputerEntry;
            return game.RemotePlayer == 0 ? 1 - player : player; // online, the first entry is always the person here
        }

        private static PlayerRecords Load()
        {
            return File.Exists(FilePath) ? PlayerRecords.FromJson(File.ReadAllText(FilePath)) : new PlayerRecords();
        }

        private void Save()
        {
            File.WriteAllText(FilePath, Records.ToJson());
        }
    }
}
