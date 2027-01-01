using Billiards.Core;
using UnityEngine;

namespace Billiards.EditorTools
{
    /// <summary>
    /// The light of the wall lamps and the pictures. Both are shown as emission, so they look softly lit
    /// without a single real light in the room.
    /// </summary>
    public static class WallTextures
    {
        public const int LightWidth = 128;
        public const int PrintsWidth = PrintWidth * Prints;
        public const int Prints = 3;
        public const float PrintAspect = PrintWidth / (float)PrintHeight;

        private const int LightHeight = 256;
        private const int PrintWidth = 384;
        private const int PrintHeight = 256;

        /// <summary>Roughly the width of a wall bay in metres; only the shape of the pool depends on it.</summary>
        private const float BayWidth = 1.84f;

        /// <summary>One lamp's pool of light on the wall, black where it doesn't reach.</summary>
        public static Color[] PaintLight()
        {
            return Paint(LightWidth, LightHeight, (u, v) =>
            {
                float right = (u - 0.5f) * BayWidth;
                float up = (v * WallArt.PaintedHeight - WallArt.LightPoolHeight) * 0.75f;
                float falloff = Mathf.Pow(1f + (right * right + up * up) / 0.09f, -1.4f);
                Color light = Palette.LampLight * (Mathf.Max(0f, falloff - 0.03f) * 0.18f);
                return Opaque((light * Color.Lerp(Palette.Cushion, Palette.Brass, 0.85f)).gamma);
            });
        }

        public static Vector2 PrintUv(int print, float right, float up) => new Vector2((print + right) / Prints, up);

        public static Color[] PaintPrints()
        {
            return Paint(PrintsWidth, PrintHeight, (u, v) =>
            {
                int print = Mathf.Min((int)(u * Prints), Prints - 1);
                var point = new Vector2((u * Prints - print - 0.5f) * PrintAspect, v - 0.5f);
                float light = 0.55f + 0.45f * Mathf.Clamp01(1f - (point - new Vector2(0f, 0.45f)).magnitude * 0.9f);
                return Opaque(PrintColor(print, point) * light);
            });
        }

        /// <param name="p">Position on the picture: 1 high, centre at zero.</param>
        private static Color PrintColor(int print, Vector2 p)
        {
            const float mat = 0.08f;
            if (Mathf.Abs(p.x) > PrintAspect * 0.5f - mat || Mathf.Abs(p.y) > 0.5f - mat) return Palette.Ivory * 0.75f;
            switch (print)
            {
                case 0: return Rack(p);
                case 1: return TwoBalls(p);
                default: return CueAndBall(p);
            }
        }

        /// <summary>A racked triangle seen from above.</summary>
        private static Color Rack(Vector2 p)
        {
            const float radius = 0.062f;
            Color color = Palette.Cushion * 0.8f;
            int ball = 1;
            for (int row = 0; row < 5; row++)
            {
                for (int i = 0; i <= row; i++, ball++)
                {
                    var center = new Vector2((i - row * 0.5f) * radius * 2f, 0.22f - row * radius * 1.75f);
                    color = OverBall(color, p, center, radius * 0.94f, Palette.BallColor(ball));
                }
            }
            return color;
        }

        private static Color TwoBalls(Vector2 p)
        {
            Color color = OverBall(Palette.WoodDark, p, new Vector2(-0.16f, 0.06f), 0.25f, Palette.BallColor(3));
            return OverBall(color, p, new Vector2(0.2f, -0.12f), 0.18f, Palette.Ivory);
        }

        private static Color CueAndBall(Vector2 p)
        {
            var along = new Vector2(0.82f, 0.57f);
            float distance = Mathf.Abs(Vector2.Dot(p - new Vector2(0.06f, 0f), Vector2.Perpendicular(along)));
            Color color = Color.Lerp(Palette.Cloth, Palette.Cushion, p.y + 0.5f);
            if (Vector2.Dot(p, along) > -0.1f) color = Color.Lerp(Palette.Brass, color, Coverage(distance - 0.013f));
            return OverBall(color, p, new Vector2(-0.2f, -0.13f), 0.13f, Palette.BallColor(1));
        }

        /// <summary>A disc, brighter towards the upper left, so it reads as a ball.</summary>
        private static Color OverBall(Color background, Vector2 p, Vector2 center, float radius, Color ball)
        {
            Vector2 local = (p - center) / radius;
            float shade = 1.05f - 0.35f * (local - new Vector2(-0.4f, 0.4f)).magnitude;
            return Color.Lerp(ball * shade, background, Coverage((local.magnitude - 1f) * radius));
        }

        /// <summary>0 inside a shape, 1 outside, with a soft edge of about one pixel.</summary>
        private static float Coverage(float signedDistance) => Mathf.Clamp01(signedDistance * PrintHeight + 0.5f);

        private static Color Opaque(Color color) => new Color(color.r, color.g, color.b, 1f);

        private static Color[] Paint(int width, int height, System.Func<float, float, Color> colorAt)
        {
            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++) pixels[y * width + x] = colorAt((x + 0.5f) / width, (y + 0.5f) / height);
            }
            return pixels;
        }
    }
}
