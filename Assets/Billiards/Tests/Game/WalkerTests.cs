using Billiards.Core;
using Billiards.Game;
using NUnit.Framework;
using UnityEngine;

namespace Billiards.Tests.Game
{
    public class WalkerTests
    {
        private readonly Walker walker = new Walker();

        [TearDown]
        public void BackToPool()
        {
            Table.Use(TableSpec.Pool);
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
                    walker.Begin(new Vector2(0.3f, -0.2f), aim);
                    Assert.That(Walker.CanStandAt(walker.Position), Is.True, $"{degrees} degrees");
                }
            }
        }

        [Test]
        public void NobodyWalksThroughTheTable()
        {
            walker.Begin(Vector2.zero, Vector2.right);
            for (int i = 0; i < 600; i++) walker.Move(new Vector2(0f, 1f), 0.02f);
            Assert.That(walker.Position.x, Is.LessThan(-0.5f));
        }

        [Test]
        public void WalkingAroundTheTableGetsToTheOtherSide()
        {
            walker.Begin(Vector2.zero, Vector2.up);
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
            walker.Begin(white, Vector2.up);
            walker.Turn(new Vector2(0f, -7f)); // at first the gaze goes over the white
            Assert.That(walker.TryGetTarget(out Vector2 target), Is.True);
            Assert.That(Vector2.Distance(target, white), Is.LessThan(0.1f));
            walker.Turn(new Vector2(0f, 90f));
            Assert.That(walker.TryGetTarget(out _), Is.False, "the ceiling is no target");
        }

        [Test]
        public void BendingDownStopsJustAboveTheRail()
        {
            walker.Begin(Vector2.zero, Vector2.up);
            walker.Bend(-1f, 10f);
            Assert.That(walker.Height, Is.InRange(0.08f, 0.15f));
            walker.Bend(1f, 10f);
            Assert.That(walker.Height, Is.GreaterThan(0.6f));
        }
    }
}
