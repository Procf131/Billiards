using UnityEngine;

namespace Billiards.EditorTools
{
    /// <summary>
    /// The room around the table: floor, panelled walls and a few props in one mesh, and separately
    /// the ceiling and lamp, which would block the top-down camera.
    /// Walls are built facing away from +z and then turned into place, like the rails.
    /// </summary>
    public static class RoomArt
    {
        public const int WoodSubmesh = 0;
        public const int TrimSubmesh = 1;
        public const int GlowSubmesh = 2;

        public const int OverheadTrimSubmesh = 0;
        public const int OverheadGlowSubmesh = 1;

        private const float HalfLength = 4.6f;
        private const float HalfWidth = 2.75f;
        private const float Floor = TableArt.FloorHeight;
        private const float Ceiling = Floor + 2.8f;

        private const float PanelTop = Floor + 0.95f;
        private const float PanelDepth = 0.02f;
        private const float BoardGap = 0.003f;

        private const int EastWall = 1;
        private const int NorthWall = 0;
        private const int WestWall = 3;

        public static void BuildRoom(MeshBuilder builder)
        {
            AddFloor(builder);
            for (int turn = 0; turn < 4; turn++)
            {
                builder.QuarterTurns = turn;
                bool isLongWall = turn % 2 == 0;
                AddWall(builder, isLongWall ? HalfLength : HalfWidth, isLongWall ? HalfWidth : HalfLength);
            }

            builder.QuarterTurns = EastWall;
            AddCueRack(builder, HalfLength - PanelDepth);
            AddNeonBars(builder, HalfLength);
            AddPicture(builder, -2.05f, HalfLength, Swatch.PictureRed, Swatch.Ivory);
            AddPicture(builder, -1.4f, HalfLength, Swatch.Ivory, Swatch.PictureTeal);
            builder.QuarterTurns = NorthWall;
            AddPicture(builder, -1.5f, HalfWidth, Swatch.PictureTeal, Swatch.Brass);
            AddPicture(builder, -0.85f, HalfWidth, Swatch.Brass, Swatch.PictureRed);
            builder.QuarterTurns = WestWall;
            AddPicture(builder, -0.35f, HalfLength, Swatch.Ivory, Swatch.PictureRed);
            AddPicture(builder, 0.35f, HalfLength, Swatch.PictureTeal, Swatch.Ivory);
            builder.QuarterTurns = 0;

            AddHighTable(builder, new Vector2(2.2f, 2.25f));
            AddStool(builder, new Vector2(1.65f, 2.35f));
            AddStool(builder, new Vector2(2.55f, 1.75f));
        }

        public static void BuildOverhead(MeshBuilder builder)
        {
            builder.UseSubmesh(OverheadTrimSubmesh);
            AddTrimQuad(builder, new Vector3(0f, Ceiling, 0f), new Vector3(HalfLength, 0f, 0f), new Vector3(0f, 0f, HalfWidth), Vector3.down, Swatch.Ceiling);
            AddLamp(builder, Vector3.zero, Vector3.right);
            AddLamp(builder, SecondTable.position, Vector3.forward);
        }

        /// <summary>A second table behind the foot rail gives the low view some depth.</summary>
        public static Pose SecondTable => new Pose(new Vector3(3.2f, 0f, -0.35f), Quaternion.Euler(0f, 90f, 0f));

        /// <summary>Where the cues of the rack stand: leaning flat on the wall with the tip up.</summary>
        public static Pose[] RackedCues()
        {
            var cues = new Pose[RackSlots];
            for (int i = 0; i < RackSlots; i++)
            {
                var tip = new Vector3(HalfLength - RackCueDistance, RackShelf + CueArt.Length, -RackSlotX(i));
                cues[i] = new Pose(tip, Quaternion.LookRotation(Vector3.up, Vector3.right));
            }
            return cues;
        }

        // ---- Shell ----

