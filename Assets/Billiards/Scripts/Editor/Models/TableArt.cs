using System.Collections.Generic;
using Billiards.Core;
using UnityEngine;

namespace Billiards.EditorTools
{
    /// <summary>
    /// The whole table as one mesh with one submesh per material. Outlines come from TableGeometry,
    /// so the visible cushions and pockets are exactly the ones the balls collide with.
    /// </summary>
    public static class TableArt
    {
        public const int ClothSubmesh = 0;
        public const int CushionSubmesh = 1;
        public const int WoodSubmesh = 2;
        public const int TrimSubmesh = 3;

        /// <summary>Outer sides and legs: wood without reflections, which would mirror the cloth out there.</summary>
        public const int SideWoodSubmesh = 4;

        /// <summary>Pocket holes and seams: nothing may shine in there.</summary>
        public const int MatteSubmesh = 5;

        public const float FloorHeight = -0.8f;
        public const float RailHeight = 0.048f;

        /// <summary>Thin markings float just above the cloth instead of fighting it for the same depth.</summary>
        private const float MarkingHeight = 0.0004f;

        public static void Build(MeshBuilder builder)
        {
            builder.UseSubmesh(ClothSubmesh);
            AddCloth(builder);

            foreach (CushionShape cushion in TableGeometry.Cushions) CushionArt.AddCushion(builder, cushion);

            builder.UseSubmesh(MatteSubmesh);
            AddMarkings(builder);
            foreach (Pocket pocket in TableGeometry.Pockets) PocketArt.AddPocket(builder, pocket);

            RailArt.AddRails(builder);
            AddLegs(builder);
        }

        // TableGeometry lists the pockets clockwise, so joining their arcs in order gives the bed outline.
        private static void AddCloth(MeshBuilder builder)
        {
            var outline = new List<MeshVertex>();
            foreach (Pocket pocket in TableGeometry.Pockets)
            {
                foreach (Vector2 point in PocketArt.ClothEdge(pocket))
                {
                    Vector3 position = TableSpace.ToWorld(point);
                    outline.Add(new MeshVertex(position, Vector3.up, SurfaceTextures.ClothUv(position)));
                }
                PocketArt.AddClothLip(builder, pocket);
            }
            builder.AddPolygon(outline.ToArray());
        }

        private static void AddMarkings(MeshBuilder builder)
        {
            const float halfLine = 0.0015f;
            const float halfWidth = TableSpec.HalfWidth + 0.014f; // tuck the ends under the cushions
            const float x = TableSpec.HeadStringX;
            AddFlat(builder, Swatch.ClothLine, MarkingHeight, new[]
            {
                new Vector2(x - halfLine, -halfWidth), new Vector2(x + halfLine, -halfWidth),
                new Vector2(x + halfLine, halfWidth), new Vector2(x - halfLine, halfWidth)
            });

            const int spotSides = 16;
            const float spotRadius = 0.006f;
            var spot = new Vector2[spotSides];
            for (int i = 0; i < spotSides; i++) spot[i] = TableSpec.FootSpot + Shapes.OnCircle(i * 360f / spotSides) * spotRadius;
            AddFlat(builder, Swatch.ClothLine, MarkingHeight, spot);
        }

        private static void AddFlat(MeshBuilder builder, Swatch swatch, float height, Vector2[] outline)
        {
            builder.AddPolygon(System.Array.ConvertAll(outline, point =>
                new MeshVertex(TableSpace.ToWorld(point, height), Vector3.up, TrimSheet.Uv(swatch, 0.5f, 0.5f))));
        }

        private static void AddLegs(MeshBuilder builder)
        {
            const float top = -0.2f;
            const float footHeight = 0.025f;
            const float bottom = FloorHeight + footHeight;
            var size = new Vector3(0.16f, top - bottom, 0.16f);

            for (int i = 0; i < 4; i++)
            {
                float x = i < 2 ? 0.93f : -0.93f;
                float z = i % 2 == 0 ? 0.45f : -0.45f;

                builder.UseSubmesh(SideWoodSubmesh);
                builder.AddBox(new Vector3(x, (top + bottom) * 0.5f, z), size, SurfaceTextures.WoodAlong(Vector3.up), 0.7f);

                builder.UseSubmesh(MatteSubmesh);
                var foot = new[] { new Vector2(0.04f, 0f), new Vector2(0.032f, footHeight) };
                builder.AddLathe(new Vector3(x, FloorHeight, z), Vector3.up, foot, 12, false, Swatch.Brass);
            }
        }
    }
}
