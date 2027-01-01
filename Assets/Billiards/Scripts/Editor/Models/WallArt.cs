using UnityEngine;

namespace Billiards.EditorTools
{
    /// <summary>
    /// One wall of the room: panelling below, paint above, and in turns a wall lamp and a picture (or the cue
    /// rack). In the low view the camera sees the wall only from about -0.3 m to 0.45 m above the cloth, so
    /// lamps and pictures hang lower than in a real room.
    /// Walls are built facing away from +z and then turned into place, like the rails.
    /// </summary>
    public static class WallArt
    {
        private const float Floor = TableArt.FloorHeight;
        private const float PanelTop = Floor + 0.72f;
        private const float PanelDepth = 0.02f;

        private const float LampHeight = 0.34f;
        private const float PictureHeight = 0.32f;

        private const int RackSlots = 5;
        private const float RackSlotWidth = 0.12f;
        private const float RackCueDistance = 0.075f;
        private const float RackShelf = Floor + 0.3f;

        /// <param name="bays">Number of wall lamps. Between two lamps hangs a picture.</param>
        /// <param name="rackBay">Index of the picture that the cue rack replaces, or -1.</param>
        public static void AddWall(MeshBuilder builder, float halfSpan, float distance, int bays, int rackBay = -1)
        {
            AddPaint(builder, halfSpan, distance, bays);
            AddPanelling(builder, halfSpan, distance);

            for (int i = 0; i < bays; i++) AddLamp(builder, BayEdge(halfSpan, bays, i + 0.5f), distance);
            for (int i = 1; i < bays; i++)
            {
                float x = BayEdge(halfSpan, bays, i);
                if (i == rackBay) AddCueRack(builder, x, distance - PanelDepth);
                else AddPicture(builder, x, distance, i % WallTextures.Prints);
            }
        }

        public static float BayEdge(float halfSpan, int bays, float bay) => -halfSpan + 2f * halfSpan * bay / bays;

        // ---- Surfaces ----

        /// <summary>The light pools are painted onto the wall: one texture tile per lamp.</summary>
        private static void AddPaint(MeshBuilder builder, float halfSpan, float distance, int bays)
        {
            float middle = (PanelTop + RoomArt.Ceiling) * 0.5f;
            float halfHeight = (RoomArt.Ceiling - PanelTop) * 0.5f;
            builder.UseSubmesh(RoomParts.WallSubmesh);
            RoomParts.AddQuad(builder, new Vector3(0f, middle, distance), Vector3.right * halfSpan, Vector3.up * halfHeight,
                Vector3.back, (right, up) => new Vector2(right * bays, up));
        }

        /// <summary>Where the middle of a light pool is on its texture tile, measured in metres from the lower edge.</summary>
        public static float LightPoolHeight => LampHeight - 0.08f - PanelTop;
        public static float PaintedHeight => RoomArt.Ceiling - PanelTop;

        private static void AddPanelling(MeshBuilder builder, float halfSpan, float distance)
        {
            const float boardWidth = 0.125f;
            const float panelHeight = PanelTop - Floor;
            var middle = new Vector3(0f, Floor + panelHeight * 0.5f, distance - PanelDepth);

            RoomParts.AddGapFill(builder, middle, Vector3.right * halfSpan, Vector3.up * (panelHeight * 0.5f), Vector3.back);
            int boards = Mathf.RoundToInt(2f * halfSpan / boardWidth);
            for (int i = 0; i < boards; i++)
            {
                Vector3 center = middle + Vector3.right * (-halfSpan + (i + 0.5f) * boardWidth);
                RoomParts.AddBoard(builder, RoomParts.PanelSubmesh, center, Vector3.up * panelHeight, Vector3.right * boardWidth, Vector3.back);
            }

            RoomParts.AddWoodBox(builder, new Vector3(0f, Floor + 0.07f, distance), new Vector3(2f * halfSpan, 0.14f, 0.07f), Vector3.right);
            RoomParts.AddWoodBox(builder, new Vector3(0f, PanelTop, distance), new Vector3(2f * halfSpan, 0.05f, 0.09f), Vector3.right);

            // A brass line on the cap rail keeps the panelling readable in the dark.
            builder.UseSubmesh(RoomParts.MatteSubmesh);
            RoomParts.AddQuad(builder, new Vector3(0f, PanelTop, distance - 0.046f), Vector3.right * halfSpan, Vector3.up * 0.005f, Vector3.back, Swatch.Brass);
        }

        // ---- Things on the wall ----

