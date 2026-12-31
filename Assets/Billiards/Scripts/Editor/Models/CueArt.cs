using Billiards.Core;
using UnityEngine;

namespace Billiards.EditorTools
{
    /// <summary>
    /// The cue: tip at the origin, butt towards -z, so transform.forward is the shot direction.
    /// One list of parts drives both the shape and the texture, which is simply wrapped around the cue.
    /// </summary>
    public static class CueArt
    {
        public const float Length = 1.45f;
        public const int TextureWidth = 128;

        private const int TextureHeight = 2048;
        private const int Sides = 24;

        private readonly struct Part
        {
            public readonly Color Color;
            public readonly float Smoothness;

            /// <summary>How strongly lengthwise fibres change the colour.</summary>
            public readonly float Grain;

            /// <summary>Points as (radius, distance from the tip) in metres.</summary>
            public readonly Vector2[] Profile;

            public Part(Color color, float smoothness, float grain, params (float radius, float distance)[] points)
            {
                Color = color;
                Smoothness = smoothness;
                Grain = grain;
                Profile = System.Array.ConvertAll(points, p => new Vector2(p.radius, p.distance));
            }

            public float End => Profile[Profile.Length - 1].y;
        }

        // Tip and ferrule are true to size. The rest tapers more than a real cue, so that it looks solid in the
        // low view, where the camera sees only the first third of it.
        private static readonly Part[] Parts =
        {
            new Part(Chalk, 0.05f, 0.25f, (0f, 0f), (0.0034f, 0.0007f), (0.0055f, 0.0024f), (0.0063f, 0.0046f), (0.0064f, 0.0165f)),
            new Part(Color.Lerp(Palette.Ivory, Color.white, 0.8f), 0.75f, 0f, (0.0066f, 0.0165f), (0.0067f, 0.042f)),
            new Part(Maple, 0.62f, 0.42f, (0.0067f, 0.042f), (0.0098f, 0.36f), (0.0132f, 0.72f)),
            new Part(Palette.Brass, 0.75f, 0f, (0.0132f, 0.72f), (0.0138f, 0.722f), (0.0138f, 0.734f), (0.0134f, 0.736f)),
            new Part(Palette.Wood, 0.75f, 0.8f, (0.0134f, 0.736f), (0.0152f, 0.98f)),
            new Part(Palette.Ivory, 0.7f, 0f, (0.0153f, 0.98f), (0.0153f, 0.985f)),
            new Part(Palette.Room * 1.3f, 0.2f, 0.9f, (0.0154f, 0.985f), (0.0168f, 1.27f)),
            new Part(Palette.Ivory, 0.7f, 0f, (0.0168f, 1.27f), (0.0168f, 1.275f)),
            new Part(Palette.Wood, 0.75f, 0.8f, (0.0168f, 1.275f), (0.0176f, 1.405f)),
            new Part(Palette.Brass, 0.75f, 0f, (0.0176f, 1.405f), (0.018f, 1.407f), (0.018f, 1.417f), (0.0176f, 1.419f)),
            new Part(Palette.Ink, 0.25f, 0f, (0.0174f, 1.419f), (0.0174f, 1.44f), (0.0145f, 1.447f), (0.007f, 1.4497f), (0f, Length))
        };

        private static Color Chalk => Color.Lerp(Palette.BallColor(2), Palette.ClothLine, 0.2f) * 1.1f;
        private static Color Maple => Color.Lerp(Palette.Ivory, Palette.Brass, 0.5f) * 0.72f;

        public static void Build(MeshBuilder builder)
        {
            foreach (Part part in Parts)
            {
                builder.AddLathe(Vector3.zero, Vector3.back, part.Profile, Sides,
                    (around, row) => new Vector2(around, part.Profile[row].y / Length));
            }
        }

        /// <summary>The unrolled surface: u runs around the cue, v from the tip to the butt. Alpha is the smoothness.</summary>
        public static Color[] Paint()
        {
            var pixels = new Color[TextureWidth * TextureHeight];
            for (int y = 0; y < TextureHeight; y++)
            {
                float v = (y + 0.5f) / TextureHeight;
                Part part = System.Array.Find(Parts, p => p.End >= v * Length);
                for (int x = 0; x < TextureWidth; x++)
                {
                    Color color = part.Color * (1f + part.Grain * Fibres((x + 0.5f) / TextureWidth, v));
                    color.a = part.Smoothness;
                    pixels[y * TextureWidth + x] = color;
                }
            }
            return pixels;
        }

        /// <summary>Long thin fibres over broad, soft bands; between about -0.5 and 0.5.</summary>
        private static float Fibres(float u, float v)
        {
            float fine = TileNoise.Value(u * 40f, v * 50f, 40, 50) - 0.5f;
            float broad = TileNoise.Value(u * 9f, v * 14f, 9, 14) - 0.5f;
            return fine * 0.55f + broad * 0.45f;
        }
    }
}
