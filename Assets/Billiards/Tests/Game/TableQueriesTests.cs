using Billiards.Core;
using Billiards.Game;
using Billiards.Rules;
using Billiards.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace Billiards.Tests.Game
{
    /// <summary>Which pocket the player means, and where a new turn starts aiming.</summary>
    public class TableQueriesTests
    {
        [Test]
        public void TheSuggestedPocketLiesOnThePathOfTheBallThatGetsHit()
        {
            TableSimulation table = Tables.With((BallSet.Cue, 0f, 0f), (1, 0.5f, 0f));
            Vector2 topRight = Table.Geometry.Pockets[2].Center;
            Vector2 ghostBall = new Vector2(0.5f, 0f) - (topRight - new Vector2(0.5f, 0f)).normalized * Table.Spec.BallDiameter;
            AimPrediction aim = AimPredictor.Predict(table, ghostBall);
            Assert.That(TableQueries.PocketAimedAt(table, aim, ghostBall.normalized), Is.EqualTo(2));
        }

        [Test]
        public void ANewTurnAimsAtALegalBallThatNothingBlocks()
        {
            // The one is nearer, but the eight is in front of it.
            TableSimulation table = Tables.With((BallSet.Cue, 0f, 0f), (8, 0.2f, 0f), (1, 0.4f, 0f), (2, 0f, 0.45f));
            var rules = new EightBallRules(0, CallRule.Off);
            rules.Resolve(new ShotReport { FirstContact = 1, CushionAfterContact = true, ObjectBallsToCushion = 5 });

            Vector2 direction = TableQueries.DirectionToNearestLegalBall(table, rules);
            Assert.That(Vector2.Angle(direction, Vector2.up), Is.LessThan(0.1f));
        }

        [Test]
        public void AClickBesideEveryPocketFindsNone()
        {
            Tables.With();
            Assert.That(TableQueries.PocketAt(Vector2.zero), Is.EqualTo(-1));
            Assert.That(TableQueries.PocketAt(Table.Geometry.Pockets[4].Center), Is.EqualTo(4));
        }
    }
}
