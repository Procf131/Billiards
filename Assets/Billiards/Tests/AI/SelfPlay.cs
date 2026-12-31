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
    public sealed class SelfPlay
    {
        private readonly GameMode mode;
        private readonly bool realistic;
        private readonly int maxShotsPerRack;
        private readonly ComputerDifficulty difficulty;
        private readonly Stopwatch thinking = new Stopwatch();

        public SelfPlay(GameMode mode, ComputerDifficulty difficulty, bool realistic = false, int maxShotsPerRack = 200)
        {
            this.mode = mode;
            this.difficulty = difficulty;
            this.realistic = realistic;
            this.maxShotsPerRack = maxShotsPerRack;
        }

        public Tally Tally { get; } = new Tally();

        public void PlayRacks(int firstSeed, int count)
        {
            for (int seed = firstSeed; seed < firstSeed + count; seed++) PlayRack(seed);

            string physics = realistic ? "realistic" : "relaxed";
            Console.WriteLine($"[{mode} self-play, {physics}] {(float)Tally.Shots / count:0.0} shots per rack after the break, " +
                $"{Tally}, {(float)thinking.ElapsedMilliseconds / Tally.Shots:0} ms thinking per shot");
        }

        /// <summary>Returns the referee's last word on the rack.</summary>
        public MatchSnapshot PlayRack(int seed)
        {
            var random = new System.Random(seed);
            var table = new TestTable(TestTable.NewRules(mode), realistic);
            table.Rack(random.Next());

            for (int shot = 0; shot < maxShotsPerRack; shot++)
            {
                string where = $"{mode}, seed {seed}, shot {shot}";
                AnswerChoice(table, random);

                MatchSnapshot before = table.Rules.Snapshot;
                thinking.Start();
                ShotCandidate plan = table.Plan(difficulty);
                thinking.Stop();
                AssertLegalPlan(table, plan, where);

                TurnResult result = table.Play(difficulty.AddError(plan, random));
                if (before.Phase != MatchPhase.Break) Tally.Add(plan, result);
                if (table.Rules.Snapshot.Phase == MatchPhase.RackOver) return table.Rules.Snapshot;
                AssertTableMatchesReferee(table, where);
            }
            Assert.Fail($"{mode}, seed {seed} was not decided after {maxShotsPerRack} shots.");
            return default;
        }

        private void AnswerChoice(TestTable table, System.Random random)
        {
            if (!table.Rules.Snapshot.HasChoices) return;
            TurnChoice choice = ShotPlanner.Choose(table.Rules, table.Balls(), difficulty.AimErrorDegrees);
            if (table.Rules.Choose(choice)) table.Rack(random.Next());
        }

        private static void AssertLegalPlan(TestTable table, ShotCandidate plan, string where)
        {
            MatchSnapshot match = table.Rules.Snapshot;
            if (match.BallInHand != BallInHand.None)
            {
                Vector2 legalSpot = Table.Spec.ClampToArea(plan.CuePosition, match.BallInHand);
                Assert.Less(Vector2.Distance(legalSpot, plan.CuePosition), 0.0001f, where + ": placed outside the legal area");
                Assert.IsTrue(table.IsFree(plan.CuePosition), where + ": cue ball placed on an occupied spot");
            }
            if (match.Phase == MatchPhase.Break || plan.Call.Safety) return;
            if (plan.Call.PushOut)
            {
                Assert.IsTrue(match.PushOutAvailable, where + ": push-out not allowed");
                return;
            }
            Assert.IsTrue(plan.Call.PocketIndex >= 0, where + ": no pocket called");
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
                    float gap = Vector2.Distance(balls[a].Position, balls[b].Position) - Table.Spec.BallDiameter;
                    Assert.Greater(gap, -0.0005f, $"{where}: balls {a} and {b} overlap");
                }
            }
        }
    }
}
