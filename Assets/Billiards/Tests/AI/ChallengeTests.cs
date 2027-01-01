using System.Linq;
using Billiards.AI;
using Billiards.Core;
using Billiards.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Billiards.Tests.AI
{
    /// <summary>
    /// One known solution for every challenge, found by trying out tens of thousands of shots. If one of these
    /// fails, a change to physics, rules or layout has made that level harder or impossible.
    /// </summary>
    public class ChallengeTests
    {
        private const float AimError = 0.2f;
        private const float PowerError = 0.02f;

        // Level, aim in degrees, power, side spin, follow, cue raised by.
        [TestCase(1, 39.87f, 0.67f, 0f, 0f, 0f)]
        [TestCase(2, 42.13f, 0.46f, 0f, -0.3f, 0f)]
        [TestCase(3, 40.35f, 0.54f, 0f, -0.3f, 0f)]
        [TestCase(4, 38.57f, 0.46f, 0f, 0f, 0f)]
        [TestCase(5, 35f, 0.64f, 0f, 0f, 0f)]
        [TestCase(6, -100.73f, 0.7f, 0f, 0f, 0f)]
        [TestCase(7, 62.48f, 0.65f, 0f, -0.6f, 0f)]
        [TestCase(8, 36.85f, 0.58f, 0f, 0f, 0f)]
        [TestCase(9, -11.27f, 0.55f, 0f, -0.6f, 0f)]
        [TestCase(10, -0.07f, 0.54f, 0f, 0f, 0f)]
        [TestCase(11, 42.87f, 0.74f, 0f, 0f, 38f)]
        [TestCase(12, 36.27f, 0.73f, 0.9f, 0f, 18f)]
        [TestCase(13, 90f, 0.7f, 0f, 0f, 0f)]
        [TestCase(14, 89.84f, 0.77f, 0f, 0f, 0f)]
        [TestCase(15, 90f, 0.89f, 0f, 0f, 0f)]
        public void LevelGivesThreeStarsEvenWithASmallError(int level, float angle, float power, float side, float follow, float raisedBy)
        {
            foreach (float aimError in new[] { 0f, -AimError, AimError })
            {
                Assert.AreEqual(3, StarsFor(level, angle + aimError, power, new Vector2(side, follow), raisedBy), "aim off by " + aimError);
            }
            foreach (float powerError in new[] { -PowerError, PowerError })
            {
                Assert.AreEqual(3, StarsFor(level, angle, power + powerError, new Vector2(side, follow), raisedBy), "power off by " + powerError);
            }
        }

        [Test]
        public void EveryLevelHasASolutionHere()
        {
            var tested = typeof(ChallengeTests).GetMethod(nameof(LevelGivesThreeStarsEvenWithASmallError))
                .GetCustomAttributes(typeof(TestCaseAttribute), false).Cast<TestCaseAttribute>().Select(test => (int)test.Arguments[0]);

            CollectionAssert.AreEquivalent(Enumerable.Range(1, ChallengeCatalog.Levels.Count), tested);
        }

        private static int StarsFor(int number, float angle, float power, Vector2 tip, float raisedBy)
        {
            ChallengeLevel level = ChallengeCatalog.Levels[number - 1];
            var table = new TestTable(new ChallengeRules(level));
            foreach (int id in level.Balls.Keys) table.With(id, level.Balls[id].x, level.Balls[id].y);

            // The stance trims power and cue angle exactly as it does for a player.
            Situation situation = table.LookAt();
            ShotCandidate shot = new BridgeHand(situation.CopyTable(), situation).TakeStance(new ShotCandidate
            {
                CuePosition = level.Balls[BallSet.Cue],
                Direction = ShotGeometry.Rotate(Vector2.right, angle),
                Power01 = power,
                TipOffset = tip,
                RaisedBy = raisedBy,
                Call = ShotCall.None
            });
            table.Play(shot);
            return table.Rules.Snapshot.Stars;
        }
    }
}
