using Billiards.Core;
using Billiards.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace Billiards.Tests.Simulation
{
    public class StanceJudgeTests : TableTests
    {
        private TestTable table;

        [SetUp]
        public void SetUp()
        {
            table = new TestTable();
            table.Simulation.PlaceBall(BallSet.Cue, Vector2.zero);
        }

        [Test]
        public void OpenTable_AllowsANearlyLevelCue()
        {
            Stance stance = Judge(Vector2.right, Bridge.Open);

            Assert.That(stance.MinElevation, Is.InRange(2f, 6f));
            Assert.That(stance.BallInTheWay, Is.EqualTo(-1));
            Assert.That(stance.Bridge, Is.EqualTo(Bridge.Open));
            Assert.That(stance.IsAvailable(Bridge.Rail), Is.False);
        }

        [TestCase(0.058f)]
        [TestCase(0.1f)]
        [TestCase(0.3f)]
        [TestCase(0.8f)]
        public void BallBehindTheCueBall_IsClearedByTheWholeCue(float distance)
        {
            table.Simulation.PlaceBall(5, Vector2.left * distance);
            Stance stance = Judge(Vector2.right, Bridge.Open);

            Assert.That(stance.BallInTheWay, Is.EqualTo(5));
            Assert.That(GapToBall(stance.MinElevation, distance), Is.InRange(0.002f, 0.007f));
        }

        [Test]
        public void BallInTheWay_IsHarderTheCloserItIs()
        {
            table.Simulation.PlaceBall(5, Vector2.left * 0.3f);
            Stance far = Judge(Vector2.right, Bridge.HighOpen);
            table.Simulation.PlaceBall(5, Vector2.left * 0.1f);
            Stance close = Judge(Vector2.right, Bridge.HighOpen);

            Assert.That(close.MinElevation, Is.GreaterThan(far.MinElevation + 5f));
            Assert.That(close.Steadiness, Is.LessThan(far.Steadiness));
            Assert.That(close.MaxPower, Is.LessThan(far.MaxPower));
            Assert.That(close.MaxDraw, Is.LessThan(far.MaxDraw));
            Assert.That(close.Problems & StanceProblem.OverBall, Is.EqualTo(StanceProblem.OverBall));
        }

        [Test]
        public void BallInTheWay_LeavesOnlyRaisedFingers()
        {
            table.Simulation.PlaceBall(5, Vector2.left * 0.1f);
            Stance stance = Judge(Vector2.right, Bridge.Closed);

            Assert.That(stance.Bridge, Is.EqualTo(Bridge.HighOpen));
            Assert.That(stance.IsAvailable(Bridge.Open), Is.False);
        }

        [Test]
        public void BallsBesideOrInFrontOfTheCue_DoNotMatter()
        {
            table.Simulation.PlaceBall(1, new Vector2(0.1f, 0f));
            table.Simulation.PlaceBall(2, new Vector2(-0.1f, 0.05f));

            Assert.That(Judge(Vector2.right, Bridge.Open).BallInTheWay, Is.EqualTo(-1));
        }

        [Test]
        public void LowTip_NeedsASteeperCue_ButDoesNotChangeTheLimits()
        {
            table.Simulation.PlaceBall(5, Vector2.left * 0.15f);
            Stance centre = Judge(Vector2.right, Bridge.HighOpen);
            Stance low = StanceJudge.Judge(table.Simulation, Vector2.right, Bridge.HighOpen, true, true, new Vector2(0f, -1f));

            Assert.That(low.MinElevation, Is.GreaterThan(centre.MinElevation + 3f));
            Assert.That(low.MaxDraw, Is.EqualTo(centre.MaxDraw));
        }

        [Test]
        public void NearACushion_TheHandGoesOnTheRail_AndDrawSuffers()
        {
            Stance open = Judge(Vector2.right, Bridge.Open);
            table.Simulation.PlaceBall(BallSet.Cue, new Vector2(0.2f, -Table.Spec.HalfWidth + 0.15f));
            Stance rail = Judge(Vector2.up, Bridge.Rail);

            Assert.That(rail.Bridge, Is.EqualTo(Bridge.Rail));
            Assert.That(rail.Problems & StanceProblem.OverRail, Is.EqualTo(StanceProblem.OverRail));
            Assert.That(rail.MaxDraw, Is.LessThan(open.MaxDraw));
            Assert.That(rail.MaxFollow, Is.GreaterThan(rail.MaxDraw));
        }

        [Test]
        public void CueBallFrozenToTheCushion_IsStillPlayable()
        {
            table.Simulation.PlaceBall(BallSet.Cue, new Vector2(0.2f, -Table.Spec.HalfWidth + Table.Spec.BallRadius));
            Stance centre = Judge(Vector2.up, Bridge.Rail);
            Stance high = StanceJudge.Judge(table.Simulation, Vector2.up, Bridge.Rail, true, true, new Vector2(0f, 1f));

            Assert.That(centre.MinElevation, Is.InRange(20f, 45f));
            Assert.That(high.MinElevation, Is.LessThan(15f), "players hit such a ball high");
            Assert.That(centre.Steadiness, Is.GreaterThan(0f));
        }

        [Test]
        public void Bridges_KeepTheirCharacter()
        {
            Stance closed = Judge(Vector2.right, Bridge.Closed);
            Stance open = Judge(Vector2.right, Bridge.Open);
            Stance high = Judge(Vector2.right, Bridge.HighOpen);

            Assert.That(closed.MaxPower, Is.GreaterThan(open.MaxPower));
            Assert.That(closed.MaxPower, Is.GreaterThan(open.MaxPower));
            Assert.That(open.MaxDraw, Is.GreaterThan(closed.MaxDraw));
            Assert.That(open.MaxDraw, Is.GreaterThan(high.MaxDraw));
            Assert.That(high.MaxFollow, Is.GreaterThan(open.MaxFollow));
        }

        [Test]
        public void StretchingOverTheTable_IsEasierForTheHandOnThatSide()
        {
            // The ball lies closer to the edge on the shooter's right, where a right-hander is in their own way.
            Table.Use(TableSpec.BigPool);
            table = new TestTable();
            table.Simulation.PlaceBall(BallSet.Cue, new Vector2(0.3f, -0.1f));
            Stance right = StanceJudge.Judge(table.Simulation, Vector2.right, Bridge.Open, true, true);
            Stance left = StanceJudge.Judge(table.Simulation, Vector2.right, Bridge.Open, false, true);

            Assert.That(left.Steadiness, Is.GreaterThan(right.Steadiness));
            Assert.That(right.Problems & StanceProblem.WrongHand, Is.EqualTo(StanceProblem.WrongHand));
            Assert.That(left.Problems & StanceProblem.WrongHand, Is.EqualTo(StanceProblem.None));
        }

        [Test]
        public void RaisingTheCueByChoice_CostsPowerAndSteadiness_ButNotDraw()
        {
            Stance level = Judge(Vector2.right, Bridge.HighOpen);
            Stance raised = StanceJudge.Judge(table.Simulation, Vector2.right, Bridge.HighOpen, true, true, default, 25f);

            Assert.That(raised.MaxPower, Is.LessThan(level.MaxPower));
            Assert.That(raised.Steadiness, Is.LessThan(level.Steadiness));
            Assert.That(raised.MaxDraw, Is.GreaterThanOrEqualTo(level.MaxDraw));
        }

        // The owner's complaint: a ball right behind the cue ball must take the draw away, in relaxed play too.
        [TestCase(0.07f, false)]
        [TestCase(0.085f, false)]
        [TestCase(0.085f, true)]
        public void DrawOverACloseBall_BecomesAHop(float distance, bool isRealistic)
        {
            float back = DrawBack(distance, isRealistic, 2.5f, out float hop);

            Assert.That(back, Is.LessThan(0.02f));
            Assert.That(hop, Is.InRange(0.005f, 0.06f));
        }

        [Test]
        public void DrawWithRoomBehind_StillWorks()
        {
            Assert.That(DrawBack(0.25f, false, 2.5f, out _), Is.GreaterThan(0.2f));
        }

        /// <summary>Plays as much draw as the stance allows at a ball 30 cm ahead. Returns how far the cue ball comes back.</summary>
        private float DrawBack(float ballBehind, bool isRealistic, float speed, out float highestHop)
        {
            table = new TestTable(isRealistic ? PhysicsParams.Realistic : PhysicsParams.Default);
            table.Simulation.PlaceBall(BallSet.Cue, Vector2.zero);
            table.Simulation.PlaceBall(5, Vector2.left * ballBehind);
            table.Simulation.PlaceBall(1, Vector2.right * (0.3f + Table.Spec.BallDiameter));

            Stance stance = StanceJudge.Judge(table.Simulation, Vector2.right, Bridge.Open, true, isRealistic);
            var tip = new Vector2(0f, -Mathf.Min(1f, stance.MaxDraw));
            stance = StanceJudge.Judge(table.Simulation, Vector2.right, Bridge.Open, true, isRealistic, tip);
            table.Strike(Vector2.right, speed, tip, stance.MinElevation);

            float top = 0f;
            table.RunUntil(() =>
            {
                top = Mathf.Max(top, table.Cue.Height);
                return table.Events.Exists(e => e.Type == SimEventType.BallHitBall);
            });
            highestHop = top;

            float contactX = table.Cue.Position.x;
            table.Simulation.RemoveBall(1);
            table.RunFor(0.8f);
            return contactX - table.Cue.Position.x;
        }

        // The swerve in the owner's reference video: hand on the rail, tip as low and right as it goes, about 20 degrees.
        [Test]
        public void SwerveFromTheRail_IsPossible()
        {
            var lowRight = new Vector2(0.57f, -0.82f);
            table.Simulation.PlaceBall(BallSet.Cue, new Vector2(-Table.Spec.HalfLength + 0.17f, 0f));
            Stance stance = StanceJudge.Judge(table.Simulation, Vector2.right, Bridge.Rail, true, true, lowRight, 20f);

            Assert.That(stance.MinElevation, Is.InRange(8f, 20f));
            Assert.That(stance.MaxDraw, Is.GreaterThanOrEqualTo(-lowRight.y));
            Assert.That(stance.MaxSide, Is.GreaterThanOrEqualTo(lowRight.x));
        }

        [Test]
        public void RelaxedPlay_OnlyRaisesTheCue()
        {
            table.Simulation.PlaceBall(5, Vector2.left * 0.1f);
            Stance stance = StanceJudge.Judge(table.Simulation, Vector2.right, Bridge.Closed, true, false);

            Assert.That(stance.MinElevation, Is.GreaterThan(15f));
            Assert.That(stance.Bridge, Is.EqualTo(Bridge.Closed));
            Assert.That(stance.Steadiness, Is.EqualTo(1f));
            Assert.That(stance.MaxPower, Is.EqualTo(1f));
        }

        [Test]
        public void EveryPositionAndDirection_HasAtLeastOneBridge()
        {
            var random = new System.Random(4);
            for (int i = 0; i < 500; i++)
            {
                table.Simulation.PlaceBall(BallSet.Cue, RandomSpot(random));
                table.Simulation.PlaceBall(5, RandomSpot(random));
                float angle = (float)random.NextDouble() * Mathf.PI * 2f;
                Stance stance = Judge(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)), (Bridge)random.Next(5));

                Assert.That(stance.IsAvailable(stance.Bridge));
                Assert.That(stance.MinElevation, Is.InRange(0f, 60f));
                Assert.That(stance.Steadiness, Is.InRange(0.1f, 1f));
            }
        }

        private Stance Judge(Vector2 aim, Bridge bridge)
        {
            return StanceJudge.Judge(table.Simulation, aim, bridge, true, true);
        }

        /// <summary>Space between the cue's surface and a ball behind the cue ball, seen from the side.</summary>
        private static float GapToBall(float elevation, float distance)
        {
            const float tipRadius = 0.0065f;
            const float buttRadius = 0.0176f;
            float axisToCentre = distance * Mathf.Sin(elevation * Mathf.Deg2Rad);
            return axisToCentre - Table.Spec.BallRadius - Mathf.Lerp(tipRadius, buttRadius, distance / 1.45f);
        }

        private static Vector2 RandomSpot(System.Random random)
        {
            float x = Table.Spec.HalfLength - Table.Spec.BallRadius;
            float y = Table.Spec.HalfWidth - Table.Spec.BallRadius;
            return new Vector2((float)random.NextDouble() * 2f * x - x, (float)random.NextDouble() * 2f * y - y);
        }
    }
}
