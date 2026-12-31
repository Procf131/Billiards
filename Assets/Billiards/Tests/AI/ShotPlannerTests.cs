using Billiards.AI;
using Billiards.Core;
using NUnit.Framework;
using UnityEngine;

namespace Billiards.Tests.AI
{
    /// <summary>Single decisions on small, hand-made tables. Pocket 2 is the corner at +x, +y.</summary>
    public class ShotPlannerTests
    {
        private const int TopRightPocket = 2;

        [Test]
        public void StraightInShotIsFoundAndPotted_EightBall()
        {
            TestTable table = TestTable.OnSolids().With(0, 0.2f, 0f).With(2, 0.55f, 0.24f).With(8, -0.8f, 0f);

            ShotCandidate shot = table.Plan(TestTable.Perfect);

            Assert.AreEqual(2, shot.Call.BallId);
            Assert.IsTrue(table.Play(shot).TurnContinues);
        }

        [Test]
        public void StraightInShotIsFoundAndPotted_NineBall()
        {
            TestTable table = TestTable.NineBallWithout(1, 2, 3).With(0, 0.2f, 0f).With(4, 0.55f, 0.24f).With(9, -0.8f, 0f);

            ShotCandidate shot = table.Plan(TestTable.Perfect);

            Assert.AreEqual(4, shot.Call.BallId);
            Assert.IsTrue(table.Play(shot).TurnContinues);
        }

        [Test]
        public void BlockedPotIsNotChosen()
        {
            TestTable table = TestTable.OnSolids().With(0, 0.2f, 0f).With(2, 0.55f, 0.24f).With(9, 0.75f, 0.35f);

            ShotCandidate shot = table.Plan(TestTable.Perfect);

            Assert.IsFalse(shot.Call.BallId == 2 && shot.Call.PocketIndex == TopRightPocket);
            Assert.AreEqual(Foul.None, table.Play(shot).Foul);
        }

        [Test]
        public void PicksOwnGroupEvenWhenTheOtherIsEasier()
        {
            TestTable table = TestTable.OnSolids().With(0, 0.2f, 0f).With(9, 0.85f, 0.38f).With(2, -0.5f, 0.2f);

            Assert.AreEqual(2, table.Plan(TestTable.Perfect).Call.BallId);
        }

        [Test]
        public void LeavesTheEightAloneWhileOwnBallsRemain()
        {
            TestTable table = TestTable.OnSolids().With(0, 0.2f, 0f).With(8, 0.85f, 0.38f).With(2, -0.5f, 0.2f);

            ShotCandidate shot = table.Plan(TestTable.Perfect);

            Assert.AreEqual(2, shot.Call.BallId);
            Assert.AreEqual(-1, table.Play(shot).Winner);
        }

        [Test]
        public void PotsTheEightToWinOnceOwnBallsAreGone()
        {
            TestTable table = TestTable.OnSolids(2, 3, 4, 5, 6, 7).With(0, 0.2f, 0f).With(8, 0.55f, 0.24f).With(9, -0.85f, 0.38f);

            ShotCandidate shot = table.Plan(TestTable.Perfect);
            TurnResult result = table.Play(shot);

            Assert.AreEqual(8, shot.Call.BallId);
            Assert.AreEqual(result.Shooter, result.Winner);
        }

        [Test]
        public void HiddenBallIsReachedOffACushion()
        {
            // The 8 sits right in front of the cue ball, so no straight line leads to the 7.
            TestTable table = TestTable.NineBallWithout(1, 2, 3, 4, 5, 6).With(0, -0.5f, 0f).With(8, -0.4f, 0f)
                .With(7, 0.5f, 0f).With(9, 0.8f, -0.3f);

            ShotCandidate shot = table.Plan(TestTable.Perfect);

            Assert.IsTrue(shot.Call.Safety);
            Assert.AreEqual(Foul.None, table.Play(shot).Foul);
        }

        [Test]
        public void PushesOutWhenTheBreakLeavesNoShot()
        {
            TestTable table = TestTable.NineBallAfterBreak().With(0, -0.5f, 0f).With(8, -0.4f, 0f).With(1, 0.5f, 0f);

            ShotCandidate shot = table.Plan(TestTable.Perfect);

            Assert.IsTrue(shot.Call.PushOut);
            Assert.IsTrue(table.Play(shot).WasPushOut);
        }

        [Test]
        public void HardTableIsPassedBackAfterAPushOut()
        {
            TestTable table = AfterPushOut().With(0, -0.5f, 0f).With(8, -0.4f, 0f).With(1, 0.5f, 0f);

            Assert.AreEqual(TurnChoice.PassBack, ShotPlanner.Choose(table.Rules, table.Balls(), 0.4f));
        }

        [Test]
        public void EasyTableIsPlayedAfterAPushOut()
        {
            TestTable table = AfterPushOut().With(0, 0.2f, 0f).With(8, -0.8f, 0f).With(1, 0.55f, 0.24f);

            Assert.AreEqual(TurnChoice.PlayOn, ShotPlanner.Choose(table.Rules, table.Balls(), 0.4f));
        }

        [Test]
        public void CueBallIsPlacedBehindTheHeadStringAfterABreakScratch()
        {
            var random = new System.Random(1);
            for (int i = 0; i < 20; i++)
            {
                TestTable table = TestTable.EightBallAfterBreakScratch();
                table.Scatter(random);

                ShotCandidate shot = table.Plan(TestTable.Perfect);

                Assert.LessOrEqual(shot.CuePosition.x, Table.Spec.HeadStringX, "layout " + i);
                Assert.IsTrue(table.IsFree(shot.CuePosition), "layout " + i);
                Assert.AreEqual(Foul.None, table.Play(shot).Foul, "layout " + i);
            }
        }

        [Test]
        public void SameTableAndSeedGiveTheSameShot()
        {
            TestTable table = TestTable.OpenEightBall();
            table.Scatter(new System.Random(3));

            ShotCandidate first = PlanAndStroke(table, 7);
            ShotCandidate second = PlanAndStroke(table, 7);

            Assert.AreEqual(first, second);
        }

        [Test]
        public void ThinkingCanBeCutShortAtAnyMoment()
        {
            TestTable table = TestTable.OpenEightBall();
            table.Scatter(new System.Random(4));

            ShotCandidate shot = table.NewPlanner(TestTable.Perfect).Best;

            Assert.AreEqual(1f, shot.Direction.magnitude, 0.001f);
            Assert.Greater(shot.Power01, 0f);
        }

        private static ShotCandidate PlanAndStroke(TestTable table, int seed)
        {
            ComputerDifficulty difficulty = ComputerDifficulty.Default;
            return difficulty.AddError(table.Plan(difficulty), new System.Random(seed));
        }

        private static TestTable AfterPushOut()
        {
            TestTable table = TestTable.NineBallAfterBreak();
            ShotReport report = TestTable.CleanShot(1);
            report.Call.PushOut = true;
            table.Rules.Resolve(report);
            return table;
        }
    }
}
