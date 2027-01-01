using System.Collections.Generic;
using Billiards.Core;
using UnityEngine;

namespace Billiards.EditorTools
{
    /// <summary>
    /// A cushion: one cross-section swept from pocket to pocket and closed with a flat facing at each end.
    /// The nose and facings are exactly the collision edges. Where a facing reaches the hole, the cushion
    /// ends behind the leather lining instead of hanging over the pocket.
    /// </summary>
    public sealed class CushionArt
    {
        /// <summary>How far behind the edge of the hole the cut-off corner lies.</summary>
        private const float CutClearance = 0.004f;

        private const float BaseDepth = 0.013f;
        private const float SeamHeight = 0.0025f;

        /// <summary>
        /// Normal of everything below the nose (towards play, up). It points down a little further than the surface
        /// really does, so the lamp only grazes it: the face stays clearly darker than the top, but not black.
        /// </summary>
        private static readonly Vector2 FaceNormal = new Vector2(0.9f, -0.44f);

        /// <summary>One edge along the cushion: depth from nose (0) to back (1), height, normal (towards play, up).</summary>
        private readonly struct Edge
        {
            public readonly float Depth;
            public readonly float Height;
            public readonly Vector2 Normal;

            public Edge(float metresBehindNose, float height, Vector2 normal)
            {
                Depth = metresBehindNose / Table.Spec.CushionDepth;
                Height = height;
                Normal = normal;
            }
        }

        /// <summary>One end of the cushion, where it meets a pocket.</summary>
        private readonly struct End
        {
            private readonly Vector2 nose;
            private readonly Vector2 back;
            private readonly Vector2 cutBack;

            /// <summary>Depth at which the facing reaches the hole.</summary>
            public readonly float CutDepth;

            public End(Vector2 nose, Vector2 back, Vector2 towardsMiddle)
            {
                this.nose = nose;
                this.back = back;
                CutDepth = 1f;
                cutBack = back;
                foreach (Pocket pocket in Table.Geometry.Pockets)
                {
                    float length = PocketArt.FacingLength(nose, back, pocket);
                    if (length >= 1f) continue;
                    CutDepth = length;
                    while ((cutBack - pocket.Center).magnitude < pocket.Radius + CutClearance) cutBack += towardsMiddle * 0.0005f;
                }
            }

            public Vector2 Facing => (back - nose).normalized;

            public Vector2 NormalTowards(Vector2 direction)
            {
                Vector2 normal = Vector2.Perpendicular(Facing);
                return Vector2.Dot(normal, direction) < 0f ? -normal : normal;
            }

            public Vector2 PointAt(float depth)
            {
                if (depth <= CutDepth) return Vector2.Lerp(nose, back, depth);
                return Vector2.Lerp(Vector2.Lerp(nose, back, CutDepth), cutBack, (depth - CutDepth) / (1f - CutDepth));
            }
        }

        // Slopes down from the rail to a narrow round nose, exactly at the collision edge, then cuts back below it.
        private static Edge[] Profile()
        {
            float nose = Table.Spec.CushionHeight;
            return new[]
            {
                new Edge(BaseDepth, 0f, FaceNormal),
                new Edge(0.0018f, nose - 0.0035f, FaceNormal),
                new Edge(0.0003f, nose - 0.0012f, new Vector2(0.95f, -0.3f)),
                new Edge(0f, nose, new Vector2(1f, 0.1f)),
                new Edge(0.001f, nose + 0.0017f, new Vector2(0.8f, 0.6f)),
                new Edge(0.0032f, nose + 0.0031f, new Vector2(0.35f, 0.94f)),
                new Edge(0.008f, nose + 0.0042f, new Vector2(0.17f, 1f)),
                new Edge(Table.Spec.CushionDepth, 0.0475f, new Vector2(0.17f, 1f))
            };
        }

        /// <summary>From this edge on, the profile runs over the top and depth only increases.</summary>
        private const int FirstTopEdge = 7;

        private readonly Vector2 along;
        private readonly Vector2 towardsPlay;
        private readonly End start;
        private readonly End end;
        private readonly List<Edge> edges = new List<Edge>(Profile());

        private CushionArt(CushionShape shape)
        {
            along = (shape.NoseEnd - shape.NoseStart).normalized;
            Vector2 toBack = shape.BackStart - shape.NoseStart;
            towardsPlay = -(toBack - along * Vector2.Dot(toBack, along)).normalized;
            start = new End(shape.NoseStart, shape.BackStart, along);
            end = new End(shape.NoseEnd, shape.BackEnd, -along);

            AddEdgeAtDepth(start.CutDepth);
            AddEdgeAtDepth(end.CutDepth);
        }