        private static void AddFloor(MeshBuilder builder)
        {
            const float boardLength = 1.75f;
            const float boardWidth = 0.1375f;
            AddGapFill(builder, new Vector3(0f, Floor - BoardGap, 0f), new Vector3(HalfLength, 0f, 0f), new Vector3(0f, 0f, HalfWidth), Vector3.up);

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
                    AddBoard(builder, new Vector3((from + to) * 0.5f, Floor, z), Vector3.right * (to - from), Vector3.forward * boardWidth, Vector3.up);
                }
            }
        }

        private static void AddWall(MeshBuilder builder, float halfSpan, float distance)
        {
            const float boardWidth = 0.125f;
            float panelHeight = PanelTop - Floor;
            float panelFace = distance - PanelDepth;

            builder.UseSubmesh(TrimSubmesh);
            AddPaint(builder, halfSpan, distance);

            AddGapFill(builder, new Vector3(0f, Floor + panelHeight * 0.5f, panelFace + BoardGap), new Vector3(halfSpan, 0f, 0f), new Vector3(0f, panelHeight * 0.5f, 0f), Vector3.back);
            int boards = Mathf.RoundToInt(2f * halfSpan / boardWidth);
            for (int i = 0; i < boards; i++)
            {
                var center = new Vector3(-halfSpan + (i + 0.5f) * boardWidth, Floor + panelHeight * 0.5f, panelFace);
                AddBoard(builder, center, Vector3.up * panelHeight, Vector3.right * boardWidth, Vector3.back);
            }

            AddWoodBox(builder, new Vector3(0f, Floor + 0.07f, distance), new Vector3(2f * halfSpan, 0.14f, 0.07f), Vector3.right);
            AddWoodBox(builder, new Vector3(0f, PanelTop, distance), new Vector3(2f * halfSpan, 0.05f, 0.09f), Vector3.right);

            // A brass line on the cap rail keeps the panelling readable in the dark.
            builder.UseSubmesh(TrimSubmesh);
            AddTrimQuad(builder, new Vector3(0f, PanelTop, distance - 0.046f), new Vector3(halfSpan, 0f, 0f), new Vector3(0f, 0.005f, 0f), Vector3.back, Swatch.Brass);
        }

        /// <summary>The painted upper wall gets darker towards the ceiling.</summary>
        private static void AddPaint(MeshBuilder builder, float halfSpan, float distance)
        {
            builder.AddGrid(2, 2, (row, column) => new MeshVertex(
                new Vector3(column == 0 ? -halfSpan : halfSpan, row == 0 ? PanelTop : Ceiling, distance),
                Vector3.back, TrimSheet.Uv(Swatch.WallPaint, 0.5f, row)));
        }

        private static void AddBoard(MeshBuilder builder, Vector3 center, Vector3 along, Vector3 across, Vector3 normal)
        {
            // Every board shows a different piece of the wood texture.
            float cut = Mathf.Repeat(Mathf.Sin(Vector3.Dot(center, new Vector3(12.9f, 0f, 78.2f))) * 437.5f, 1f);
            float halfLength = 0.5f * along.magnitude;
            float halfWidth = 0.5f * (across.magnitude - BoardGap);

            builder.UseSubmesh(WoodSubmesh);
            builder.AddGrid(2, 2, (row, column) =>
            {
                float a = column == 0 ? -halfLength : halfLength;
                float b = row == 0 ? -halfWidth : halfWidth;
                Vector3 position = center + along.normalized * a + across.normalized * b;
                return new MeshVertex(position, normal, SurfaceTextures.WoodUv(a + cut * 7f, b + cut * 3f));
            });
        }

        private static void AddGapFill(MeshBuilder builder, Vector3 center, Vector3 halfRight, Vector3 halfUp, Vector3 normal)
        {
            builder.UseSubmesh(TrimSubmesh);
            AddTrimQuad(builder, center, halfRight, halfUp, normal, Swatch.Rubber);
        }

        // ---- Props ----

        private const int RackSlots = 5;
        private const float RackCueDistance = 0.075f;
        private const float RackShelf = Floor + 0.3f;

        private static float RackSlotX(int slot) => 2.05f + (slot - (RackSlots - 1) * 0.5f) * 0.12f;

        private static void AddCueRack(MeshBuilder builder, float wall)
        {
            const float width = RackSlots * 0.12f + 0.08f;
            const float holderHeight = Floor + 1.45f;
            const float boardBottom = Floor + 0.22f;
            const float boardTop = Floor + 1.6f;
            float x = RackSlotX((RackSlots - 1) / 2);

            AddWoodBox(builder, new Vector3(x, (boardTop + boardBottom) * 0.5f, wall - 0.012f), new Vector3(width, boardTop - boardBottom, 0.024f), Vector3.up);
            AddWoodBox(builder, new Vector3(x, RackShelf - 0.02f, wall - 0.06f), new Vector3(width, 0.04f, 0.12f), Vector3.right);
            AddWoodBox(builder, new Vector3(x, holderHeight, wall - 0.05f), new Vector3(width, 0.035f, 0.1f), Vector3.right);

            builder.UseSubmesh(TrimSubmesh);
            builder.AddBox(new Vector3(x, holderHeight, wall - 0.101f), new Vector3(width, 0.012f, 0.002f), TrimColor(Swatch.Brass));
        }

        private static void AddNeonBars(MeshBuilder builder, float wall)
        {
            const float radius = 0.009f;
            float[] lengths = { 0.45f, 0.3f };
            for (int i = 0; i < lengths.Length; i++)
            {
                var start = new Vector3(-0.8f - lengths[i] * 0.5f, Floor + 1.75f - i * 0.08f, wall - 0.05f);
                var tube = new[] { new Vector2(0f, 0f), new Vector2(radius, radius), new Vector2(radius, lengths[i] - radius), new Vector2(0f, lengths[i]) };
                builder.UseSubmesh(GlowSubmesh);
                builder.AddLathe(start, Vector3.right, tube, 8, true, Swatch.NeonGlow);

                builder.UseSubmesh(TrimSubmesh);
                for (int end = 0; end < 2; end++)
                {
                    float x = start.x + Mathf.Lerp(0.06f, lengths[i] - 0.06f, end);
                    builder.AddBox(new Vector3(x, start.y, wall - 0.02f), new Vector3(0.02f, 0.03f, 0.04f), TrimColor(Swatch.Rubber));
                }
            }
        }

        /// <summary>A framed print of two overlapping discs.</summary>
        private static void AddPicture(MeshBuilder builder, float x, float wall, Swatch largeDisc, Swatch smallDisc)
        {
            const float width = 0.5f;
            const float height = 0.68f;
            const float frame = 0.045f;
            const float y = Floor + 1.65f;

            AddWoodBox(builder, new Vector3(x, y + height * 0.5f, wall), new Vector3(width + frame, frame, 0.06f), Vector3.right);
            AddWoodBox(builder, new Vector3(x, y - height * 0.5f, wall), new Vector3(width + frame, frame, 0.06f), Vector3.right);
            AddWoodBox(builder, new Vector3(x - width * 0.5f, y, wall), new Vector3(frame, height - frame, 0.06f), Vector3.up);
            AddWoodBox(builder, new Vector3(x + width * 0.5f, y, wall), new Vector3(frame, height - frame, 0.06f), Vector3.up);

            builder.UseSubmesh(TrimSubmesh);
            AddTrimQuad(builder, new Vector3(x, y, wall - 0.01f), new Vector3(width * 0.5f, 0f, 0f), new Vector3(0f, height * 0.5f, 0f), Vector3.back, Swatch.Maple);
            AddTrimQuad(builder, new Vector3(x, y, wall - 0.012f), new Vector3(width * 0.4f, 0f, 0f), new Vector3(0f, height * 0.41f, 0f), Vector3.back, Swatch.PictureGround);
            AddDisc(builder, new Vector3(x - 0.02f, y + 0.05f, wall - 0.014f), 0.14f, largeDisc);
            AddDisc(builder, new Vector3(x + 0.07f, y - 0.12f, wall - 0.016f), 0.08f, smallDisc);
        }

        private static void AddDisc(MeshBuilder builder, Vector3 center, float radius, Swatch swatch)
        {
            float[] angles = Shapes.Angles(0f, 345f, 15f);
            builder.AddPolygon(System.Array.ConvertAll(angles, angle => new MeshVertex(
                center + (Vector3)Shapes.OnCircle(angle) * radius, Vector3.back, TrimSheet.Uv(swatch, 0.5f, 0.5f))));
        }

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
            builder.AddBox(spokes, new Vector3(0.28f, 0.012f, 0.012f), TrimColor(Swatch.Brass));
            builder.AddBox(spokes, new Vector3(0.012f, 0.012f, 0.28f), TrimColor(Swatch.Brass));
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
            builder.UseSubmesh(TrimSubmesh);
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
                builder.UseSubmesh(OverheadTrimSubmesh);
                builder.AddLathe(center, Vector3.up, shade, 32, true, Swatch.LampShade);
                builder.AddLathe(center, Vector3.up, rim, 32, false, Swatch.Brass);
                AddRod(builder, center + Vector3.up * 0.13f, Vector3.up, barHeight - bottom - 0.13f, 0.008f);

                builder.UseSubmesh(OverheadGlowSubmesh);
                builder.AddLathe(center, Vector3.down, bulb, 32, true, Swatch.LampGlow);
            }

            builder.UseSubmesh(OverheadTrimSubmesh);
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

        // ---- Shared ----

        private static void AddWoodBox(MeshBuilder builder, Vector3 center, Vector3 size, Vector3 grain)
        {
            builder.UseSubmesh(WoodSubmesh);
            builder.AddBox(center, size, SurfaceTextures.WoodAlong(grain));
        }

        private static void AddTrimQuad(MeshBuilder builder, Vector3 center, Vector3 halfRight, Vector3 halfUp, Vector3 normal, Swatch swatch)
        {
            builder.AddGrid(2, 2, (row, column) => new MeshVertex(
                center + (column == 0 ? -halfRight : halfRight) + (row == 0 ? -halfUp : halfUp),
                normal, TrimSheet.Uv(swatch, 0.5f, 0.5f)));
        }

        private static System.Func<Vector3, Vector3, Vector2> TrimColor(Swatch swatch)
        {
            Vector2 uv = TrimSheet.Uv(swatch, 0.5f, 0.5f);
            return (_, _) => uv;
        }
    }
}
