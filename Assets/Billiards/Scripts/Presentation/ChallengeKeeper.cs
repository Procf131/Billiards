using System.IO;
using Billiards.Core;
using Billiards.Game;
using Billiards.Progress;
using UnityEngine;

namespace Billiards.Presentation
{
    /// <summary>Remembers the best stars of every challenge, in a file of its own.</summary>
    public sealed class ChallengeKeeper : MonoBehaviour
    {
        private const string FileName = "challenges.json";

        [SerializeField] private GameController game;

        public ChallengeRecords Records { get; private set; }

        /// <summary>The attempt that just ended brought more stars than ever before.</summary>
        public bool IsNewBest { get; private set; }

        private static string FilePath => Path.Combine(Application.persistentDataPath, FileName);

        private void Awake()
        {
            Records = File.Exists(FilePath)
                ? ChallengeRecords.FromJson(File.ReadAllText(FilePath))
                : new ChallengeRecords();
        }

        private void OnEnable()
        {
            game.TurnResolved += OnTurnResolved;
        }

        private void OnDisable()
        {
            game.TurnResolved -= OnTurnResolved;
        }

        private void OnTurnResolved(TurnResult result)
        {
            MatchSnapshot match = game.Match;
            if (match.Mode != GameMode.Challenge || match.Phase != MatchPhase.RackOver) return;

            int stars = match.End == RackEnd.ChallengeSolved ? match.Stars : 0;
            IsNewBest = Records.Add(game.Settings.Level, stars);
            if (IsNewBest) File.WriteAllText(FilePath, Records.ToJson());
        }
    }
}
