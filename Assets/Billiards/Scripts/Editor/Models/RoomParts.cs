using System;
using UnityEngine;

namespace Billiards.EditorTools
{
    /// <summary>Building blocks shared by everything in the room mesh.</summary>
    public static class RoomParts
    {
        public const int WoodSubmesh = 0;
        public const int MatteSubmesh = 1;
        public const int GlowSubmesh = 2;
        public const int WallSubmesh = 3;
        public const int PrintSubmesh = 4;
        public const int PanelSubmesh = 5;
        public const int FloorSubmesh = 6;

        private const float BoardGap = 0.003f;

        /// <summary>One floor or wall board, a little narrower than its place so that a gap stays visible.</summary>
        public static void AddBoard(MeshBuilder builder, int submesh, Vector3 center, Vector3 along, Vector3 across, Vector3 normal)
        {
            // Every board shows a different piece of the wood texture.
            float cut = Mathf.Repeat(Mathf.Sin(Vector3.Dot(center, new Vector3(12.9f, 0f, 78.2f))) * 437.5f, 1f);
            float halfLength = 0.5f * along.magnitude;
            float halfWidth = 0.5f * (across.magnitude - BoardGap);

            builder.UseSubmesh(submesh);
            builder.AddGrid(2, 2, (row, column) =>
            {
                float a = column == 0 ? -halfLength : halfLength;
                float b = row == 0 ? -halfWidth : halfWidth;
                Vector3 position = center + along.normalized * a + across.normalized * b;
                return new MeshVertex(position, normal, SurfaceTextures.WoodUv(a + cut * 7f, b + cut * 3f));
            });
        }

        /// <summary>The dark surface behind the boards that shows through the gaps.</summary>
        public static void AddGapFill(MeshBuilder builder, Vector3 boardFace, Vector3 halfRight, Vector3 halfUp, Vector3 normal)
        {
            builder.UseSubmesh(MatteSubmesh);
            AddQuad(builder, boardFace - normal * BoardGap, halfRight, halfUp, normal, Swatch.Rubber);
        }

        public static void AddWoodBox(MeshBuilder builder, Vector3 center, Vector3 size, Vector3 grain)
        {
            builder.UseSubmesh(WoodSubmesh);
            builder.AddBox(center, size, SurfaceTextures.WoodAlong(grain));
        }

        /// <summary>Uses the current submesh, because the lamp and the room number theirs differently.</summary>
        public static void AddQuad(MeshBuilder builder, Vector3 center, Vector3 halfRight, Vector3 halfUp, Vector3 normal, Swatch swatch)
        {
            AddQuad(builder, center, halfRight, halfUp, normal, (_, _) => TrimSheet.Uv(swatch, 0.5f, 0.5f));
        }

        /// <param name="uvAt">Texture coordinate for the position on the quad, 0..1 to the right and up.</param>
        public static void AddQuad(MeshBuilder builder, Vector3 center, Vector3 halfRight, Vector3 halfUp, Vector3 normal,
            Func<float, float, Vector2> uvAt)
        {
            builder.AddGrid(2, 2, (row, column) => new MeshVertex(
                center + (column == 0 ? -halfRight : halfRight) + (row == 0 ? -halfUp : halfUp), normal, uvAt(column, row)));
        }

        public static void AddBox(MeshBuilder builder, Vector3 center, Vector3 size, Swatch swatch)
        {
            Vector2 uv = TrimSheet.Uv(swatch, 0.5f, 0.5f);
            builder.UseSubmesh(MatteSubmesh);
            builder.AddBox(center, size, (_, _) => uv);
        }
    }
}
