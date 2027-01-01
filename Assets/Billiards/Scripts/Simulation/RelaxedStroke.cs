using UnityEngine;

namespace Billiards.Simulation
{
    /// <summary>
    /// What a raised cue means in relaxed play. People and the computer both ask here. With realistic cueing
    /// StanceJudge has its own, stricter limits and the full angle always counts.
    /// </summary>
    public static class RelaxedStroke
    {
        // In degrees: full power up to the first angle, the least from the second one on.
        private const float FreeSwing = 10f;
        private const float Steep = 50f;
        private const float PowerWhenSteep = 0.6f; // leaves enough for a jump over a whole ball

        // The cue is never quite level. Up to here that is only for the eye, above it something is in the way.
        private const float HarmlessElevation = 8f;

        /// <summary>Hardest possible shot, 0..1 of full power.</summary>
        public static float MaxPower(float elevation)
        {
            return Mathf.Lerp(1f, PowerWhenSteep, Mathf.InverseLerp(FreeSwing, Steep, elevation));
        }

        /// <summary>
        /// The angle for CueStrike.Elevation. Side spin must not bend every ordinary shot, but over a ball or a
        /// close rail the forced angle counts: draw dies and the cue ball can hop.
        /// </summary>
        /// <param name="forced">What the stance needs, in degrees.</param>
        /// <param name="raisedBy">What the player adds.</param>
        public static float StrikeElevation(float forced, float raisedBy)
        {
            return forced > HarmlessElevation ? forced + raisedBy : raisedBy;
        }
    }
}
