using Billiards.Game;
using NUnit.Framework;
using UnityEngine;

namespace Billiards.Tests.Game
{
    /// <summary>Sway has to be something a player can learn: slow, repeatable, and gone with a steady hand.</summary>
    public class CueSwayTests
    {
        private const float Frame = 1f / 60f;

        [Test]
        public void ASteadyHandDoesNotSway()
        {
            Assert.That(LargestAngle(1f), Is.Zero);
        }

        [Test]
        public void ALessSteadyHandSwaysMore()
        {
            Assert.That(LargestAngle(0.4f), Is.GreaterThan(2f * LargestAngle(0.8f)));
        }

        [Test]
        public void ItIsTheSameEveryTime()
        {
            var first = new CueSway();
            var second = new CueSway();
            second.Tick(0.3f, 0.7f);
            second.Reset();
            for (int i = 0; i < 100; i++)
            {
                first.Tick(0.5f, Frame);
                second.Tick(0.5f, Frame);
            }
            Assert.That(second.Angle, Is.EqualTo(first.Angle));
        }

        [Test]
        public void ItNeverJumps()
        {
            var sway = new CueSway();
            for (int i = 0; i < 300; i++)
            {
                float before = sway.Angle;
                sway.Tick(0f, Frame);
                Assert.That(Mathf.Abs(sway.Angle - before), Is.LessThan(0.1f));
            }
        }

        private static float LargestAngle(float steadiness)
        {
            var sway = new CueSway();
            float largest = 0f;
            for (int i = 0; i < 300; i++)
            {
                sway.Tick(steadiness, Frame);
                largest = Mathf.Max(largest, Mathf.Abs(sway.Angle));
            }
            return largest;
        }
    }
}
