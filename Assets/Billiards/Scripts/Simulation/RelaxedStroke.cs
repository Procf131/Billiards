using UnityEngine;

namespace Billiards.Simulation
{
    /// <summary>
    /// What a raised cue means in relaxed play. People and the computer both ask here. It keeps the cue ball on the
    /// table; with realistic cueing StanceJudge has its own limits, the full angle always counts and a ball can fly.
    /// </summary>
    public static class RelaxedStroke
    {
        /// <summary>
        /// Angle of the cue in degrees, and the power that is left. A raised cue drives the cue ball into the cloth
        /// and makes it jump, so these are measured: a full pull at 30 to 45 degrees clears a ball 18 to 25 cm ahead
        /// and lands on the table. Only a little harder, and most shots end on the floor.
        /// </summary>
        private static readonly Vector2[] PowerByAngle =
        {
            new Vector2(4f, 1f), new Vector2(8f, 0.8f), new Vector2(15f, 0.55f), new Vector2(30f, 0.55f), new Vector2(45f, 0.5f)
        };

        // The cue is never quite level. Up to here that is only for the eye, above it something is in the way.
        private const float HarmlessElevation = 8f;

        /// <summary>Hardest possible shot, 0..1 of full power.</summary>
        public static float MaxPower(float elevation)
        {
            float power = PowerByAngle[0].y;
            for (int i = 1; i < PowerByAngle.Length; i++)
            {
                Vector2 from = PowerByAngle[i - 1];
                Vector2 to = PowerByAngle[i];
                if (elevation > from.x) power = Mathf.Lerp(from.y, to.y, Mathf.InverseLerp(from.x, to.x, elevation));
            }
            return power;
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