        private static void AddLamp(MeshBuilder builder, float x, float wall)
        {
            var shade = new Vector3(x, LampHeight - 0.06f, wall - 0.09f);
            RoomParts.AddBox(builder, new Vector3(x, LampHeight - 0.03f, wall - 0.008f), new Vector3(0.05f, 0.15f, 0.016f), Swatch.Brass);
            RoomParts.AddBox(builder, new Vector3(x, LampHeight - 0.075f, wall - 0.05f), new Vector3(0.012f, 0.012f, 0.08f), Swatch.Brass);

            Vector2[] cone = { new Vector2(0f, 0f), new Vector2(0.07f, 0f), new Vector2(0.045f, 0.12f), new Vector2(0f, 0.12f) };
            builder.UseSubmesh(RoomParts.GlowSubmesh);
            builder.AddLathe(shade, Vector3.up, cone, 20, false, Swatch.WallLampGlow);
        }

        private static void AddPicture(MeshBuilder builder, float x, float wall, int print)
        {
            const float width = 0.72f;
            const float height = width / WallTextures.PrintAspect;
            const float frame = 0.035f;
            const float thickness = 0.03f;

            float front = wall - thickness * 0.5f;
            RoomParts.AddWoodBox(builder, new Vector3(x, PictureHeight + (height + frame) * 0.5f, front), new Vector3(width + 2f * frame, frame, thickness), Vector3.right);
            RoomParts.AddWoodBox(builder, new Vector3(x, PictureHeight - (height + frame) * 0.5f, front), new Vector3(width + 2f * frame, frame, thickness), Vector3.right);
            RoomParts.AddWoodBox(builder, new Vector3(x - (width + frame) * 0.5f, PictureHeight, front), new Vector3(frame, height, thickness), Vector3.up);
            RoomParts.AddWoodBox(builder, new Vector3(x + (width + frame) * 0.5f, PictureHeight, front), new Vector3(frame, height, thickness), Vector3.up);

            builder.UseSubmesh(RoomParts.PrintSubmesh);
            RoomParts.AddQuad(builder, new Vector3(x, PictureHeight, wall - thickness * 0.5f), Vector3.right * (width * 0.5f), Vector3.up * (height * 0.5f),
                Vector3.back, (right, up) => WallTextures.PrintUv(print, right, up));
        }

        private static void AddCueRack(MeshBuilder builder, float x, float wall)
        {
            const float width = RackSlots * RackSlotWidth + 0.08f;
            const float holderHeight = Floor + 1.3f;
            const float boardBottom = Floor + 0.22f;
            const float boardTop = Floor + 1.45f;

            RoomParts.AddWoodBox(builder, new Vector3(x, (boardTop + boardBottom) * 0.5f, wall - 0.012f), new Vector3(width, boardTop - boardBottom, 0.024f), Vector3.up);
            RoomParts.AddWoodBox(builder, new Vector3(x, RackShelf - 0.02f, wall - 0.06f), new Vector3(width, 0.04f, 0.12f), Vector3.right);
            RoomParts.AddWoodBox(builder, new Vector3(x, holderHeight, wall - 0.05f), new Vector3(width, 0.035f, 0.1f), Vector3.right);
            RoomParts.AddBox(builder, new Vector3(x, holderHeight, wall - 0.101f), new Vector3(width, 0.012f, 0.002f), Swatch.Brass);
        }

        /// <summary>Where the cues of a rack on this wall stand, before the wall is turned: upright with the tip up.</summary>
        public static Vector3[] RackedTips(float x, float distance)
        {
            var tips = new Vector3[RackSlots];
            for (int i = 0; i < RackSlots; i++)
            {
                float slot = (i - (RackSlots - 1) * 0.5f) * RackSlotWidth;
                tips[i] = new Vector3(x + slot, RackShelf + CueArt.Length, distance - RackCueDistance);
            }
            return tips;
        }

        /// <summary>Two short neon bars.</summary>
        public static void AddNeon(MeshBuilder builder, float x, float height, float wall)
        {
            const float radius = 0.009f;
            float[] lengths = { 0.45f, 0.3f };
            for (int i = 0; i < lengths.Length; i++)
            {
                var start = new Vector3(x - lengths[i] * 0.5f, height - i * 0.08f, wall - 0.05f);
                Vector2[] tube = { new Vector2(0f, 0f), new Vector2(radius, radius), new Vector2(radius, lengths[i] - radius), new Vector2(0f, lengths[i]) };
                builder.UseSubmesh(RoomParts.GlowSubmesh);
                builder.AddLathe(start, Vector3.right, tube, 8, true, Swatch.NeonGlow);

                for (int end = 0; end < 2; end++)
                {
                    float holder = start.x + Mathf.Lerp(0.06f, lengths[i] - 0.06f, end);
                    RoomParts.AddBox(builder, new Vector3(holder, start.y, wall - 0.02f), new Vector3(0.02f, 0.03f, 0.04f), Swatch.Rubber);
                }
            }
        }
    }
}
