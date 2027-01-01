using Billiards.Core;
using UnityEngine;

namespace Billiards.Simulation
{
    /// <summary>
    /// Exact "when do they touch?" tests for a ball moving in a straight line.
    /// The simulation and the aim line both use these, so the aim line cannot lie.
    /// </summary>
    internal static class Sweep
    {
        // Contacts closing slower than this are resting contacts. Without it, rounding noise
        // would make two touching balls "hit" each other forever.
        private const float MinClosingSpeed = 1e-4f;

        /// <summary>When does a point starting at <paramref name="offset"/> from a circle's centre reach the circle?</summary>
        public static bool ToCircle(Vector2 offset, Vector2 velocity, float radius, out float time)
        {
            time = 0f;
            float closing = -Vector2.Dot(offset, velocity);
            if (!(closing > MinClosingSpeed * radius)) return false; // written so that NaN meets nothing

            // Solves |offset + velocity * time| = radius. Written with the miss distance (cross product)
            // instead of the textbook b^2 - 4ac because that stays precise over long distances.
            float speedSqr = velocity.sqrMagnitude;
            float miss = offset.x * velocity.y - offset.y * velocity.x;
            float discriminant = radius * radius * speedSqr - miss * miss;
            if (discriminant <= 0f) return false;

            time = Mathf.Max(0f, (closing - Mathf.Sqrt(discriminant)) / speedSqr);
            return true;
        }

        /// <summary>The same in three dimensions, for balls that jump.</summary>
        public static bool ToSphere(Vector3 offset, Vector3 velocity, float radius, out float time)
        {
            time = 0f;
            float closing = -Vector3.Dot(offset, velocity);
            if (!(closing > MinClosingSpeed * radius)) return false; // written so that NaN meets nothing

            float speedSqr = velocity.sqrMagnitude;
            float discriminant = radius * radius * speedSqr - Vector3.Cross(offset, velocity).sqrMagnitude;
            if (discriminant <= 0f) return false;

            time = Mathf.Max(0f, (closing - Mathf.Sqrt(discriminant)) / speedSqr);
            return true;
        }

        /// <summary>When does a ball touch the flat face of a cushion? The ends of the face are not included.</summary>
        public static bool ToFace(Vector2 position, Vector2 velocity, in CushionSegment face, out float time)
        {
            time = 0f;
            float height = Vector2.Dot(position - face.A, face.Normal);
            float closing = -Vector2.Dot(velocity, face.Normal);
            if (height <= 0f || closing <= MinClosingSpeed) return false;

            time = Mathf.Max(0f, (height - Table.Spec.BallRadius) / closing);
            Vector2 edge = face.B - face.A;
            float along = Vector2.Dot(position + velocity * time - face.A, edge);
            return along >= 0f && along <= edge.sqrMagnitude;
        }
    }
}
