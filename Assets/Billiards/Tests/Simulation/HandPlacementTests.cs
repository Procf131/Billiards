using Billiards.Core;
using Billiards.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace Billiards.Tests.Simulation
{
    /// <summary>The bridge hand never stands in a ball, and it gets up to the cue.</summary>
    public class HandPlacementTests
    {
        private TableSimulation table;

        [SetUp]
        public void OnlyTheCueBall()
        {
            Table.Use(TableSpec.Pool);
            table = new TableSimulation(PhysicsParams.Default);
            table.PlaceBall(BallSet.Cue, Vector2.zero);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void OnAnEmptyTableItStandsWhereItLikesToStandFlatOnTheCloth(bool raised)
        {
            HandPlace place = Find(4f, raised ? Bridge.HighOpen : Bridge.Open);
            Assert.That(place.IsFree, Is.True);
            Assert.That(place.Distance, Is.InRange(0.16f, 0.33f));
            if (!raised) Assert.That(place.Tilt, Is.Zero);
        }

        [Test]
        public void ABallBehindTheCueBallIsNeverInsideTheHand()
        {
            for (float behind = 0.065f; behind < 0.35f; behind += 0.015f)
            {
                table.PlaceBall(5, new Vector2(-behind, 0.005f));
                Stance stance = StanceJudge.Judge(table, Vector2.right, Bridge.Open, true, true);
                HandPlace place = Find(stance.MinElevation, Bridge.HighOpen);
                Assert.That(place.IsFree, Is.True, $"ball {behind * 100f:F0} cm behind, {stance.MinElevation:F0} degrees");
            }
        }

        [Test]
        public void ForASteepShotTheHandRisesOntoItsFingertips()
        {
            HandPlace flat = Find(4f, Bridge.HighOpen);
            HandPlace steep = Find(35f, Bridge.HighOpen);
            Assert.That(flat.IsSteep, Is.False);
            Assert.That(steep.IsSteep, Is.True);
            Assert.That(Mathf.Abs(steep.Gap), Is.LessThan(0.02f), "the cue lies on the hand");
        }

        // The owner's complaint: for a really steep cue there was no hand at all.
        [Test]
        public void AtEveryAngleAHandHoldsTheCue()
        {
            for (float angle = 3f; angle <= 80f; angle += 1f)
            {
                HandPlace place = Find(angle, Bridge.HighOpen);
                Assert.That(place.IsFree, Is.True, $"{angle:F0} degrees");
                Assert.That(Mathf.Abs(place.Gap), Is.LessThan(0.025f), $"{angle:F0} degrees");
            }
        }

        // The owner's complaint: for a high jump shot a finger was inside the table and others hung over it.
        [Test]
        public void TheSteepHandStandsOnAllFourFingertips()
        {
            for (float angle = 25f; angle <= 80f; angle += 1f)
            {
                HandPlace place = Find(angle, Bridge.HighOpen);
                if (place.IsSteep) Assert.That(place.Tilt, Is.Zero, $"{angle:F0} degrees");
            }
        }

        [Test]
        public void ForACueThatComesAlmostStraightDownTheHandIsHeldInTheAir()
        {
            HandPlace place = Find(75f, Bridge.HighOpen);
            Assert.That(place.IsInAir, Is.True);
            Assert.That(place.Tips, Is.Empty);
            Assert.That(place.CueHeight, Is.InRange(0.15f, 0.25f), "as high over the ball as in the videos");
            Assert.That(Find(50f, Bridge.HighOpen).IsInAir, Is.False, "here the fingertips still stand on the cloth");
        }

        // The owner's complaint: near a cushion the hand hung in the air or sank into the wood.
        [Test]
        public void NearACushion_TheFingertipsStandOnTheWoodOrOnTheCloth()
        {
            for (float room = 0f; room < 0.3f; room += 0.02f)
            {
                table.PlaceBall(BallSet.Cue, new Vector2(0.2f, -Table.Spec.HalfWidth + Table.Spec.BallRadius + room));
                Stance stance = StanceJudge.Judge(table, Vector2.up, Bridge.Open, true, true);
                float slope = Mathf.Tan(stance.MinElevation * Mathf.Deg2Rad);
                HandPlace place = HandPlacement.Find(table, Vector2.up, Table.Spec.BallRadius, slope, stance.Bridge, true);

                Assert.That(place.IsGood, Is.True, $"{room * 100f:F0} cm from the cushion, {stance.Bridge}, {stance.MinElevation:F0} degrees, gap {place.Gap * 1000f:F0} mm");
                foreach (Vector3 tip in place.Tips)
                {
                    var onTable = new Vector2(0.2f + tip.x, table.GetBall(BallSet.Cue).Position.y - place.Distance + tip.z);
                    float pastTheNose = -onTable.y - Table.Spec.HalfWidth;
                    Assert.That(pastTheNose, Is.LessThan(Table.Spec.CushionDepth + Table.Spec.RailWidth));
                    Assert.That(place.Surface, pastTheNose > 0f ? Is.InRange(Table.Spec.CushionHeight, 0.05f) : Is.Zero);
                }
            }
        }

        [Test]
        public void WithABallWhereTheHandWouldLieOnlyTheRaisedBridgeIsLeft()
        {
            table.PlaceBall(5, new Vector2(-0.17f, 0f));
            Stance stance = StanceJudge.Judge(table, Vector2.right, Bridge.Open, true, true);
            Assert.That(stance.Bridge, Is.EqualTo(Bridge.HighOpen));
            Assert.That(stance.IsAvailable(Bridge.Open), Is.False);
        }

        private HandPlace Find(float elevation, Bridge bridge)
        {
            return HandPlacement.Find(table, Vector2.right, Table.Spec.BallRadius, Mathf.Tan(elevation * Mathf.Deg2Rad), bridge, true);
        }
    }
}
