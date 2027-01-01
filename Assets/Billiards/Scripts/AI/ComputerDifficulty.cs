using System;
using UnityEngine;

namespace Billiards.AI
{
    /// <summary>How good the computer is. It always knows what it wants; the stroke is where it slips.</summary>
    [Serializable]
    public struct ComputerDifficulty
    {
        [Tooltip("Standard deviation of the aim, in degrees. 0 never misses, 1 is a beginner.")]
        [Range(0f, 2f)] public float AimErrorDegrees;

        [Tooltip("Standard deviation of the shot power, in percent.")]
        [Range(0f, 30f)] public float PowerErrorPercent;

        [Tooltip("How many pots are tried out in the simulation before choosing.")]
        [Range(1, 20)] public int SimulatedCandidates;

        /// <summary>
        /// Measured by self-play: pots about 7 of 10 attempts and wins about 7 of 10 racks against a simulated
        /// beginner (1 degree aim error, 15 % power error).
        /// </summary>
        public static ComputerDifficulty Default => new ComputerDifficulty
        {
            AimErrorDegrees = 0.6f,
            PowerErrorPercent = 5f,
            SimulatedCandidates = 10
        };

        /// <summary>
        /// The distances are twice as long and the pockets tighter, so the hand that is good enough for pool
        /// would pot next to nothing. This one belongs to a club player.
        /// </summary>
        public static ComputerDifficulty Snooker => new ComputerDifficulty
        {
            AimErrorDegrees = 0.15f,
            PowerErrorPercent = 4f,
            SimulatedCandidates = 8
        };

        /// <summary>Same random sequence, same mistakes.</summary>
        public ShotCandidate AddError(ShotCandidate shot, System.Random random)
        {
            shot.Direction = ShotGeometry.Rotate(shot.Direction, Gaussian(random) * AimErrorDegrees * shot.ErrorScale);
            shot.Power01 = Mathf.Clamp01(shot.Power01 * (1f + Gaussian(random) * PowerErrorPercent * 0.01f));
            return shot;
        }

        // Box-Muller: turns two uniform numbers into one bell-curve number (mean 0, deviation 1).
        private static float Gaussian(System.Random random)
        {
            double radius = Math.Sqrt(-2.0 * Math.Log(1.0 - random.NextDouble()));
            return (float)(radius * Math.Cos(2.0 * Math.PI * random.NextDouble()));
        }
    }
}
