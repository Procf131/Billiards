using Billiards.Core;
using UnityEngine;

namespace Billiards.Game
{
    /// <summary>The tip slipping off the ball because it hit too far from the centre.</summary>
    internal static class Miscue
    {
        // In units of CueStrike.TipOffset: up to 1 the chalk always holds.
        private const float SafeOffset = 1f;
        private const float HopelessOffset = 1.4f;

        private const float SpeedLeft = 0.35f;
        private const float SpinLeft = 0.3f;
        private const float MinDeflection = 6f;
        private const float MaxDeflection = 14f;

        /// <summary>0 = safe, 1 = certain to slip.</summary>
        public static float RiskOf(Vector2 tipOffset)
        {
            return Mathf.InverseLerp(SafeOffset, HopelessOffset, tipOffset.magnitude);
        }

        /// <summary>What is left of a stroke that slipped: slow, little spin, and pushed away from the side that was hit.</summary>
        public static CueStrike Slip(CueStrike strike, System.Random random)
        {
            float degrees = Mathf.Lerp(MinDeflection, MaxDeflection, (float)random.NextDouble());
            if (strike.TipOffset.x < 0f) degrees = -degrees;

            float radians = degrees * Mathf.Deg2Rad;
            var left = new Vector2(-strike.Direction.y, strike.Direction.x);
            strike.Direction = strike.Direction * Mathf.Cos(radians) + left * Mathf.Sin(radians);
            strike.Speed *= SpeedLeft;
            strike.TipOffset *= SpinLeft;
            return strike;
        }
    }
}
