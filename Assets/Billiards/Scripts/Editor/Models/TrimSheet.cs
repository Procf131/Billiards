using Billiards.Core;
using UnityEngine;

namespace Billiards.EditorTools
{
    public enum Swatch
    {
        PocketWall,
        Leather,
        Casting,
        PocketPlate,
        Brass,
        Ivory,
        ClothLine,
        Butt,
        Rubber,
        Upholstery,
        Iron,
        Ceiling,
        LampShade,
        LampGlow,
        NeonGlow,
        WallLampGlow,
        GloveTrim,
        GloveSeam,
        GloveCuff,
        Nail,
        Sleeve
    }

    /// <summary>
    /// One small texture that holds every plain-coloured surface as a horizontal band, so pockets, sights
    /// and most of the room share a single texture. Alpha stores the smoothness.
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
            PaintBand(pixels, Swatch.PocketWall, leather, Color.black, 0f);
            PaintBand(pixels, Swatch.Leather, leather, leather, 0.35f, 0.15f);
            Color bronze = Color.Lerp(Color.Lerp(Palette.PocketBlack, Palette.Brass, 0.07f), Palette.Ivory, 0.13f);
            PaintBand(pixels, Swatch.Casting, bronze, Shade(bronze, 1.7f), 0.66f);
            Color tan = Color.Lerp(Palette.WoodDark, Palette.Ivory, 0.33f);
            PaintBand(pixels, Swatch.PocketPlate, tan, Shade(tan, 1.35f), 0.45f, 0.05f);
            PaintBand(pixels, Swatch.Brass, Palette.Brass, Palette.Brass, 0.75f);
            PaintBand(pixels, Swatch.Ivory, Palette.Ivory, Palette.Ivory, 0.7f);
            Color line = Shade(Color.Lerp(Palette.ClothLine, Palette.Ivory, 0.5f), 0.8f); // pale enough for every cloth colour
            PaintBand(pixels, Swatch.ClothLine, line, line, 0f);
            PaintBand(pixels, Swatch.Butt, Palette.Wood, Palette.WoodDark, 0.75f, 0.35f);
            PaintBand(pixels, Swatch.Rubber, Palette.Ink, Palette.Ink, 0.25f);
            PaintBand(pixels, Swatch.Upholstery, Palette.Cloth, Palette.Cloth, 0f, 0.1f);
            PaintBand(pixels, Swatch.Iron, Shade(Palette.Room, 2.6f), Shade(Palette.Room, 2.6f), 0f);
            PaintBand(pixels, Swatch.Ceiling, Palette.Room, Palette.Room, 0f);
            PaintBand(pixels, Swatch.LampShade, Shade(Palette.Cushion, 0.6f), Shade(Palette.Cushion, 0.6f), 0.7f);
            PaintBand(pixels, Swatch.LampGlow, Palette.LampLight, Palette.LampLight, 0f);
            PaintBand(pixels, Swatch.NeonGlow, Shade(Palette.Brass, 0.75f), Shade(Palette.Brass, 0.75f), 0f);
            PaintBand(pixels, Swatch.WallLampGlow, Shade(Palette.LampLight, 0.33f), Shade(Palette.LampLight, 0.2f), 0f);
            PaintBand(pixels, Swatch.GloveTrim, Palette.Cloth, Palette.Cloth, 0.2f);
            PaintBand(pixels, Swatch.GloveSeam, Shade(Palette.Room, 4.5f), Shade(Palette.Room, 4.5f), 0f);
            PaintBand(pixels, Swatch.GloveCuff, Shade(Palette.Room, 1.8f), Shade(Palette.Room, 1.8f), 0f);
            var nail = new Color(0.86f, 0.66f, 0.56f);
            PaintBand(pixels, Swatch.Nail, nail, Shade(nail, 1.12f), 0.55f);
            var sleeve = new Color(0.085f, 0.1f, 0.15f);
            PaintBand(pixels, Swatch.Sleeve, sleeve, sleeve, 0f);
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
