using Billiards.Progress;
using NUnit.Framework;

namespace Billiards.Tests.Progress
{
    public class ChallengeRecordsTests
    {
        private ChallengeRecords records;

        [SetUp]
        public void StartEmpty()
        {
            records = new ChallengeRecords();
        }

        [Test]
        public void OnlyTheFirstLevelIsOpenAtTheStart()
        {
            Assert.That(records.IsUnlocked(0), Is.True);
            Assert.That(records.IsUnlocked(1), Is.False);
            Assert.That(records.StarsOf(5), Is.EqualTo(0));
        }

        [Test]
        public void SolvingALevelOpensTheNextOneOnly()
        {
            records.Add(0, 1);

            Assert.That(records.IsSolved(0), Is.True);
            Assert.That(records.IsUnlocked(1), Is.True);
            Assert.That(records.IsUnlocked(2), Is.False);
        }

        [Test]
        public void FailedAttemptChangesNothing()
        {
            Assert.That(records.Add(0, 0), Is.False);

            Assert.That(records.IsUnlocked(1), Is.False);
            Assert.That(records.Stars, Is.Empty);
        }

        [Test]
        public void OnlyABetterResultCounts()
        {
            Assert.That(records.Add(0, 2), Is.True);
            Assert.That(records.Add(0, 1), Is.False);
            Assert.That(records.Add(0, 2), Is.False);
            Assert.That(records.Add(0, 3), Is.True);

            Assert.That(records.StarsOf(0), Is.EqualTo(3));
        }

        [Test]
        public void TotalCountsEveryLevelOnce()
        {
            records.Add(0, 3);
            records.Add(2, 2);

            Assert.That(records.TotalStars, Is.EqualTo(5));
            Assert.That(records.StarsOf(1), Is.EqualTo(0), "the gap is filled");
        }

        [Test]
        public void ResetLocksEverythingAgain()
        {
            records.Add(0, 3);

            records.Reset();

            Assert.That(records.TotalStars, Is.EqualTo(0));
            Assert.That(records.IsUnlocked(1), Is.False);
        }
    }
}
