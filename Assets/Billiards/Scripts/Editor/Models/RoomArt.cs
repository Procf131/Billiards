using UnityEngine;

namespace Billiards.EditorTools
{
    /// <summary>
    /// The room around the table: floor, walls and a few props in one mesh, and separately the ceiling and
    /// the lamps over the tables, which would block the top-down camera.
    /// </summary>
    public static class RoomArt
    {
        public const int OverheadMatteSubmesh = 0;
        public const int OverheadGlowSubmesh = 1;

        public const float Ceiling = Floor + 2.8f;

        private const float HalfLength = 4.6f;
        private const float HalfWidth = 2.75f;
        private const float Floor = TableArt.FloorHeight;

        private const int LongWallBays = 5;
        private const int ShortWallBays = 3;
        private const int EastWall = 1;
        private const int RackBay = 2;

        /// <summary>A second table behind the foot rail gives the low view some depth.</summary>
        public static Pose SecondTable => new Pose(new Vector3(3.2f, 0f, -0.35f), Quaternion.Euler(0f, 90f, 0f));

        public static void BuildRoom(MeshBuilder builder)
        {
            AddFloor(builder);
            for (int turn = 0; turn < 4; turn++)
            {
                builder.QuarterTurns = turn;
                if (turn % 2 == 0) WallArt.AddWall(builder, HalfLength, HalfWidth, LongWallBays);
                else WallArt.AddWall(builder, HalfWidth, HalfLength, ShortWallBays, turn == EastWall ? RackBay : -1);
            }

            builder.QuarterTurns = EastWall;
            WallArt.AddNeon(builder, WallArt.BayEdge(HalfWidth, ShortWallBays, 1f), 0.85f, HalfLength);
            builder.QuarterTurns = 0;

            AddHighTable(builder, new Vector2(2.2f, 2.25f));
            AddStool(builder, new Vector2(1.65f, 2.35f));
            AddStool(builder, new Vector2(2.55f, 1.75f));
        }

        public static void BuildOverhead(MeshBuilder builder)
        {
            builder.UseSubmesh(OverheadMatteSubmesh);
            RoomParts.AddQuad(builder, new Vector3(0f, Ceiling, 0f), Vector3.right * HalfLength, Vector3.forward * HalfWidth, Vector3.down, Swatch.Ceiling);
            AddLamp(builder, Vector3.zero, Vector3.right);
            AddLamp(builder, SecondTable.position, Vector3.forward);
        }

        /// <summary>The cues in the rack on the east wall.</summary>
        public static Pose[] RackedCues()
        {
            Vector3[] tips = WallArt.RackedTips(WallArt.BayEdge(HalfWidth, ShortWallBays, RackBay), HalfLength);
            return System.Array.ConvertAll(tips, tip =>
                new Pose(new Vector3(tip.z, tip.y, -tip.x), Quaternion.LookRotation(Vector3.up, Vector3.right)));
        }

        private static void AddFloor(MeshBuilder builder)
        {
            const float boardLength = 1.75f;
            const float boardWidth = 0.1375f;
            RoomParts.AddGapFill(builder, new Vector3(0f, Floor, 0f), new Vector3(HalfLength, 0f, 0f), new Vector3(0f, 0f, HalfWidth), Vector3.up);

            int rows = Mathf.RoundToInt(2f * HalfWidth / boardWidth);
            for (int row = 0; row < rows; row++)
            {
                float z = -HalfWidth + (row + 0.5f) * boardWidth;
                float stagger = Mathf.Repeat(row * 0.37f, 1f) * boardLength;
                for (float start = -HalfLength - stagger; start < HalfLength; start += boardLength)
                {
                    float from = Mathf.Max(start, -HalfLength);
                    float to = Mathf.Min(start + boardLength, HalfLength);
                    if (to - from < 0.05f) continue;
                    RoomParts.AddBoard(builder, new Vector3((from + to) * 0.5f, Floor, z), Vector3.right * (to - from), Vector3.forward * boardWidth, Vector3.up);
                }
            }
        }

        // ---- Props ----

        private static void AddHighTable(MeshBuilder builder, Vector2 position)
        {
            Vector2[] top = { new Vector2(0f, 1.03f), new Vector2(0.29f, 1.03f), new Vector2(0.3f, 1.04f), new Vector2(0.3f, 1.06f), new Vector2(0.29f, 1.07f), new Vector2(0f, 1.07f) };
            AddLatheProp(builder, position, top, 32, Swatch.Butt);
            AddPedestal(builder, position, 1.03f, 0.22f);
        }

