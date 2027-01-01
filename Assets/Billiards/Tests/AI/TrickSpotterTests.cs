using System;
using System.Collections;
using Billiards.AI;
using Billiards.Core;
using NUnit.Framework;

namespace Billiards.Tests.AI
{
    public class TrickSpotterTests
    {
        [Test]
        public void FoundTrickWorksWhenPlayedExactly()
        {
            var random = new System.Random(5);
            int found = 0;
            for (int i = 0; i < 15; i++)
            {
                TestTable table = TestTable.OpenEightBall();
                table.Scatter(random);
                TrickShot? trick = SpotBest(table);
                if (trick == null) continue;

                found++;
                TurnResult result = table.Play(trick.Value.Shot);
                Assert.IsTrue(result.TurnContinues, $"layout {i}: {trick.Value.Name}");
                Assert.GreaterOrEqual(trick.Value.PowerTolerance, TrickSpotter.MinPowerTolerance);
            }
            Assert.Greater(found, 7);
        }

        [Test]
        public void MostTricksSurviveASmallAimError()
        {
            // What a careful person manages with the mouse and the suggested line in front of them.
            var person = new ComputerDifficulty { AimErrorDegrees = 0.2f, PowerErrorPercent = 5f };
            var random = new System.Random(6);
            int played = 0;
            int made = 0;
            for (int i = 0; i < 30; i++)
            {
                TestTable table = TestTable.OpenEightBall();
                table.Scatter(random);
                TrickShot? trick = SpotBest(table);
                if (trick == null) continue;

                played++;
                if (table.Play(person.AddError(trick.Value.Shot, random)).TurnContinues) made++;
            }
            Console.WriteLine($"[tricks] {made} of {played} made with 0.2 degrees of error");
            Assert.Greater(made, played * 0.7f);
        }

        [Test]
        public void SwervesAroundABlocker()
        {
            // The 2 is straight in for the corner pocket, but the 9 covers half of the way to it.
            TestTable table = TestTable.OnSolids().With(0, 0.09f, 0f).With(9, 0.336f, 0.175f).With(2, 0.62f, 0.28f);

            TrickShot? trick = SpotBest(table);

            Assert.AreEqual(TrickKind.Swerve, trick?.Kind);
            Assert.IsTrue(table.Play(trick.Value.Shot).TurnContinues);
        }

        [Test]
        public void FindsNothingWhenEveryPocketIsOutOfReach()
        {
            // The cue ball is boxed in by seven balls of the other player.
            TestTable table = TestTable.OnSolids().With(0, 0f, 0f);
            for (int i = 0; i < 7; i++)
            {
                double angle = i * 2.0 * Math.PI / 7.0;
                table.With(9 + i, 0.07f * (float)Math.Cos(angle), 0.07f * (float)Math.Sin(angle));
            }
            table.With(2, 0.5f, 0f);

            Assert.IsNull(SpotBest(table));
        }

        private static TrickShot? SpotBest(TestTable table)
        {
            var spotter = new TrickSpotter(table.LookAt());
            IEnumerator search = spotter.Search();
            while (search.MoveNext()) { }
            return spotter.Found.Count > 0 ? spotter.Found[0] : (TrickShot?)null;
        }
    }
}
