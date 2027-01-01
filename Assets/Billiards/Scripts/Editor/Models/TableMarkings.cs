using System;
using System.Collections.Generic;
using Billiards.Core;
using UnityEngine;

namespace Billiards.EditorTools
{
    /// <summary>Lines and spots on the cloth: head string and foot spot, or baulk line, D and the colours' spots.</summary>
    public static class TableMarkings
    {
        /// <summary>They float just above the cloth instead of fighting it for the same depth.</summary>
        private const float Height = 0.0004f;
        private const float HalfLine = 0.0015f;
        private const float ArcStep = 5f;

        public static void Add(MeshBuilder builder)
        {
            builder.UseSubmesh(TableArt.MatteSubmesh);
            AddHeadString(builder);
            if (Table.Spec.DRadius > 0f)
            {
                AddD(builder);
                for (int colour = SnookerSet.Yellow; colour <= SnookerSet.Black; colour++) AddSpot(builder, SnookerSet.SpotOf(colour));
            }
            else
            {
                AddSpot(builder, Table.Spec.FootSpot);
            }
        }

        private static void AddHeadString(MeshBuilder builder)
        {
            float halfWidth = Table.Spec.HalfWidth + 0.014f; // tuck the ends under the cushions
            float x = Table.Spec.HeadStringX;
            AddFlat(builder, new[]
            {
                new Vector2(x - HalfLine, -halfWidth), new Vector2(x + HalfLine, -halfWidth),
                new Vector2(x + HalfLine, halfWidth), new Vector2(x - HalfLine, halfWidth)
            });
        }

        /// <summary>The half circle behind the baulk line.</summary>
        private static void AddD(MeshBuilder builder)
        {
            var center = new Vector2(Table.Spec.HeadStringX, 0f);
            var outline = new List<Vector2>();
            foreach (float angle in Shapes.Angles(90f, 270f, ArcStep)) outline.Add(center + Shapes.OnCircle(angle) * (Table.Spec.DRadius + HalfLine));
            foreach (float angle in Shapes.Angles(270f, 90f, ArcStep)) outline.Add(center + Shapes.OnCircle(angle) * (Table.Spec.DRadius - HalfLine));
            AddFlat(builder, outline.ToArray());
        }

        private static void AddSpot(MeshBuilder builder, Vector2 center)
        {
            const float radius = 0.006f;
            AddFlat(builder, Array.ConvertAll(Shapes.Angles(0f, 337.5f, 22.5f), angle => center + Shapes.OnCircle(angle) * radius));
        }

        private static void AddFlat(MeshBuilder builder, Vector2[] outline)
        {
            builder.AddPolygon(Array.ConvertAll(outline, point =>
                new MeshVertex(TableSpace.ToWorld(point, Height), Vector3.up, TrimSheet.Uv(Swatch.ClothLine, 0.5f, 0.5f))));
        }
    }
}
