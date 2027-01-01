using System;
using System.Collections;
using System.Threading;
using Billiards.AI;
using NUnit.Framework;

namespace Billiards.Tests.AI
{
    public class BackgroundWorkTests
    {
        [Test]
        public void ThinkingInTheBackgroundGivesTheSameShot()
        {
            TestTable table = TestTable.OpenEightBall();
            table.Scatter(new System.Random(8));
            ShotCandidate expected = table.Plan(ComputerDifficulty.Default);

            ShotPlanner planner = table.NewPlanner(ComputerDifficulty.Default);
            WaitFor(new BackgroundWork(planner.Think()));

            Assert.AreEqual(expected, planner.Best);
        }

        [Test]
        public void EndlessWorkCanBeStopped()
        {
            var work = new BackgroundWork(Endless());
            Assert.IsFalse(work.IsDone);

            work.Stop();

            WaitFor(work);
            Assert.IsNull(work.Error);
        }

        [Test]
        public void ErrorsAreReported()
        {
            var work = new BackgroundWork(Broken());
            WaitFor(work);

            Assert.IsInstanceOf<InvalidOperationException>(work.Error);
        }

        private static void WaitFor(BackgroundWork work)
        {
            Assert.IsTrue(SpinWait.SpinUntil(() => work.IsDone, 10000), "Still running after 10 seconds.");
        }

        private static IEnumerator Endless()
        {
            while (true) yield return null;
        }

        private static IEnumerator Broken()
        {
            yield return null;
            throw new InvalidOperationException();
        }
    }
}
