using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Billiards.AI;
using Billiards.Core;
using NUnit.Framework;

namespace Billiards.Tests.AI
{
    public class TrickSpotterTests
    {
        private const int Layouts = 8;

        [TestCase(GameMode.EightBall, 8)]
        [TestCase(GameMode.NineBall, 5)]
        [TestCase(GameMode.Snooker, 6)]
        public void MostTablesHaveATrickAndEveryTrickWorks(GameMode mode, int minTablesWithTrick)
        {
            var random = new System.Random(5);
            int tablesWithTrick = 0;
            var kinds = new List<TrickKind>();
            for (int i = 0; i < Layouts; i++)
            {
                TestTable table = RandomTable(mode, random);
                IReadOnlyList<TrickShot> tricks = Spot(table);
                if (tricks.Count > 0) tablesWithTrick++;
                kinds.AddRange(tricks.Select(trick => trick.Kind));
                foreach (TrickShot trick in tricks) AssertWorks(table, trick, $"{mode}, layout {i}: {trick.Name}");
            }
            Console.WriteLine($"[{mode} tricks] on {tablesWithTrick} of {Layouts} tables, {kinds.Count} in all: "
                + string.Join(", ", kinds.GroupBy(kind => kind).Select(group => group.Count() + " " + group.Key)));
            Assert.GreaterOrEqual(tablesWithTrick, minTablesWithTrick);
        }

        [Test]
        public void CurvesAroundOrJumpsOverABlocker()
        {
            // A normal cut into the corner pocket, if the 9 didn't cover half of the way to the 2.
            TestTable table = TestTable.OnSolids().With(0, -0.028f, 0.201f).With(9, 0.267f, 0.267f).With(2, 0.62f, 0.28f);

            TrickKind best = Spot(table)[0].Kind;

            Assert.IsTrue(best == TrickKind.Swerve || best == TrickKind.Jump, "found " + best);
        }

        [Test]
        public void JumpsOverABallRightInTheMiddle()
        {
            TestTable table = TestTable.OnSolids().With(0, -0.227f, 0.184f).With(9, 0.072f, 0.21f).With(2, 0.62f, 0.28f);

            TrickShot best = Spot(table)[0];

            Assert.AreEqual(TrickKind.Jump, best.Kind);
            AssertWorks(table, best, "jump");
        }

        [Test]
        public void FindsNothingWhenTheCueBallIsBoxedIn()
        {
            TestTable table = TestTable.OnSolids().With(0, 0f, 0f).With(2, 0.5f, 0f);
            for (int i = 0; i < 7; i++)
            {
                double angle = i * 2.0 * Math.PI / 7.0;
                table.With(9 + i, 0.07f * (float)Math.Cos(angle), 0.07f * (float)Math.Sin(angle));
            }

            Assert.IsEmpty(Spot(table).Where(trick => trick.Kind != TrickKind.Jump));
        }

        private static void AssertWorks(TestTable table, TrickShot trick, string where)
        {
            Assert.GreaterOrEqual(trick.PowerTolerance, TrickSpotter.MinPowerTolerance, where);
            Assert.GreaterOrEqual(trick.AimTolerance, TrickSpotter.MinAimTolerance, where);
            Assert.That(trick.Stars, Is.InRange(1, 3), where);
            Assert.Greater(trick.Points, 0, where);

            TurnResult result = table.Copy().Play(trick.Shot);
            Assert.IsTrue(result.TurnContinues || result.Winner == result.Shooter, where);
        }

        private static TestTable RandomTable(GameMode mode, System.Random random)
        {
            TestTable table;
            switch (mode)
            {
                case GameMode.EightBall: table = TestTable.OnSolids(2, 3, 9, 10, 11); break;
                case GameMode.NineBall: table = TestTable.NineBallWithout(1, 2, 3); break;
                default: table = TestTable.NewSnookerAfterBreak(); break;
            }
            table.Scatter(random);
            return table;
        }

        private static IReadOnlyList<TrickShot> Spot(TestTable table)
        {
            var spotter = new TrickSpotter(table.LookAt());
            IEnumerator search = spotter.Search();
            while (search.MoveNext()) { }
            return spotter.Found;
        }
    }
}
