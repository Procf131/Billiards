using Billiards.Core;
using Billiards.Game;
using NUnit.Framework;
using UnityEngine;

namespace Billiards.Tests.Game
{
    public class WalkerTests
    {
        private const float Eyes = 0.5f;

        private readonly Walker walker = new Walker();

        [TearDown]
        public void BackToPool()
        {
            Table.Use(TableSpec.Pool);
        }

        // The owner's complaint: going down to the cue put them where they had been before, not where they stood.
        [TestCase(0f, true)]
        [TestCase(20f, true)]
        [TestCase(70f, false)]
        [TestCase(180f, false)]
        public void TheCueFollowsTheEyesAsLongAsTheyAreOnTheWhite(float turned, bool followsEyes)
        {
            walker.Begin(Vector2.zero, Vector2.right, Eyes);
            walker.Turn(new Vector2(turned, 0f));
            Vector2 aim = walker.AimAt(Vector2.zero);
            Vector2 expected = followsEyes ? walker.Facing : -walker.Position.normalized;
            Assert.That(Vector2.Angle(aim, expected), Is.LessThan(0.1f));
            Assert.That(walker.IsWhereItBegan, Is.EqualTo(turned == 0f));
        }

        [Test]
        public void EveryWalkBeginsBesideTheTable()
        {
            foreach (TableSpec table in new[] { TableSpec.Pool, TableSpec.BigPool, TableSpec.Snooker })
            {
                Table.Use(table);
                for (int degrees = 0; degrees < 360; degrees += 15)
                {
                    var aim = new Vector2(Mathf.Cos(degrees * Mathf.Deg2Rad), Mathf.Sin(degrees * Mathf.Deg2Rad));
                    walker.Begin(new Vector2(0.3f, -0.2f), aim, Eyes);
                    Assert.That(Walker.CanStandAt(walker.Position, 0f), Is.True, $"{degrees} degrees");
                }
            }
        }

        [Test]
        public void NobodyWalksThroughTheTable()
        {
            walker.Begin(Vector2.zero, Vector2.right, Eyes);
            for (int i = 0; i < 600; i++) walker.Move(new Vector2(0f, 1f), 0.02f);
            Assert.That(walker.Position.x, Is.LessThan(-0.5f));
        }

        [Test]
        public void WalkingAroundTheTableGetsToTheOtherSide()
        {
            walker.Begin(Vector2.zero, Vector2.up, Eyes);
            float start = walker.Position.y;
            for (int i = 0; i < 150; i++) walker.Move(new Vector2(-1f, 0f), 0.02f); // to the left, past the corner
            for (int i = 0; i < 150; i++) walker.Move(new Vector2(0f, 1f), 0.02f);
            Assert.That(Mathf.Sign(walker.Position.y), Is.Not.EqualTo(Mathf.Sign(start)));
        }

        [Test]
        public void LookingAtTheWhiteFindsTheWhite()
        {
            Table.Use(TableSpec.BigPool);
            var white = new Vector2(0.3f, 0.5f);
            walker.Begin(white, Vector2.up, Eyes);
            float down = Mathf.Atan2(Eyes, (white - walker.Position).magnitude) * Mathf.Rad2Deg;
            walker.Turn(new Vector2(0f, walker.Pose.Pitch - down));
            Assert.That(walker.TryGetTarget(out Vector2 target), Is.True);
            Assert.That(Vector2.Distance(target, white), Is.LessThan(0.1f));
            walker.Turn(new Vector2(0f, 90f));
            Assert.That(walker.TryGetTarget(out _), Is.False, "the ceiling is no target");
        }

        [Test]
        public void BendingDownStopsJustAboveTheRail()
        {
            walker.Begin(Vector2.zero, Vector2.up, Eyes);
            walker.Bend(-1f, 10f);
            Assert.That(walker.Height, Is.InRange(0.08f, 0.15f));
            walker.Bend(1f, 10f);
            Assert.That(walker.Height, Is.EqualTo(Eyes).Within(0.001f));
        }

        // The owner's complaint: the player walked into the table.
        [Test]
        public void OnlyWhoBendsDownGetsOverTheTable()
        {
            walker.Begin(Vector2.zero, Vector2.up, Eyes);
            for (int i = 0; i < 300; i++) walker.Move(new Vector2(0f, 1f), 0.02f);
            float edge = Table.Spec.HalfWidth + Table.Spec.CushionDepth + Table.Spec.RailWidth;
            Assert.That(-walker.Position.y, Is.GreaterThan(edge));
            walker.Bend(-1f, 10f);
            Assert.That(-walker.Position.y, Is.LessThan(edge), "leans in");
            walker.Bend(1f, 10f);
            Assert.That(-walker.Position.y, Is.GreaterThan(edge), "stands up again");
        }
    }
}
