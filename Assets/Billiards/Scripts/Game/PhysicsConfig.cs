using Billiards.Core;
using UnityEngine;

namespace Billiards.Game
{
    /// <summary>Tuning asset for ball physics and shot strength. Edits apply immediately in Play mode.</summary>
    [CreateAssetMenu(menuName = "Billiards/Physics Config", fileName = "PhysicsConfig")]
    public sealed class PhysicsConfig : ScriptableObject
    {
        [SerializeField] private PhysicsParams parameters = PhysicsParams.Default;
        [Tooltip("Used in matches with realistic cueing.")]
        [SerializeField] private PhysicsParams realistic = PhysicsParams.Realistic;

        [Header("Shot strength, m/s")]
        [SerializeField, Min(0.05f)] private float minShotSpeed = 0.25f;
        [SerializeField, Min(0.05f)] private float maxShotSpeed = 10f;
        [Tooltip("1 = linear. Higher values give finer control over soft shots; at 1.8 half power is about 3 m/s.")]
        [SerializeField, Min(1f)] private float powerExponent = 1.8f;

        public float MaxShotSpeed => maxShotSpeed;

        public PhysicsParams ParametersFor(bool realisticCue)
        {
            return realisticCue ? realistic : parameters;
        }

        public float ShotSpeed(float power01)
        {
            return Mathf.Lerp(minShotSpeed, maxShotSpeed, Mathf.Pow(Mathf.Clamp01(power01), powerExponent));
        }
    }
}
