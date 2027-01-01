using UnityEngine;

namespace Billiards.EditorTools
{
    /// <summary>
    /// The room around the table: floor, walls and a few props in one mesh, and separately the ceiling and
    /// the lamps over the tables, which would block the top-down camera.
    /// </summary>
    public static class RoomArt
    {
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

        public static void BuildPoolOverhead(MeshBuilder builder)
        {
            AddCeiling(builder);
            LampArt.AddShades(builder, Vector3.zero, Vector3.right);
            LampArt.AddShades(builder, SecondTable.position, Vector3.forward);
        }

        public static void BuildBigPoolOverhead(MeshBuilder builder)
        {
            AddCeiling(builder);
            LampArt.AddShades(builder, Vector3.zero, Vector3.right, LampArt.BigSpacing);
            LampArt.AddShades(builder, SecondTable.position, Vector3.forward);
        }

        /// <summary>The snooker table is so long that the second table has to go.</summary>
        public static void BuildSnookerOverhead(MeshBuilder builder)
        {
            AddCeiling(builder);
            LampArt.AddCanopy(builder);
        }

        private static void AddCeiling(MeshBuilder builder)
        {
            builder.UseSubmesh(LampArt.MatteSubmesh);
            RoomParts.AddQuad(builder, new Vector3(0f, Ceiling, 0f), Vector3.right * HalfLength, Vector3.forward * HalfWidth, Vector3.down, Swatch.Ceiling);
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
                    RoomParts.AddBoard(builder, RoomParts.FloorSubmesh, new Vector3((from + to) * 0.5f, Floor, z), Vector3.right * (to - from), Vector3.forward * boardWidth, Vector3.up);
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
            AddLatheProp(builder, position, seat, 24, Swatch.Upholstery);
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
            AddLatheProp(builder, position, profile, 24, Swatch.Iron);
        }

        private static void AddLatheProp(MeshBuilder builder, Vector2 position, Vector2[] profile, int sides, Swatch swatch)
        {
            builder.UseSubmesh(RoomParts.MatteSubmesh);
            builder.AddLathe(new Vector3(position.x, Floor, position.y), Vector3.up, profile, sides, false, swatch);
        }
    }
}
