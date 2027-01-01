using Billiards.Core;
using Billiards.Game;
using Billiards.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace Billiards.Tests.Game
{
    /// <summary>Balls the referee sends back go to their spots, whatever is on the table.</summary>
    public class RespotTests
    {
        private static readonly Vector2 BlackSpot = SnookerSet.SpotOf(SnookerSet.Black);

        private TableSimulation table;

        [SetUp]
        public void SnookerTable()
        {
            Table.Use(TableSpec.Snooker);
            table = new TableSimulation(PhysicsParams.Default);
        }

        [TearDown]
        public void BackToPool()
        {
            Table.Use(TableSpec.Pool);
        }

        [Test]
        public void ABallThatIsStillOnTheTableDoesNotBlockItsOwnSpot()
        {
            table.PlaceBall(SnookerSet.Black, BlackSpot + new Vector2(0.01f, 0f));
            Respot(false, SnookerSet.Black);
            Assert.That(table.GetBall(SnookerSet.Black).Position, Is.EqualTo(BlackSpot));
        }

        [Test]
        public void ACueBallThatIsInHandIsInNobodysWay()
        {
            table.PlaceBall(BallSet.Cue, BlackSpot);
            Respot(true, SnookerSet.Black);
            Assert.That(table.GetBall(SnookerSet.Black).Position, Is.EqualTo(BlackSpot));
        }

        [Test]
        public void ACueBallThatStaysThereBlocksTheSpot()
        {
            table.PlaceBall(BallSet.Cue, BlackSpot);
            Respot(false, SnookerSet.Black);
            Assert.That(table.GetBall(SnookerSet.Black).Position, Is.EqualTo(SnookerSet.SpotOf(SnookerSet.Pink)));
        }

        private void Respot(bool isCueBallInHand, params int[] balls)
        {
            RackSetup.Respot(table, GameMode.Snooker, balls, isCueBallInHand);
        }
    }
}
