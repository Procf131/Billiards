using System;
using System.Collections;
using System.Collections.Generic;
using Billiards.AI;
using Billiards.Core;
using Billiards.Rules;
using Billiards.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace Billiards.Tests.AI
{
    /// <summary>A table and a referee without Unity: place balls, ask the planner, play the shot for real.</summary>
    public sealed class TestTable
    {
        private readonly TableSimulation simulation;
        private readonly bool realistic;

        public TestTable(IPoolRules rules, bool realistic = false)
        {
            Rules = rules;
            this.realistic = realistic;

            // The table in play is global, so every test table switches to its own first.
            Table.Use(TableSpec.For(rules.Snapshot.Mode));
            PhysicsParams physics = realistic ? PhysicsParams.Realistic : PhysicsParams.Default;
            physics.FullHops = rules.Snapshot.Mode == GameMode.Challenge; // as in the game
            simulation = new TableSimulation(physics);
        }

        /// <summary>A player who never misses, so a test fails because of the plan and not because of the stroke.</summary>
        public static ComputerDifficulty Perfect => new ComputerDifficulty { SimulatedCandidates = 10 };

        public IPoolRules Rules { get; }

        /// <summary>A fresh rack; player 0 breaks.</summary>
        public static IPoolRules NewRules(GameMode mode)
        {
            if (mode == GameMode.NineBall) return new NineBallRules(0);
            if (mode == GameMode.Snooker) return new SnookerRules(0);
            return new EightBallRules(0, CallRule.EveryShot);
        }

        /// <summary>8-ball after a break without a drop: the table is open and player 1 shoots.</summary>
        public static TestTable OpenEightBall()
        {
            var table = new TestTable(NewRules(GameMode.EightBall));
            table.Rules.Resolve(CleanShot(1));
            return table;
        }

        /// <summary>8-ball after a scratch on the break: player 1 has the cue ball behind the head string.</summary>
        public static TestTable EightBallAfterBreakScratch()
        {
            var table = new TestTable(NewRules(GameMode.EightBall));
            table.Rules.Resolve(CleanShot(1, BallSet.Cue));
            return table;
        }

        /// <summary>8-ball: player 1 has just made the 1, plays solids and shoots again. The other given balls are gone too.</summary>
        public static TestTable OnSolids(params int[] alsoGone)
        {
            TestTable table = OpenEightBall();
            var dropped = new List<int> { 1 };
            dropped.AddRange(alsoGone);

            ShotReport report = CleanShot(1, dropped.ToArray());
            report.Call = new ShotCall { BallId = 1, PocketIndex = 0 };
            table.Rules.Resolve(report);
            return table;
        }

        /// <summary>9-ball right after a break without a drop: player 1 shoots and may push out.</summary>
        public static TestTable NineBallAfterBreak()
        {
            var table = new TestTable(NewRules(GameMode.NineBall));
            table.Rules.Resolve(CleanShot(1));
            return table;
        }

        /// <summary>9-ball in the middle of a rack with the given balls gone. No push-out any more.</summary>
        public static TestTable NineBallWithout(params int[] gone)
        {
            TestTable table = NineBallAfterBreak();
            table.Rules.Resolve(CleanShot(1, gone));
            table.Rules.Resolve(CleanShot(table.Rules.Snapshot.LowestBall()));
            return table;
        }

        /// <summary>Snooker after a legal first shot: all reds are left and player 1 is on a red.</summary>
        public static TestTable NewSnookerAfterBreak()
        {
            var table = new TestTable(NewRules(GameMode.Snooker));
            table.Rules.Resolve(CleanShot(1));
            return table;
        }

        /// <summary>A legal shot that hits this ball first. Good enough as a break, too.</summary>
        public static ShotReport CleanShot(int firstContact, params int[] dropped)
        {
            var report = new ShotReport
            {
                FirstContact = firstContact,
                CushionAfterContact = true,
                ObjectBallsToCushion = 4,
                ObjectBallsPastHeadString = 3
            };
            foreach (int id in dropped)
            {
                report.Pocketed.Add(id);
                report.PocketedIn.Add(0);
            }
            return report;
        }

        public TestTable With(int id, float x, float y)
        {
            simulation.PlaceBall(id, new Vector2(x, y));
            return this;
        }

        public void Rack(int seed)
        {
            Clear();
            Vector2[] positions = RackBuilder.Build(Rules.Snapshot.Mode, seed);
            for (int id = 0; id < positions.Length; id++) simulation.PlaceBall(id, positions[id]);
        }

        /// <summary>The same rules and balls, but with throw, squirt and the limits of a bridge hand.</summary>
        public TestTable MadeRealistic()
        {
            return CopyTo(true);
        }

        /// <summary>For trying several shots from the same position.</summary>
        public TestTable Copy()
        {
            return CopyTo(realistic);
        }

        private TestTable CopyTo(bool asRealistic)
        {
            var copy = new TestTable(Rules.Clone(), asRealistic);
            foreach (BallState ball in Balls())
            {
                if (ball.InPlay) copy.simulation.PlaceBall(ball.Id, ball.Position);
            }
            return copy;
        }

        /// <summary>Puts the cue ball and every ball the referee still counts on random spots.</summary>
        public void Scatter(System.Random random)
        {
            Clear();
            MatchSnapshot match = Rules.Snapshot;
            for (int id = 0; id < BallSet.Count; id++)
            {
                if (!match.IsPocketed(id)) simulation.PlaceBall(id, RandomFreeSpot(random));
            }
        }

        public BallState[] Balls()
        {
            var balls = new BallState[BallSet.Count];
            for (int id = 0; id < balls.Length; id++) balls[id] = simulation.GetBall(id);
            return balls;
        }

        public bool IsFree(Vector2 cuePosition)
        {
            return simulation.IsFree(cuePosition, BallSet.Cue);
        }

        /// <summary>Same numbers as the default PhysicsConfig asset in the game.</summary>
        public static float SpeedForPower(float power01)
        {
            return Mathf.Lerp(0.25f, 10f, Mathf.Pow(power01, 1.8f));
        }

        /// <summary>The table as the computer sees it before the next shot.</summary>
        public Situation LookAt()
        {
            bool ballInHand = Rules.Snapshot.BallInHand != BallInHand.None;
            return new Situation(Balls(), Rules.Clone(), simulation.Parameters, SpeedForPower, ballInHand, realistic);
        }

        public ShotPlanner NewPlanner(ComputerDifficulty difficulty)
        {
            return new ShotPlanner(LookAt(), difficulty);
        }

        public ShotCandidate Plan(ComputerDifficulty difficulty)
        {
            ShotPlanner planner = NewPlanner(difficulty);
            IEnumerator thinking = planner.Think();
            while (thinking.MoveNext()) { }
            return planner.Best;
        }

        /// <summary>Plays the shot until every ball has stopped and lets the real referee judge it.</summary>
        public TurnResult Play(ShotCandidate shot)
        {
            simulation.PlaceBall(BallSet.Cue, shot.CuePosition);
            CueStrike strike = LookAt().StrikeFor(shot);
            simulation.Strike(strike);

            var recorder = new ShotRecorder();
            recorder.Begin(shot.Call, strike);
            var events = new List<SimEvent>();
            for (int i = 0; simulation.AnyMoving; i++)
            {
                Assert.Less(i, 1000, "The balls never stop.");
                events.Clear();
                simulation.Advance(0.05f, events);
                foreach (SimEvent simEvent in events) recorder.Record(simEvent);
            }

            ShotReport report = recorder.Finish();
            report.RestPositions = Array.ConvertAll(Balls(), ball => ball.Position);
            TurnResult result = Rules.Resolve(report);
            Respot(result.Respots);
            return result;
        }

        private void Clear()
        {
            for (int id = 0; id < BallSet.Count; id++) simulation.RemoveBall(id);
        }

        private Vector2 RandomFreeSpot(System.Random random)
        {
            Vector2 spot;
            do
            {
                spot.x = ((float)random.NextDouble() * 2f - 1f) * Table.Spec.HalfLength;
                spot.y = ((float)random.NextDouble() * 2f - 1f) * Table.Spec.HalfWidth;
            } while (!simulation.IsFree(spot));
            return spot;
        }

        private void Respot(int[] ballIds)
        {
            MatchSnapshot match = Rules.Snapshot;
            Vector2? cueBall = null;
            if (match.BallInHand == BallInHand.None) cueBall = simulation.GetBall(BallSet.Cue).Position;
            foreach (int id in ballIds)
            {
                simulation.PlaceBall(id, Spotting.FindSpot(id, match.Mode, IsFree, cueBall));
            }
        }
    }
}
