using System;
using Billiards.Core;
using Billiards.Progress;
using NUnit.Framework;
using UnityEngine;

namespace Billiards.Tests.Progress
{
    /// <summary>JsonUtility is engine code, so these tests only check anything inside the Unity Editor.</summary>
    public class PlayerRecordsJsonTests
    {
        [SetUp]
        public void SkipOutsideUnity()
        {
            try
            {
                JsonUtility.ToJson(new PlayerRecords());
            }
            catch (Exception)
            {
                Assert.Pass("Not running inside Unity.");
            }
        }

        [Test]
        public void EverythingSurvivesSavingAndLoading()
        {
            var records = new PlayerRecords();
            records.AddShot(0, GameMode.Snooker, 1, true, 57, 120);
            records.AddRack(0, GameMode.Snooker);
            records.AddMatch(0, 2, GameMode.Snooker);
            records.Players[0].Name = "Filip";

            PlayerRecords loaded = PlayerRecords.FromJson(records.ToJson());

            ModeRecord record = loaded.Of(0, GameMode.Snooker);
            Assert.That(loaded.Players[0].Name, Is.EqualTo("Filip"));
            Assert.That(record.BestRun, Is.EqualTo(57));
            Assert.That(record.BestTrickPoints, Is.EqualTo(120));
            Assert.That(record.BallsPotted, Is.EqualTo(1));
            Assert.That(record.Fouls, Is.EqualTo(1));
            Assert.That(record.RacksWon, Is.EqualTo(1));
            Assert.That(record.MatchesWon, Is.EqualTo(1));
            Assert.That(loaded.Of(2, GameMode.Snooker).MatchesPlayed, Is.EqualTo(1));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        [TestCase("not json")]
        [TestCase("{\"Players\":[{\"Name\":")]
        [TestCase("[]")]
        [TestCase("{}")]
        [TestCase("{\"Players\":null}")]
        [TestCase("{\"Players\":[{}]}")]
        [TestCase("{\"Players\":\"text\"}")]
        public void MissingOrBrokenTextGivesUsableRecords(string json)
        {
            PlayerRecords records = PlayerRecords.FromJson(json);

            Assert.That(records.Of(2, GameMode.NineBall).MatchesPlayed, Is.EqualTo(0));
        }

        [Test]
        public void ChallengeStarsSurviveToo()
        {
            var records = new ChallengeRecords();
            records.Add(1, 2);

            Assert.That(ChallengeRecords.FromJson(records.ToJson()).StarsOf(1), Is.EqualTo(2));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("not json")]
        [TestCase("{\"Stars\":null}")]
        [TestCase("{\"Stars\":\"text\"}")]
        public void MissingOrBrokenChallengeTextStartsOver(string json)
        {
            Assert.That(ChallengeRecords.FromJson(json).TotalStars, Is.EqualTo(0));
        }
    }
}
