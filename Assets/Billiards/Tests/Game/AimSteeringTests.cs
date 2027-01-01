using Billiards.Game;
using NUnit.Framework;
using UnityEngine;
using static Billiards.Tests.Game.Tables;

namespace Billiards.Tests.Game
{
    /// <summary>The cue follows the mouse, but it never jumps.</summary>
    public class AimSteeringTests
    {
        private AimSteering steering;

        [SetUp]
        public void AimAtTheMouse()
        {
            steering = new AimSteering();
            steering.Begin(Vector2.right);
            steering.FollowMouse(At(30f), 1f, 0f);
        }

        [Test]
        public void ANewTurnPointsAtTheMouseAtOnce()
        {
            AssertAimsAt(30f);
        }

        [Test]
        public void FineAimMovesTenTimesSlower()
        {
            steering.FollowMouse(At(40f), 0.1f, 0f);
            AssertAimsAt(31f);
        }

        [Test]
        public void LettingGoOfFineAimDoesNotMoveTheCue()
        {
            steering.FollowMouse(At(40f), 0.1f, 0f);
            steering.FollowMouse(At(40f), 1f, 0f);
            AssertAimsAt(31f);
        }

        [Test]
        public void AfterFineAimTheCueCatchesUpWhileTheMouseMoves()
        {
            steering.FollowMouse(At(40f), 0.1f, 0f);
            for (int i = 0; i < 30; i++) steering.FollowMouse(At(40f), 1f, 0.2f);
            AssertAimsAt(40f);
        }

        [Test]
        public void ComingBackFromTheOtherViewKeepsTheAim()
        {
            steering.Turn(-20f);
            steering.FollowMouse(At(170f), 1f, 1f);
            AssertAimsAt(10f);
        }

        private void AssertAimsAt(float degrees)
        {
            Assert.That(Vector2.Angle(steering.Direction, At(degrees)), Is.LessThan(0.1f));
        }
    }
}