        public static void AddCushion(MeshBuilder builder, CushionShape shape)
        {
            var cushion = new CushionArt(shape);
            builder.UseSubmesh(TableArt.CushionSubmesh);
            cushion.AddSurface(builder);
            cushion.AddFacing(builder, cushion.start, -cushion.along);
            cushion.AddFacing(builder, cushion.end, cushion.along);

            builder.UseSubmesh(TableArt.MatteSubmesh);
            float baseDepth = BaseDepth / Table.Spec.CushionDepth;
            AddSeam(builder, cushion.start.PointAt(baseDepth), cushion.end.PointAt(baseDepth), cushion.towardsPlay);
            cushion.AddFacingSeam(builder, cushion.start, -cushion.along);
            cushion.AddFacingSeam(builder, cushion.end, cushion.along);
        }

        // A cut starts in the middle of the flat top, so the sweep needs an extra edge there.
        private void AddEdgeAtDepth(float depth)
        {
            int next = edges.FindIndex(FirstTopEdge, edge => edge.Depth >= depth - 0.0001f);
            if (Mathf.Abs(edges[next].Depth - depth) < 0.0001f) return;

            Edge before = edges[next - 1];
            Edge after = edges[next];
            float blend = (depth - before.Depth) / (after.Depth - before.Depth);
            edges.Insert(next, new Edge(
                depth * Table.Spec.CushionDepth,
                Mathf.Lerp(before.Height, after.Height, blend),
                Vector2.Lerp(before.Normal, after.Normal, blend)));
        }

        private void AddSurface(MeshBuilder builder)
        {
            builder.AddGrid(edges.Count, 2, (row, column) =>
            {
                Edge edge = edges[row];
                Vector2 point = (column == 0 ? start : end).PointAt(edge.Depth);
                Vector3 normal = TableSpace.ToWorld(towardsPlay * edge.Normal.x, edge.Normal.y);
                return Vertex(TableSpace.ToWorld(point, edge.Height), normal, Vector2.Dot(point, along), ProfileLength(row));
            });
        }

        private void AddFacing(MeshBuilder builder, End side, Vector2 outwards)
        {
            Vector3 normal = TableSpace.ToWorld(side.NormalTowards(outwards) * FaceNormal.x, FaceNormal.y);

            var outline = new List<MeshVertex>();
            foreach (Edge edge in edges)
            {
                if (edge.Depth <= side.CutDepth + 0.0001f) AddCorner(edge.Depth, edge.Height);
            }
            AddCorner(side.CutDepth, 0f);
            builder.AddPolygon(outline.ToArray());

            void AddCorner(float depth, float height)
            {
                Vector2 point = side.PointAt(depth);
                outline.Add(Vertex(TableSpace.ToWorld(point, height), normal, Vector2.Dot(point, side.Facing), height));
            }
        }

        private void AddFacingSeam(MeshBuilder builder, End side, Vector2 outwards)
        {
            Vector2 atNose = side.PointAt(BaseDepth / Table.Spec.CushionDepth);
            AddSeam(builder, atNose, side.PointAt(side.CutDepth), side.NormalTowards(outwards));
        }

        /// <summary>The thin dark line where a cushion meets the bed.</summary>
        private static void AddSeam(MeshBuilder builder, Vector2 from, Vector2 to, Vector2 normal)
        {
            const float gap = 0.0004f; // in front of the cushion, so the two don't fight for the same depth
            builder.AddGrid(2, 2, (row, column) => new MeshVertex(
                TableSpace.ToWorld((column == 0 ? from : to) + normal * gap, row * SeamHeight),
                TableSpace.ToWorld(normal),
                TrimSheet.Uv(Swatch.PocketWall, 0.5f, 1f)));
        }

        private static MeshVertex Vertex(Vector3 position, Vector3 normal, float right, float up)
        {
            return new MeshVertex(position, normal, SurfaceTextures.ClothUv(new Vector3(right, 0f, up)));
        }

        /// <summary>Distance along the cross-section, so the weave doesn't stretch on the steep nose.</summary>
        private float ProfileLength(int row)
        {
            float length = 0f;
            for (int i = 1; i <= row; i++)
            {
                float depth = (edges[i].Depth - edges[i - 1].Depth) * Table.Spec.CushionDepth;
                length += new Vector2(depth, edges[i].Height - edges[i - 1].Height).magnitude;
            }
            return length;
        }
    }
}
