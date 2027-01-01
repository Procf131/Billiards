using System.Collections.Generic;
using Billiards.Core;
using Billiards.Progress;
using NUnit.Framework;

namespace Billiards.Tests.Progress
{
    public class PlayerRecordsTests
    {
        private const int Player1 = 0;
        private const int Player2 = 1;
        private const int Computer = 2;

        private PlayerRecords records;

        [SetUp]
        public void StartEmpty()
        {
            records = new PlayerRecords();
        }

        [TestCase(Player1, "Player 1")]
        [TestCase(Player2, "Player 2")]
        [TestCase(Computer, "Computer")]
        public void EntriesAppearOnFirstUse(int entry, string name)
        {
            ModeRecord record = records.Of(entry, GameMode.Snooker);

            Assert.That(record.Mode, Is.EqualTo(GameMode.Snooker));
            Assert.That(record.MatchesPlayed, Is.EqualTo(0));
            Assert.That(records.Players[entry].Name, Is.EqualTo(name));
            Assert.That(records.Of(entry, GameMode.Snooker), Is.SameAs(record));
        }

        [Test]
        public void PlayersAndGamesAreCountedSeparately()
        {
            records.AddRack(Player1, GameMode.EightBall);

            Assert.That(records.Of(Player1, GameMode.EightBall).RacksWon, Is.EqualTo(1));
            Assert.That(records.Of(Player1, GameMode.NineBall).RacksWon, Is.EqualTo(0));
            Assert.That(records.Of(Player2, GameMode.EightBall).RacksWon, Is.EqualTo(0));
        }

        [Test]
        public void ShotsAddUpBallsAndFouls()
        {
            records.AddShot(Player1, GameMode.EightBall, 2, false, 2, 0);
            records.AddShot(Player1, GameMode.EightBall, 1, true, 0, 0);

            ModeRecord record = records.Of(Player1, GameMode.EightBall);
            Assert.That(record.BallsPotted, Is.EqualTo(3));
            Assert.That(record.Fouls, Is.EqualTo(1));
        }

        [Test]
        public void BestRunAndBestTrickKeepTheHighestValue()
        {
            records.AddShot(Player1, GameMode.Snooker, 1, false, 8, 120);
            records.AddShot(Player1, GameMode.Snooker, 1, false, 57, 40);
            records.AddShot(Player1, GameMode.Snooker, 0, false, 0, 0);

            ModeRecord record = records.Of(Player1, GameMode.Snooker);
            Assert.That(record.BestRun, Is.EqualTo(57));
            Assert.That(record.BestTrickPoints, Is.EqualTo(120));
        }

        [Test]
        public void MatchCountsForBothButOnlyOneWins()
        {
            records.AddMatch(Computer, Player1, GameMode.NineBall);

            Assert.That(records.Of(Computer, GameMode.NineBall).MatchesPlayed, Is.EqualTo(1));
            Assert.That(records.Of(Computer, GameMode.NineBall).MatchesWon, Is.EqualTo(1));
            Assert.That(records.Of(Player1, GameMode.NineBall).MatchesPlayed, Is.EqualTo(1));
            Assert.That(records.Of(Player1, GameMode.NineBall).MatchesWon, Is.EqualTo(0));
        }

        [Test]
        public void ResetClearsScoresAndKeepsNames()
        {
            records.AddRack(Player1, GameMode.EightBall);
            records.Players[Player1].Name = "Filip";

            records.Reset();

            Assert.That(records.Of(Player1, GameMode.EightBall).RacksWon, Is.EqualTo(0));
            Assert.That(records.Players[Player1].Name, Is.EqualTo("Filip"));
        }

        [Test]
        public void MissingPartsAreFilledIn()
        {
            records.Players = null;
            Assert.That(records.Of(Player1, GameMode.EightBall), Is.Not.Null);

            records.Players = new List<PlayerRecord> { null, new PlayerRecord { Modes = null } };
            Assert.That(records.Of(Player1, GameMode.EightBall), Is.Not.Null);
            Assert.That(records.Of(Player2, GameMode.EightBall), Is.Not.Null);
        }
    }
}
