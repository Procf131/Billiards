using System.Collections.Generic;
using Billiards.Core;
using Billiards.Game;
using Billiards.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace Billiards.Tests.Game
{
    public class SandboxTests
    {
        private TableSimulation table;
        private Sandbox sandbox;

        [SetUp]
        public void OneBallAndTheWhite()
        {
            Table.Use(TableSpec.BigPool);
            table = new TableSimulation(PhysicsParams.Default);
            table.PlaceBall(BallSet.Cue, new Vector2(-0.5f, 0f));
            table.PlaceBall(1, new Vector2(0.5f, 0f));
            sandbox = new Sandbox();
            sandbox.Open(table);
        }

        [TearDown]
        public void BackToPool()
        {
            Table.Use(TableSpec.Pool);
        }

        [Test]
        public void EveryBallFindsAFreeSpot()
        {
            for (int id = 2; id < BallSet.PoolCount; id++) sandbox.Toggle(id);
            for (int id = 0; id < BallSet.PoolCount; id++)
            {
                Assert.That(sandbox.IsOnTable(id), Is.True);
                Assert.That(table.IsFree(table.GetBall(id).Position, id), Is.True, $"ball {id} touches nothing");
            }
        }

        [Test]
        public void ThePlayerPicksWhatABallIs()
        {
            sandbox.Use(5, BallKind.Bomb);
            Assert.That(sandbox.IsOnTable(5) && sandbox.KindOf(5) == BallKind.Bomb, Is.True, "a new one appears as a bomb");
            Vector2 spot = table.GetBall(5).Position;
            sandbox.Use(5, BallKind.Ghost);
            Assert.That(sandbox.IsOnTable(5) && sandbox.KindOf(5) == BallKind.Ghost, Is.True, "it changes");
            Assert.That(table.GetBall(5).Position, Is.EqualTo(spot), "and stays where it is");
            sandbox.Use(5, BallKind.Ghost);
            Assert.That(sandbox.IsOnTable(5), Is.False, "the same again takes it away");
        }

        [Test]
        public void MixChangesOnlyWhatLiesOnTheTable()
        {
            for (int id = 2; id < 12; id++) sandbox.Toggle(id);
            sandbox.Mix(3);
            int wild = 0;
            for (int id = 0; id < BallSet.PoolCount; id++)
            {
                if (sandbox.KindOf(id) == BallKind.Normal) continue;
                wild++;
                Assert.That(sandbox.IsOnTable(id) && id != BallSet.Cue, Is.True, $"ball {id}");
            }
            Assert.That(wild, Is.InRange(1, 10));
        }

        [Test]
        public void ClearLeavesOnlyTheWhite()
        {
            sandbox.Rack(3);
            sandbox.Clear();
            Assert.That(sandbox.IsOnTable(BallSet.Cue), Is.True);
            for (int id = 1; id < BallSet.PoolCount; id++) Assert.That(sandbox.IsOnTable(id), Is.False);
        }

        [Test]
        public void TheLastShotCanBeRepeatedExactly()
        {
            var shot = new PlayedShot { Strike = new CueStrike { Direction = Vector2.right, Speed = 3f, TipOffset = new Vector2(0.2f, -0.4f) } };
            sandbox.Remember(shot);
            Vector2[] first = Play(shot);
            sandbox.Restore();
            Assert.That(table.GetBall(1).Position, Is.EqualTo(new Vector2(0.5f, 0f)));
            Assert.That(Play(shot), Is.EqualTo(first));
        }

        [Test]
        public void TheMeterMeasuresTheWhite()
        {
            table.RemoveBall(1);
            var shot = new PlayedShot { Strike = new CueStrike { Direction = Vector2.right, Speed = 0.7f } };
            sandbox.Remember(shot);
            Play(shot);
            Assert.That(sandbox.Meter.Distance, Is.EqualTo(table.GetBall(BallSet.Cue).Position.x + 0.5f).Within(0.02f));
            Assert.That(sandbox.Meter.Cushions, Is.Zero);
            Assert.That(sandbox.Meter.FirstBall, Is.EqualTo(-1));
        }

        private Vector2[] Play(PlayedShot shot)
        {
            var events = new List<SimEvent>();
            table.Strike(shot.Strike);
            for (int i = 0; i < 4000 && table.AnyMoving; i++)
            {
                events.Clear();
                table.Advance(0.01f, events);
                events.ForEach(sandbox.Meter.Record);
                sandbox.Meter.Tick(table);
            }
            return new[] { table.GetBall(0).Position, table.GetBall(1).Position };
        }
    }
}
