using System;
using Billiards.AI;
using Billiards.Core;
using NUnit.Framework;

namespace Billiards.Tests.AI
{
    /// <summary>Many random tables instead of a few hand-made ones. Seeded, so the numbers never flicker.</summary>
    public class PlannerStatisticsTests
    {
        private const int Layouts = 20;

        [TestCase(GameMode.EightBall, false)]
        [TestCase(GameMode.NineBall, false)]
        [TestCase(GameMode.EightBall, true)]
        [TestCase(GameMode.NineBall, true)]
        public void APerfectStrokeRarelyFoulsAndNearlyAlwaysPots(GameMode mode, bool realistic)
        {
            Tally tally = PlayLayouts(mode, TestTable.Perfect, realistic);

            Assert.LessOrEqual(tally.Fouls, Layouts / 10, tally.ToString());
            Assert.GreaterOrEqual(tally.Pots, tally.PotAttempts * 0.95f, tally.ToString());
        }

        [Test]
        public void DefaultDifficultyPotsOftenButMissesRegularly()
        {
            Tally tally = PlayLayouts(GameMode.EightBall, ComputerDifficulty.Default, false);

            Assert.Greater(tally.Pots, tally.PotAttempts * 0.5f, tally.ToString());
            Assert.Less(tally.Pots, tally.PotAttempts, tally.ToString());
        }

        private static Tally PlayLayouts(GameMode mode, ComputerDifficulty difficulty, bool realistic)
        {
            var random = new System.Random(21);
            var tally = new Tally();
            for (int i = 0; i < Layouts; i++)
            {
                TestTable table = RandomTable(mode, random);
                if (realistic) table = table.MadeRealistic();
                ShotCandidate plan = table.Plan(difficulty);
                AssertPlayable(plan, $"{mode}, layout {i}");
                tally.Add(plan, table.Play(difficulty.AddError(plan, random)));
            }
            Console.WriteLine($"[{mode}, realistic {realistic}, aim error {difficulty.AimErrorDegrees}] {tally}");
            return tally;
        }

        private static void AssertPlayable(ShotCandidate shot, string where)
        {
            // Written so that NaN fails, too.
            Assert.IsTrue(Math.Abs(shot.Direction.magnitude - 1f) < 0.001f, where + ": no direction");
            Assert.IsTrue(shot.Power01 > 0f && shot.Power01 <= 1f, where + ": no power");
        }

        private static TestTable RandomTable(GameMode mode, System.Random random)
        {
            TestTable table = mode == GameMode.EightBall
                ? TestTable.OnSolids(2, 3, 9, 10, 11)
                : TestTable.NineBallWithout(1, 2, 3);
            table.Scatter(random);
            return table;
        }
    }
}
