using UnityEngine;

namespace Billiards.Game
{
    /// <summary>
    /// The aim drifting left and right while a shot is held back. It is the same slow wave every time and never
    /// random, so releasing at the right moment is a skill that can be learned.
    /// </summary>
    internal sealed class CueSway
    {
        private const float MaxDegrees = 1.6f;
        private const float WaveSeconds = 2.4f;
        private const float FadeInSeconds = 0.6f;

        private float time;

        /// <summary>Degrees off the aimed direction.</summary>
        public float Angle { get; private set; }

        public void Reset()
        {
            time = 0f;
            Angle = 0f;
        }

        /// <param name="steadiness">1 = no sway at all, 0 = hardly playable.</param>
        public void Tick(float steadiness, float deltaTime)
        {
            time += deltaTime;
            float wave = Mathf.Sin(time * 2f * Mathf.PI / WaveSeconds);
            Angle = MaxDegrees * (1f - steadiness) * Mathf.Clamp01(time / FadeInSeconds) * wave;
        }

        public Vector2 Apply(Vector2 direction)
        {
            float radians = Angle * Mathf.Deg2Rad;
            float cos = Mathf.Cos(radians);
            float sin = Mathf.Sin(radians);
            return new Vector2(direction.x * cos - direction.y * sin, direction.x * sin + direction.y * cos);
        }
    }
}
