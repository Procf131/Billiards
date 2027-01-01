using UnityEngine;

namespace Billiards.EditorTools
{
    /// <summary>The mechanical bridge: a brass cross on a long stick that lies on the cloth beside the cue.</summary>
    public static class RestArt
    {
        public const float CueHeight = 0.056f;

        public static void Build(MeshBuilder builder)
        {
            // The cue rests in the upper V of the cross; the lower two arms stand on the cloth.
            const float middle = 0.041f;
            const float bar = 0.0042f;
            var center = new Vector3(0f, middle, 0f);
            foreach (float side in new[] { -1f, 1f })
            {
                Vector3 up = new Vector3(side, 1f, 0f).normalized;
                AddRod(builder, center - up * ((middle - bar) * Mathf.Sqrt(2f)), center + up * 0.044f, bar, bar, Swatch.Brass);
            }

            Vector3 socket = new Vector3(0.012f, 0.031f, -0.06f);
            AddRod(builder, center, socket, 0.0055f, 0.007f, Swatch.Brass);
            AddRod(builder, socket, new Vector3(0.16f, 0.012f, -0.75f), 0.0085f, 0.012f, Swatch.Butt);
        }

        /// <summary>A tapered rod with slightly rounded ends.</summary>
        private static void AddRod(MeshBuilder builder, Vector3 from, Vector3 to, float startRadius, float endRadius, Swatch swatch)
        {
            float length = (to - from).magnitude;
            Vector2[] profile =
            {
                new Vector2(0f, -startRadius * 0.6f), new Vector2(startRadius * 0.8f, -startRadius * 0.4f), new Vector2(startRadius, startRadius * 0.4f),
                new Vector2(endRadius, length - endRadius * 0.4f), new Vector2(endRadius * 0.8f, length + endRadius * 0.4f), new Vector2(0f, length + endRadius * 0.6f)
            };
            builder.AddLathe(from, (to - from) / length, profile, 12, true, swatch);
        }
    }
}
