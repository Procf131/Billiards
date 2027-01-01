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

        /// <summary>Only used by tables with nets.</summary>
        public const int NetSubmesh = 6;

        public const float FloorHeight = -0.8f;
        public const float RailHeight = 0.048f;

        private const float LegTop = -0.2f;

        /// <summary>Builds the table that <see cref="Table.Spec"/> describes.</summary>
        public static void Build(MeshBuilder builder, TableStyle style)
        {
            builder.UseSubmesh(ClothSubmesh);
            AddCloth(builder);

            foreach (CushionShape cushion in Table.Geometry.Cushions) CushionArt.AddCushion(builder, cushion);

            TableMarkings.Add(builder);
            foreach (Pocket pocket in Table.Geometry.Pockets) PocketArt.AddPocket(builder, pocket, style);

            RailArt.AddRails(builder, style);
            AddLegs(builder, style);
        }

        // TableGeometry lists the pockets clockwise, so joining their arcs in order gives the bed outline.
        private static void AddCloth(MeshBuilder builder)
        {
            var outline = new List<MeshVertex>();
            foreach (Pocket pocket in Table.Geometry.Pockets)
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

        private static void AddLegs(MeshBuilder builder, TableStyle style)
        {
            float x = Table.Spec.HalfLength - 0.035f;
            float z = Table.Spec.HalfWidth - 0.0325f;
            float[] along = style.HasTurnedLegs ? new[] { -x, -x / 3f, x / 3f, x } : new[] { -x, x };
            foreach (float at in along)
            {
                AddLeg(builder, new Vector3(at, FloorHeight, z), style);
                AddLeg(builder, new Vector3(at, FloorHeight, -z), style);
            }
        }

        private static void AddLeg(MeshBuilder builder, Vector3 foot, TableStyle style)
        {
            const float height = LegTop - FloorHeight;
            builder.UseSubmesh(SideWoodSubmesh);
            if (style.HasTurnedLegs)
            {
                builder.AddLathe(foot, Vector3.up, TurnedLeg, 20, (around, row) =>
                    SurfaceTextures.WoodUv(TurnedLeg[row].y, around * 0.45f));
                return;
            }

            const float footHeight = 0.025f;
            var size = new Vector3(0.16f, height - footHeight, 0.16f);
            builder.AddBox(foot + Vector3.up * (footHeight + size.y * 0.5f), size, SurfaceTextures.WoodAlong(Vector3.up), 0.7f);

            builder.UseSubmesh(MatteSubmesh);
            builder.AddLathe(foot, Vector3.up, new[] { new Vector2(0.04f, 0f), new Vector2(0.032f, footHeight) }, 12, false, Swatch.Brass);
        }

        /// <summary>Points as (radius, height above the floor): foot, tapered shaft, collar and block.</summary>
        private static readonly Vector2[] TurnedLeg =
        {
            new Vector2(0.05f, 0f), new Vector2(0.062f, 0.02f), new Vector2(0.062f, 0.05f), new Vector2(0.045f, 0.07f),
            new Vector2(0.05f, 0.09f), new Vector2(0.078f, 0.36f), new Vector2(0.082f, 0.41f), new Vector2(0.066f, 0.43f),
            new Vector2(0.085f, 0.45f), new Vector2(0.085f, 0.47f), new Vector2(0.07f, 0.49f), new Vector2(0.09f, 0.52f),
            new Vector2(0.09f, LegTop - FloorHeight)
        };
    }
}
