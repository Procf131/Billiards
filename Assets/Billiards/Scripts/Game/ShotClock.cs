using Billiards.Core;
using UnityEngine;

namespace Billiards.Game
{
    /// <summary>
    /// How fast the balls run on screen. The physics steps stay the same, there are only more of them per frame,
    /// so the result of a shot never depends on the speed.
    /// </summary>
    internal sealed class ShotClock
    {
        private const float Fast = 2f;
        private const float Blitz = 3.5f;
        private const float Hurry = 4f; // while the mouse button is held
        private const float SkipRoll = 12f; // Blitz: the last slow roll is no fun to wait for
        private const float SlowRoll = 0.3f; // m/s

        private const float SlowMotion = 0.25f;
        private const float SlowMotionAfter = 0.5f; // seconds it goes on after the moment itself

        private const float ChangeRate = 9f; // soft changes, so that it looks like hurrying and not like a jump

        private float slowMotionLeft;
        private bool isStarting;

        /// <summary>1 = real time.</summary>
        public float Factor { get; private set; } = 1f;

        public void Reset()
        {
            Factor = 1f;
            slowMotionLeft = 0f;
            isStarting = true;
        }

        /// <param name="hasHit">The cue ball has hit something. Up to there nothing is skipped.</param>
        /// <param name="fastestBall">In m/s.</param>
        /// <param name="isGreatMoment">Worth slow motion, whatever the game speed.</param>
        public void Tick(GameSpeed speed, bool hasHit, float fastestBall, bool isHurried, bool isGreatMoment, float deltaTime)
        {
            slowMotionLeft = isGreatMoment ? SlowMotionAfter : slowMotionLeft - deltaTime;
            float wanted = FactorOf(speed, hasHit ? fastestBall : float.MaxValue);
            if (isStarting) Factor = wanted; // a shot that gets faster on the way looks like a mistake
            isStarting = false;
            if (isHurried) wanted = Mathf.Max(wanted, speed == GameSpeed.Blitz ? SkipRoll : Hurry);
            if (slowMotionLeft > 0f) wanted = SlowMotion;
            Factor = Mathf.Lerp(Factor, wanted, 1f - Mathf.Exp(-ChangeRate * deltaTime));
        }

        /// <summary>How much quicker the camera moves between shots.</summary>
        public static float CameraPace(GameSpeed speed)
        {
            switch (speed)
            {
                case GameSpeed.Fast: return 1.5f;
                case GameSpeed.Blitz: return 2.5f;
                default: return 1f;
            }
        }

        private static float FactorOf(GameSpeed speed, float fastestBall)
        {
            switch (speed)
            {
                case GameSpeed.Fast: return Fast;
                case GameSpeed.Blitz: return fastestBall < SlowRoll ? SkipRoll : Blitz;
                default: return 1f;
            }
        }
    }
}
