using System.Threading.Tasks;
using Billiards.Core;
using UnityEngine;

namespace Billiards.EditorTools
{
    /// <summary>
    /// The shared ball mesh and one texture per ball. In the ball's own space the numbers sit at +y and -y
    /// and read upright with +z up, so an unrotated ball shows its number to the top-down camera.
    /// </summary>
    public static class BallArt
    {
        // The sights view shows a ball about 360 pixels tall; these keep its outline round and its number sharp.
        public const int TextureWidth = 1024;
        public const int TextureHeight = 512;
        private const int Segments = 48;
        private const int Rings = 24;

        // Sizes as seen from straight above, relative to the ball radius.
        private const float NumberCircleRadius = 0.35f;
        private const float StripeHalfWidth = 0.6f;
        private const float CueDotRadius = 0.13f;
        private const float OneDigitHeight = 0.47f;
        private const float TwoDigitHeight = 0.38f;

        private const float TexelSize = 2f * Mathf.PI / TextureWidth;

        /// <summary>In the size of a pool ball. Snooker scales the same mesh down.</summary>
        public static void Build(MeshBuilder builder)
        {
            builder.AddGrid(Rings + 1, Segments + 1, (ring, segment) =>
            {
                var uv = new Vector2(segment / (float)Segments, ring / (float)Rings);
                Vector3 direction = Direction(uv);
                return new MeshVertex(direction * TableSpec.Pool.BallRadius, direction, uv);
            });
        }

        public static Color[] Paint(int ballId)
        {
            var pixels = new Color[TextureWidth * TextureHeight];
            Parallel.For(0, TextureHeight, y =>
            {
                for (int x = 0; x < TextureWidth; x++)
                {
                    var uv = new Vector2((x + 0.5f) / TextureWidth, (y + 0.5f) / TextureHeight);
                    Vector3 direction = Direction(uv);
                    pixels[y * TextureWidth + x] = ballId == BallSet.Cue
                        ? CueBallColor(direction)
                        : NumberedBallColor(ballId, direction);
                }
            });
            return pixels;
        }

        // Mesh and painter share this mapping. Painting by direction instead of by pixel is what
        // cancels the stretching of the equirectangular texture. The poles (+z, -z) stay plain.
        private static Vector3 Direction(Vector2 uv)
        {
            float longitude = uv.x * 2f * Mathf.PI;
            float latitude = (uv.y - 0.5f) * Mathf.PI;
            float ringRadius = Mathf.Cos(latitude);
            return new Vector3(-Mathf.Cos(longitude) * ringRadius, Mathf.Sin(longitude) * ringRadius, Mathf.Sin(latitude));
        }

        private static Color NumberedBallColor(int ballId, Vector3 direction)
        {
            Color color = Palette.BallColor(ballId);
            if (BallSet.GroupOf(ballId) == BallGroup.Stripes)
            {
                color = Color.Lerp(Palette.Ivory, color, Coverage(Mathf.Abs(direction.z) - StripeHalfWidth));
            }

            // Flatten onto the nearer number circle, as if looking straight at it.
            var onCircle = new Vector2(direction.x * Mathf.Sign(direction.y), direction.z);
            float outsideCircle = onCircle.magnitude - NumberCircleRadius;
            if (outsideCircle > TexelSize) return color;
            color = Color.Lerp(color, Palette.Ivory, Coverage(outsideCircle));

            float digitHeight = ballId < 10 ? OneDigitHeight : TwoDigitHeight;
            float outsideInk = NumberGlyphs.Distance(ballId, onCircle / digitHeight) * digitHeight;
            return Color.Lerp(color, Palette.Ink, Coverage(outsideInk));
        }

        /// <summary>Six red dots, one per axis, make the spin of the cue ball visible.</summary>
        private static Color CueBallColor(Vector3 direction)
        {
            float towardsNearestAxis = Mathf.Max(Mathf.Abs(direction.x), Mathf.Max(Mathf.Abs(direction.y), Mathf.Abs(direction.z)));
            float distance = Mathf.Sqrt(Mathf.Max(0f, 1f - towardsNearestAxis * towardsNearestAxis));
            return Color.Lerp(Palette.Ivory, Palette.BallColor(3), Coverage(distance - CueDotRadius));
        }

        /// <summary>1 inside a shape, 0 outside, with an edge one texel wide.</summary>
        private static float Coverage(float signedDistance)
        {
            return Mathf.Clamp01(0.5f - signedDistance / TexelSize);
        }
    }
}
