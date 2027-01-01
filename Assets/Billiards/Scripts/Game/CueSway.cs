using UnityEngine;

namespace Billiards.Game
{
    /// <summary>
    /// What an unsteady hand does while a shot is held back: the aim drifts left and right, and the tip wanders
    /// on the cue ball. These are the same slow waves every time and never random, so releasing at the right
    /// moment is a skill that can be learned.
    /// </summary>
    internal sealed class CueSway
    {
        private const float MaxDegrees = 1.6f;
        private const float WaveSeconds = 2.4f;

        // In units of CueStrike.TipOffset. Close to the edge of a safe hit this is what makes the tip slip.
        private const float MaxTipWander = 0.3f;
        private const float WanderSeconds = 3.1f;

        private const float FadeInSeconds = 0.6f;

        private float time;

        /// <summary>Degrees off the aimed direction.</summary>
        public float Angle { get; private set; }

        public Vector2 TipWander { get; private set; }

        /// <summary>The furthest the tip can wander with this steadiness.</summary>
        public static float WanderOf(float steadiness)
        {
            return MaxTipWander * (1f - steadiness);
        }

        public void Reset()
        {
            time = 0f;
            Angle = 0f;
            TipWander = Vector2.zero;
        }

        /// <param name="steadiness">1 = no sway at all, 0 = hardly playable.</param>
        public void Tick(float steadiness, float deltaTime)
        {
            time += deltaTime;
            float fadeIn = Mathf.Clamp01(time / FadeInSeconds);
            Angle = MaxDegrees * (1f - steadiness) * fadeIn * Mathf.Sin(PhaseOf(WaveSeconds));

            float circle = PhaseOf(WanderSeconds);
            TipWander = new Vector2(Mathf.Cos(circle), Mathf.Sin(circle)) * (WanderOf(steadiness) * fadeIn);
        }

        public Vector2 Apply(Vector2 direction)
        {
            float radians = Angle * Mathf.Deg2Rad;
            float cos = Mathf.Cos(radians);
            float sin = Mathf.Sin(radians);
            return new Vector2(direction.x * cos - direction.y * sin, direction.x * sin + direction.y * cos);
        }

        private float PhaseOf(float period)
        {
            return time * 2f * Mathf.PI / period;
        }
    }
}