        private static void AddStool(MeshBuilder builder, Vector2 position)
        {
            Vector2[] seat = { new Vector2(0.15f, 0.7f), new Vector2(0.18f, 0.72f), new Vector2(0.18f, 0.75f), new Vector2(0.15f, 0.775f), new Vector2(0f, 0.78f) };
            Vector2[] footRing = { new Vector2(0.135f, 0.29f), new Vector2(0.155f, 0.29f), new Vector2(0.155f, 0.31f), new Vector2(0.135f, 0.31f), new Vector2(0.135f, 0.29f) };
            AddLatheProp(builder, position, seat, 24, Swatch.Leather);
            AddLatheProp(builder, position, footRing, 24, Swatch.Brass);
            var spokes = new Vector3(position.x, Floor + 0.3f, position.y);
            RoomParts.AddBox(builder, spokes, new Vector3(0.28f, 0.012f, 0.012f), Swatch.Brass);
            RoomParts.AddBox(builder, spokes, new Vector3(0.012f, 0.012f, 0.28f), Swatch.Brass);
            AddPedestal(builder, position, 0.71f, 0.19f);
        }

        /// <summary>A round foot plate and a column up to the given height.</summary>
        private static void AddPedestal(MeshBuilder builder, Vector2 position, float height, float footRadius)
        {
            Vector2[] profile = { new Vector2(footRadius, 0f), new Vector2(footRadius, 0.015f), new Vector2(0.03f, 0.035f), new Vector2(0.03f, height) };
            AddLatheProp(builder, position, profile, 24, Swatch.Rubber);
        }

        private static void AddLatheProp(MeshBuilder builder, Vector2 position, Vector2[] profile, int sides, Swatch swatch)
        {
            builder.UseSubmesh(RoomParts.MatteSubmesh);
            builder.AddLathe(new Vector3(position.x, Floor, position.y), Vector3.up, profile, sides, false, swatch);
        }

        /// <summary>Three shades on a brass bar. Their bright undersides are what shows up in every ball.</summary>
        private static void AddLamp(MeshBuilder builder, Vector3 table, Vector3 along)
        {
            const float bottom = 0.8f;
            const float spacing = 0.56f;
            const float barHeight = bottom + 0.27f;
            const float barLength = 2f * spacing + 0.2f;
            Vector2[] shade =
            {
                new Vector2(0.19f, 0f), new Vector2(0.192f, 0.012f), new Vector2(0.165f, 0.06f),
                new Vector2(0.115f, 0.105f), new Vector2(0.05f, 0.135f), new Vector2(0f, 0.14f)
            };
            Vector2[] rim = { new Vector2(0.17f, -0.002f), new Vector2(0.193f, -0.002f), new Vector2(0.195f, 0.012f), new Vector2(0.19f, 0.016f) };
            Vector2[] bulb = { new Vector2(0.174f, 0f), new Vector2(0f, 0f) };

            for (int i = -1; i <= 1; i++)
            {
                Vector3 center = table + along * (i * spacing) + Vector3.up * bottom;
                builder.UseSubmesh(OverheadMatteSubmesh);
                builder.AddLathe(center, Vector3.up, shade, 32, true, Swatch.LampShade);
                builder.AddLathe(center, Vector3.up, rim, 32, false, Swatch.Brass);
                AddRod(builder, center + Vector3.up * 0.13f, Vector3.up, barHeight - bottom - 0.13f, 0.008f);

                builder.UseSubmesh(OverheadGlowSubmesh);
                builder.AddLathe(center, Vector3.down, bulb, 32, true, Swatch.LampGlow);
            }

            builder.UseSubmesh(OverheadMatteSubmesh);
            Vector3 bar = table + Vector3.up * barHeight;
            AddRod(builder, bar - along * (barLength * 0.5f), along, barLength, 0.012f);
            AddRod(builder, bar - along * 0.4f, Vector3.up, Ceiling - barHeight, 0.006f);
            AddRod(builder, bar + along * 0.4f, Vector3.up, Ceiling - barHeight, 0.006f);
        }

        private static void AddRod(MeshBuilder builder, Vector3 start, Vector3 direction, float length, float radius)
        {
            Vector2[] profile = { new Vector2(0f, 0f), new Vector2(radius, 0f), new Vector2(radius, length), new Vector2(0f, length) };
            builder.AddLathe(start, direction, profile, 8, false, Swatch.Brass);
        }
    }
}
