using System;
using System.Threading.Tasks;
using Billiards.Core;
using UnityEngine;

namespace Billiards.EditorTools
{
    /// <summary>The tileable cloth and wood textures, and how surfaces map onto them.</summary>
    public static class SurfaceTextures
    {
        public const int ClothSize = 512;
        public const int WeaveSize = 512;

        /// <summary>The weave repeats this many times within one tile of the cloth colour.</summary>
        public const float WeaveRepeats = 16f;

        public const int WoodWidth = 1024;
        public const int NetSize = 64;
        public const int WoodHeight = 256;

        private const float ClothTile = 1.28f;
        private const float WoodTileAlong = 0.9f;
        private const float WoodTileAcross = 0.225f;

        /// <summary>Cloth is mapped straight down in metres, so it never stretches on the bed.</summary>
        public static Vector2 ClothUv(Vector3 position)
        {
            return new Vector2(position.x, position.z) / ClothTile;
        }

        public static Vector2 WoodUv(float alongGrain, float acrossGrain)
        {
            return new Vector2(alongGrain / WoodTileAlong, acrossGrain / WoodTileAcross);
        }

        /// <summary>Wood mapping for boxes, with the grain running along the given axis.</summary>
        public static Func<Vector3, Vector3, Vector2> WoodAlong(Vector3 grain)
        {
            return (position, normal) =>
            {
                bool isEndFace = Mathf.Abs(Vector3.Dot(normal, grain)) > 0.5f;
                Vector3 along = isEndFace ? new Vector3(grain.y, grain.z, grain.x) : grain;
                return WoodUv(Vector3.Dot(position, along), Vector3.Dot(position, Vector3.Cross(normal, along)));
            };
        }

        /// <summary>
        /// Uneven brightness from hand-sized patches down to fibres, which keeps the bed from looking like plastic.
        /// Nearly white, so one texture can be tinted for both the bed and the cushions.
        /// </summary>
        public static Color[] PaintCloth()
        {
            return Paint(ClothSize, ClothSize, (u, v) =>
            {
                float patches = TileNoise.Value(u * 7f, v * 7f, 7, 7) - 0.5f;
                float blotches = TileNoise.Value(u * 40f, v * 40f, 40, 40) - 0.5f;
                float fibres = TileNoise.Value(u * 256f, v * 256f, 256, 256) - 0.5f;
                float brightness = 0.92f + patches * 0.07f + blotches * 0.03f + fibres * 0.06f;
                return new Color(brightness, brightness, brightness);
            });
        }

        /// <summary>Normal map of the woven threads. Mipmaps flatten it with distance, so it can't shimmer from above.</summary>
        public static Color[] PaintWeaveNormals()
        {
            const float texel = 1f / WeaveSize;
            const float depth = 3f; // in texels
            return Paint(WeaveSize, WeaveSize, (u, v) =>
            {
                float slopeX = (WeaveHeight(u + texel, v) - WeaveHeight(u - texel, v)) * 0.5f * depth;
                float slopeY = (WeaveHeight(u, v + texel) - WeaveHeight(u, v - texel)) * 0.5f * depth;
                Vector3 normal = new Vector3(-slopeX, -slopeY, 1f).normalized;
                return new Color(normal.x * 0.5f + 0.5f, normal.y * 0.5f + 0.5f, normal.z * 0.5f + 0.5f);
            });
        }

        /// <summary>
        /// Darkens the gaps between the threads, which light from straight above would not show.
        /// URP doubles this map before multiplying, so linear 0.5 leaves the cloth colour unchanged.
        /// </summary>
        public static Color[] PaintWeaveShade()
        {
            return Paint(WeaveSize, WeaveSize, (u, v) =>
            {
                float shade = 0.5f * (0.6f + 0.7f * WeaveHeight(u, v));
                return new Color(shade, shade, shade).gamma;
            });
        }

        /// <summary>Rows of short stitches, every row shifted by half a stitch, with some fuzz on top.</summary>
        private static float WeaveHeight(float u, float v)
        {
            const int rows = 48;
            const int stitches = 32;
            u = Mathf.Repeat(u, 1f);
            v = Mathf.Repeat(v, 1f);
            float shift = Mathf.FloorToInt(v * rows) % 2 * 0.5f;
            float stitch = Mathf.Abs(Mathf.Sin((u * stitches + shift) * Mathf.PI));
            float row = Mathf.Abs(Mathf.Sin(v * rows * Mathf.PI));
            float fuzz = TileNoise.Value(u * 128f, v * 128f, 128, 128);
            return Mathf.Sqrt(stitch * row) * 0.75f + fuzz * 0.25f;
        }

        /// <summary>Straight wood grain running along u. Alpha is the smoothness: dark pores take less polish.</summary>
        public static Color[] PaintWood()
        {
            return Paint(WoodWidth, WoodHeight, (u, v) =>
            {
                float wander = TileNoise.Value(u * 3f, v * 4f, 3, 4) * 1.8f;
                float rings = 0.5f + 0.5f * Mathf.Sin((v * 8f + wander) * 2f * Mathf.PI);
                float fibres = TileNoise.Value(u * 14f, v * 120f, 14, 120);
                float broad = TileNoise.Value(u * 2f, v * 6f, 2, 6);
                float pores = Mathf.Max(0f, TileNoise.Value(u * 36f, v * 200f, 36, 200) - 0.7f) * 1.2f;
                float light = rings * 0.4f + fibres * 0.25f + broad * 0.35f - pores;
                Color color = Color.Lerp(Palette.WoodDark * 0.8f, Palette.Wood * 1.3f, light);
                color.a = 0.82f - pores * 0.4f - fibres * 0.06f;
                return color;
            });
        }

        /// <summary>One mesh of a pocket net: two crossing strings in front of the dark.</summary>
        public static Color[] PaintNet()
        {
            return Paint(NetSize, NetSize, (u, v) =>
            {
                float rising = Mathf.Abs(Mathf.Repeat(u + v, 1f) - 0.5f);
                float falling = Mathf.Abs(Mathf.Repeat(u - v, 1f) - 0.5f);
                float distance = Mathf.Min(rising, falling);
                Color color = Color.Lerp(Palette.Ivory * 0.65f, Color.black, Mathf.InverseLerp(0.07f, 0.12f, distance));
                color.a = 1f;
                return color;
            });
        }

        private static Color[] Paint(int width, int height, Func<float, float, Color> colorAt)
        {
            var pixels = new Color[width * height];
            Parallel.For(0, height, y =>
            {
                for (int x = 0; x < width; x++)
                {
                    pixels[y * width + x] = colorAt((x + 0.5f) / width, (y + 0.5f) / height);
                }
            });
            return pixels;
        }
    }
}
