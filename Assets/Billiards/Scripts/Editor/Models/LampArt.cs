using UnityEngine;

namespace Billiards.EditorTools
{
    /// <summary>
    /// The lamps over the tables. Their bright undersides are what shows up in every ball. They contain no
    /// lights; those belong to the scene.
    /// </summary>
    public static class LampArt
    {
        public const int MatteSubmesh = 0;
        public const int GlowSubmesh = 1;

        private const float Bottom = 0.8f;

        /// <summary>Metres between the three shades over a 7-foot and a 9-foot table.</summary>
        public const float Spacing = 0.56f;
        public const float BigSpacing = 0.74f;

        /// <summary>Pool: three shades on a brass bar.</summary>
        public static void AddShades(MeshBuilder builder, Vector3 table, Vector3 along, float spacing = Spacing)
        {
            const float barHeight = Bottom + 0.27f;
            float barLength = 2f * spacing + 0.2f;
            Vector2[] shade =
            {
                new Vector2(0.19f, 0f), new Vector2(0.192f, 0.012f), new Vector2(0.165f, 0.06f),
                new Vector2(0.115f, 0.105f), new Vector2(0.05f, 0.135f), new Vector2(0f, 0.14f)
            };
            Vector2[] rim = { new Vector2(0.17f, -0.002f), new Vector2(0.193f, -0.002f), new Vector2(0.195f, 0.012f), new Vector2(0.19f, 0.016f) };
            Vector2[] bulb = { new Vector2(0.174f, 0f), new Vector2(0f, 0f) };

            for (int i = -1; i <= 1; i++)
            {
                Vector3 center = table + along * (i * spacing) + Vector3.up * Bottom;
                builder.UseSubmesh(MatteSubmesh);
                builder.AddLathe(center, Vector3.up, shade, 32, true, Swatch.LampShade);
                builder.AddLathe(center, Vector3.up, rim, 32, false, Swatch.Brass);
                AddRod(builder, center + Vector3.up * 0.13f, Vector3.up, barHeight - Bottom - 0.13f, 0.008f);

                builder.UseSubmesh(GlowSubmesh);
                builder.AddLathe(center, Vector3.down, bulb, 32, true, Swatch.LampGlow);
            }

            builder.UseSubmesh(MatteSubmesh);
            Vector3 bar = table + Vector3.up * barHeight;
            AddRod(builder, bar - along * (barLength * 0.5f), along, barLength, 0.012f);
            AddHangers(builder, bar, along * 0.4f);
        }

        /// <summary>Snooker: one long canopy along x with slanted sides, lit from end to end.</summary>
        public static void AddCanopy(MeshBuilder builder)
        {
            const float halfLength = 1.5f;
            const float halfWidth = 0.3f;
            const float height = 0.2f;
            const float slant = 0.14f;
            const float trim = 0.018f;

            // Outline seen from above, counter-clockwise, once at the bottom and once at the narrower top.
            Vector2[] corners = { new Vector2(1f, 1f), new Vector2(-1f, 1f), new Vector2(-1f, -1f), new Vector2(1f, -1f) };
            Vector3 At(int corner, float inset, float y) => new Vector3(
                corners[corner % 4].x * (halfLength - inset), Bottom + y, corners[corner % 4].y * (halfWidth - inset));

            builder.UseSubmesh(MatteSubmesh);
            for (int i = 0; i < 4; i++)
            {
                Vector3 outwards = (At(i, 0f, 0f) + At(i + 1, 0f, 0f)) * 0.5f;
                outwards = Mathf.Abs(outwards.x) > 1f ? Vector3.right * Mathf.Sign(outwards.x) : Vector3.forward * Mathf.Sign(outwards.z);
                AddBand(builder, At(i, 0f, trim), At(i + 1, 0f, trim), At(i, slant, height), At(i + 1, slant, height), outwards + Vector3.up * 0.7f, Swatch.LampShade);
                AddBand(builder, At(i, 0f, 0f), At(i + 1, 0f, 0f), At(i, 0f, trim), At(i + 1, 0f, trim), outwards, Swatch.Brass);
                AddBand(builder, At(i, trim, 0f), At(i + 1, trim, 0f), At(i, 0f, 0f), At(i + 1, 0f, 0f), Vector3.down, Swatch.Brass);
            }
            var top = new Vector3(0f, Bottom + height, 0f);
            RoomParts.AddQuad(builder, top, Vector3.right * (halfLength - slant), Vector3.forward * (halfWidth - slant), Vector3.up, Swatch.LampShade);
            AddHangers(builder, top, Vector3.right * 0.9f);

            builder.UseSubmesh(GlowSubmesh);
            RoomParts.AddQuad(builder, new Vector3(0f, Bottom + 0.002f, 0f), Vector3.right * (halfLength - trim), Vector3.forward * (halfWidth - trim), Vector3.down, Swatch.LampGlow);
        }

        private static void AddBand(MeshBuilder builder, Vector3 lowerA, Vector3 lowerB, Vector3 upperA, Vector3 upperB, Vector3 normal, Swatch swatch)
        {
            Vector3[] points = { lowerA, lowerB, upperA, upperB };
            builder.AddGrid(2, 2, (row, column) => new MeshVertex(points[row * 2 + column], normal, TrimSheet.Uv(swatch, 0.5f, 0.5f)));
        }

        /// <summary>Two thin rods up to the ceiling.</summary>
        private static void AddHangers(MeshBuilder builder, Vector3 from, Vector3 offset)
        {
            AddRod(builder, from - offset, Vector3.up, RoomArt.Ceiling - from.y, 0.006f);
            AddRod(builder, from + offset, Vector3.up, RoomArt.Ceiling - from.y, 0.006f);
        }

        private static void AddRod(MeshBuilder builder, Vector3 start, Vector3 direction, float length, float radius)
        {
            Vector2[] profile = { new Vector2(0f, 0f), new Vector2(radius, 0f), new Vector2(radius, length), new Vector2(0f, length) };
            builder.AddLathe(start, direction, profile, 8, false, Swatch.Brass);
        }
    }
}
