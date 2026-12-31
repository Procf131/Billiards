using System;
using System.Diagnostics;
using Billiards.AI;
using Billiards.Core;
using NUnit.Framework;
using UnityEngine;

namespace Billiards.Tests.AI
{
    /// <summary>
    /// The computer plays whole racks against itself with the real physics and the real referee. This is the
    /// integration test of the project: a stuck rack, an illegal call or a table that disagrees with the
    /// referee fails here, with the seed to reproduce it.
    /// </summary>
    public class SelfPlayTests
    {
        private const int MaxShotsPerRack = 200;

        [TestCase(GameMode.EightBall, 3)]
        [TestCase(GameMode.NineBall, 5)]
        public void ComputerFinishesEveryRackAgainstItself(GameMode mode, int racks)
        {
            var tally = new Tally();
            var thinking = new Stopwatch();
            for (int seed = 0; seed < racks; seed++) PlayRack(mode, seed, tally, thinking);

            Console.WriteLine($"[{mode} self-play] {(float)tally.Shots / racks:0.0} shots per rack after the break, " +
                $"{tally}, {(float)thinking.ElapsedMilliseconds / tally.Shots:0} ms thinking per shot");
        }

        private static void PlayRack(GameMode mode, int seed, Tally tally, Stopwatch thinking)
        {
            var table = new TestTable(TestTable.NewRules(mode));
            var random = new System.Random(seed);
            table.Rack(random.Next());

            for (int shot = 0; shot < MaxShotsPerRack; shot++)
            {
                string where = $"{mode}, seed {seed}, shot {shot}";
                AnswerChoice(table, random);

                MatchSnapshot before = table.Rules.Snapshot;
                thinking.Start();
                ShotCandidate plan = table.Plan(ComputerDifficulty.Default);
                thinking.Stop();
                AssertLegalPlan(table, plan, where);

                TurnResult result = table.Play(ComputerDifficulty.Default.AddError(plan, random));
                if (before.Phase != MatchPhase.Break) tally.Add(plan, result);
                if (table.Rules.Snapshot.Phase == MatchPhase.RackOver) return;
                AssertTableMatchesReferee(table, where);
            }
            Assert.Fail($"{mode}, seed {seed} was not decided after {MaxShotsPerRack} shots.");
        }

        private static void AnswerChoice(TestTable table, System.Random random)
        {
            if (!table.Rules.Snapshot.HasChoices) return;
            TurnChoice choice = ShotPlanner.Choose(table.Rules, table.Balls(), ComputerDifficulty.Default.AimErrorDegrees);
            if (table.Rules.Choose(choice)) table.Rack(random.Next());
        }

        private static void AssertLegalPlan(TestTable table, ShotCandidate plan, string where)
        {
            MatchSnapshot match = table.Rules.Snapshot;
            if (match.BallInHand != BallInHand.None)
            {
                Assert.IsTrue(table.IsFree(plan.CuePosition), where + ": cue ball placed on an occupied spot");
            }
            if (match.BallInHand == BallInHand.BehindHeadString)
            {
                Assert.LessOrEqual(plan.CuePosition.x, TableSpec.HeadStringX, where + ": placed past the head string");
            }
            if (match.Phase == MatchPhase.Break || plan.Call.Safety) return;
            if (plan.Call.PushOut)
            {
                Assert.IsTrue(match.PushOutAvailable, where + ": push-out not allowed");
                return;
            }
            Assert.IsTrue(table.Rules.IsLegalFirstContact(plan.Call.BallId), where + ": called an illegal ball");
            Assert.IsTrue(table.Balls()[plan.Call.BallId].InPlay, where + ": called a ball that is gone");
        }

        private static void AssertTableMatchesReferee(TestTable table, string where)
        {
            MatchSnapshot match = table.Rules.Snapshot;
            BallState[] balls = table.Balls();
            for (int a = 1; a < balls.Length; a++)
            {
                Assert.AreEqual(!match.IsPocketed(a), balls[a].InPlay, $"{where}: ball {a}");
                if (!balls[a].InPlay) continue;
                for (int b = a + 1; b < balls.Length; b++)
                {
                    if (!balls[b].InPlay) continue;
                    float gap = Vector2.Distance(balls[a].Position, balls[b].Position) - TableSpec.BallDiameter;
                    Assert.Greater(gap, -0.0005f, $"{where}: balls {a} and {b} overlap");
                }
            }
        }
    }
}
