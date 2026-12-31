using Billiards.Core;
using UnityEngine;

namespace Billiards.EditorTools
{
    public enum Swatch
    {
        PocketWall,
        Leather,
        Casting,
        Brass,
        Ivory,
        ClothLine,
        Chalk,
        Maple,
        Butt,
        Wrap,
        Rubber,
        WallPaint,
        Ceiling,
        LampShade,
        LampGlow,
        NeonGlow,
        PictureGround,
        PictureRed,
        PictureTeal
    }

    /// <summary>
    /// One small texture that holds every plain-coloured surface as a horizontal band, so pockets, sights,
    /// the cue and most of the room share a single material. Alpha stores the smoothness.
    /// </summary>
    public static class TrimSheet
    {
        public const int Width = 128;
        public const int Height = Bands * BandHeight;

        private const int Bands = 32;
        private const int BandHeight = 8;

        /// <param name="along">0..1 across the band, from its first to its second colour.</param>
        public static Vector2 Uv(Swatch swatch, float around, float along)
        {
            // Staying half a texel inside the band stops bilinear filtering from picking up a neighbour.
            float texel = Mathf.Lerp(0.5f, BandHeight - 0.5f, along);
            return new Vector2(around, ((int)swatch * BandHeight + texel) / Height);
        }

        public static Color[] Paint()
        {
            var pixels = new Color[Width * Height];
            Color leather = Color.Lerp(Palette.PocketBlack, Palette.WoodDark, 0.3f);
            PaintBand(pixels, Swatch.PocketWall, leather, Shade(Palette.PocketBlack, 0.1f), 0f);
            PaintBand(pixels, Swatch.Leather, leather, leather, 0.35f, 0.15f);
            PaintBand(pixels, Swatch.Casting, Shade(Palette.Room, 1.5f), Shade(Palette.Room, 1.5f), 0.82f);
            PaintBand(pixels, Swatch.Brass, Palette.Brass, Palette.Brass, 0.75f);
            PaintBand(pixels, Swatch.Ivory, Palette.Ivory, Palette.Ivory, 0.7f);
            Color line = Color.Lerp(Palette.Cloth, Palette.ClothLine, 0.65f);
            PaintBand(pixels, Swatch.ClothLine, line, line, 0f);
            PaintBand(pixels, Swatch.Chalk, Palette.ClothLine, Color.Lerp(Palette.BallColor(2), Palette.ClothLine, 0.35f), 0.05f, 0.15f);
            Color maple = Color.Lerp(Palette.Ivory, Palette.Brass, 0.45f);
            PaintBand(pixels, Swatch.Maple, maple, Shade(maple, 0.9f), 0.6f, 0.12f);
            PaintBand(pixels, Swatch.Butt, Palette.Wood, Palette.WoodDark, 0.75f, 0.35f);
            PaintBand(pixels, Swatch.Wrap, Shade(Palette.Room, 1.3f), Shade(Palette.Room, 1.3f), 0.15f, 0.5f);
            PaintBand(pixels, Swatch.Rubber, Palette.Ink, Palette.Ink, 0.25f);
            PaintBand(pixels, Swatch.WallPaint, Shade(Palette.Cushion, 0.5f), Shade(Palette.Cushion, 0.3f), 0.1f);
            PaintBand(pixels, Swatch.Ceiling, Palette.Room, Palette.Room, 0f);
            PaintBand(pixels, Swatch.LampShade, Shade(Palette.Cushion, 0.6f), Shade(Palette.Cushion, 0.6f), 0.7f);
            PaintBand(pixels, Swatch.LampGlow, Palette.LampLight, Palette.LampLight, 0f);
            PaintBand(pixels, Swatch.NeonGlow, Shade(Palette.Brass, 0.75f), Shade(Palette.Brass, 0.75f), 0f);
            PaintBand(pixels, Swatch.PictureGround, Shade(Palette.WoodDark, 0.8f), Shade(Palette.WoodDark, 0.8f), 0.3f);
            PaintBand(pixels, Swatch.PictureRed, Shade(Palette.Danger, 0.75f), Shade(Palette.Danger, 0.75f), 0.3f);
            PaintBand(pixels, Swatch.PictureTeal, Shade(Palette.Cloth, 0.6f), Shade(Palette.Cloth, 0.6f), 0.3f);
            return pixels;
        }

        private static void PaintBand(Color[] pixels, Swatch swatch, Color from, Color to, float smoothness, float streaks = 0f)
        {
            for (int y = 0; y < BandHeight; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    float streak = TileNoise.Value(x / (float)Width * 32f, (int)swatch, 32, Bands) - 0.5f;
                    Color color = Shade(Color.Lerp(from, to, y / (BandHeight - 1f)), 1f + streak * streaks * 2f);
                    color.a = smoothness;
                    pixels[((int)swatch * BandHeight + y) * Width + x] = color;
                }
            }
        }

        private static Color Shade(Color color, float brightness)
        {
            return new Color(color.r * brightness, color.g * brightness, color.b * brightness);
        }
    }
}
