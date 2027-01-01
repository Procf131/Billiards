using System.Collections.Generic;
using Billiards.Core;
using UnityEngine;

namespace Billiards.EditorTools
{
    /// <summary>
    /// One wooden rail with its diamond sights, the apron below it and half of the metal casting at each
    /// corner. It is built along x with the outside of the table towards +z, then turned into place.
    /// </summary>
    public sealed class RailArt
    {
        private const float CornerRadius = 0.05f;
        private const float OuterBevel = 0.014f;
        private const float ArcStep = 9f;

        /// <summary>A casting starts with a small chamfer.</summary>
        private const float CastingChamfer = 0.003f;

        /// <summary>A point on the outer outline of the table seen from above, and the direction out of the table.</summary>
        private readonly struct OutlinePoint
        {
            public readonly Vector2 Position;
            public readonly Vector2 Outward;

            public OutlinePoint(Vector2 position, Vector2 outward)
            {
                Position = position;
                Outward = outward;
            }
        }

        /// <summary>One edge along the outside: distance in from the outline, height, normal (outwards, up).</summary>
        private readonly struct Edge
        {
            public readonly float Inset;
            public readonly float Height;
            public readonly Vector2 Normal;

            public Edge(float inset, float height, float outwards, float up)
            {
                Inset = inset;
                Height = height;
                Normal = new Vector2(outwards, up).normalized;
            }
        }

        // Glossy: a wide round-over that catches the lamp.
        private static readonly Edge[] RoundOver =
        {
            new Edge(OuterBevel, TableArt.RailHeight, 0f, 1f),
            new Edge(OuterBevel * 0.62f, TableArt.RailHeight - OuterBevel * 0.076f, 0.38f, 0.92f),
            new Edge(OuterBevel * 0.29f, TableArt.RailHeight - OuterBevel * 0.29f, 1f, 1f),
            new Edge(OuterBevel * 0.076f, TableArt.RailHeight - OuterBevel * 0.62f, 0.92f, 0.38f),
            new Edge(0f, TableArt.RailHeight - OuterBevel, 1f, 0f)
        };

        // Not glossy. No normal points down: the light bouncing off the cloth would draw bright lines there.
        private static readonly Edge[] RailSide =
        {
            new Edge(0f, TableArt.RailHeight - OuterBevel, 1f, 0f),
            new Edge(0f, -0.035f, 1f, 0f),
            new Edge(0.024f, -0.047f, 1f, 0f)
        };

        private static readonly Edge[] Apron =
        {
            new Edge(0.024f, -0.047f, 1f, 0f),
            new Edge(0.024f, -0.21f, 1f, 0f),
            new Edge(0.034f, -0.225f, 1f, 0f)
        };

        private readonly MeshBuilder builder;
        private readonly TableStyle style;
        private readonly bool hasSidePocket;
        private readonly float[] sights;
        private readonly float inner;
        private readonly float outer;
        private readonly float outerEnd;
        private readonly float castingStart;
        private readonly Vector2 cornerPocket;
        private float grainOffset;

        /// <summary>Where the chamfer ends and the full height of the casting begins.</summary>
        private float CastingTopStart => castingStart + CastingChamfer;

        /// <param name="halfLength">Half of the playing area along this rail.</param>
        /// <param name="halfWidth">Half of the playing area across the table.</param>
        private RailArt(MeshBuilder builder, TableStyle style, float halfLength, float halfWidth, bool hasSidePocket, float[] sights)
        {
            this.builder = builder;
            this.style = style;
            this.hasSidePocket = hasSidePocket;
            this.sights = sights;
            inner = halfWidth + Table.Spec.CushionDepth;
            outer = inner + Table.Spec.RailWidth;
            outerEnd = halfLength + Table.Spec.CushionDepth + Table.Spec.RailWidth;
            cornerPocket = new Vector2(halfLength + Table.Spec.CornerPocketOffset, halfWidth + Table.Spec.CornerPocketOffset);
            castingStart = cornerPocket.x - style.CornerReach;
        }

        private static float CornerCut => Table.Spec.CornerPocketRadius + PocketArt.RailCutMargin;
        private static float SideCut => Table.Spec.SidePocketRadius + PocketArt.RailCutMargin;
        private static Vector2 SidePocket => new Vector2(0f, Table.Spec.HalfWidth + Table.Spec.SidePocketOffset);

        /// <summary>Edges that face diagonally upwards get the lighter end of the colour band, as if worn and lit.</summary>
        private Vector2 CastingUv(Vector3 normal)
        {
            normal.Normalize();
            return TrimSheet.Uv(style.Corner, 0.5f, 2f * normal.y * new Vector2(normal.x, normal.z).magnitude);
        }

        public static void AddRails(MeshBuilder builder, TableStyle style)
        {
            // Diamonds divide the length into eight and the width into four; the pockets take the other marks.
            float length = Table.Spec.HalfLength;
            float width = Table.Spec.HalfWidth;
            float[] longSights = { -0.75f * length, -0.5f * length, -0.25f * length, 0.25f * length, 0.5f * length, 0.75f * length };
            float[] shortSights = { -0.5f * width, 0f, 0.5f * width };
            var longRail = new RailArt(builder, style, length, width, true, longSights);
            var shortRail = new RailArt(builder, style, width, length, false, shortSights);

            for (int turn = 0; turn < 4; turn++)
            {
                builder.QuarterTurns = turn;
                (turn % 2 == 0 ? longRail : shortRail).Add(turn * 0.31f);
            }
            builder.QuarterTurns = 0;
        }

        private void Add(float woodOffset)
        {
            grainOffset = woodOffset;
            AddWood();
            AddHalfCasting(-1f);
            AddHalfCasting(1f);
            if (!style.HasSights) return;

            builder.UseSubmesh(TableArt.TrimSubmesh);
            foreach (float sight in sights) AddSight(new Vector2(sight, (inner + outer) * 0.5f));
        }

        // ---- Wood ----

        private void AddWood()
        {
            OutlinePoint[] straight = { Straight(-castingStart), Straight(castingStart) };
            builder.UseSubmesh(TableArt.SideWoodSubmesh);
            AddOutside(RailSide, straight, false);
            var around = new List<OutlinePoint>(CornerOutline(-1f));
            around.Reverse();
            around.AddRange(CornerOutline(1f));
            AddOutside(Apron, around, false);

            builder.UseSubmesh(TableArt.WoodSubmesh);
            AddOutside(RoundOver, straight, false);
            AddWoodTop();
            if (hasSidePocket)
            {
                // These ends are hidden below the pocket rim.
                AddInnerEdge(-castingStart, -SideCut * 0.9f, false);
                AddInnerEdge(SideCut * 0.9f, castingStart, false);
            }
            else
            {
                AddInnerEdge(-castingStart, castingStart, false);
            }
        }

        private void AddWoodTop()
        {
            var outline = new List<Vector2>
            {
                new Vector2(-castingStart, inner), new Vector2(-castingStart, outer - OuterBevel),
                new Vector2(castingStart, outer - OuterBevel), new Vector2(castingStart, inner)
            };
            if (hasSidePocket)
            {
                float angle = PocketEdgeAngle(SidePocket, SideCut, inner);
                AddArc(outline, SidePocket, SideCut, angle, 180f - angle);
            }
            AddTop(outline, false);
        }

        // ---- Corner casting ----

        /// <summary>Half of the casting around a corner pocket; the next rail adds the other half.</summary>
        private void AddHalfCasting(float side)
        {
            OutlinePoint[] corner = CornerOutline(side);
            builder.UseSubmesh(TableArt.MatteSubmesh);
            AddOutside(RailSide, corner, true);

            builder.UseSubmesh(style.FittingsSubmesh);
            AddOutside(RoundOver, corner, true);
            AddInnerEdge(side * CastingTopStart, side * (cornerPocket.x - CornerCut * 0.9f), true);
            AddCastingChamfer(side);

            float edge = inner - style.CornerRise;
            var outline = new List<Vector2> { new Vector2(CastingTopStart, edge) };
            foreach (OutlinePoint point in CornerOutline(1f)) outline.Add(point.Position - point.Outward * OuterBevel);
            AddArc(outline, cornerPocket, CornerCut, 45f, 180f - PocketEdgeAngle(cornerPocket, CornerCut, edge));
            AddTop(outline.ConvertAll(point => Mirror(point, side)), true);
        }

        /// <summary>The narrow slope where the casting rises out of the wood.</summary>
        private void AddCastingChamfer(float side)
        {
            // Cross-section of the rail as (distance across, height) with the normal in the same plane.
            var section = new List<(Vector2 point, Vector2 normal)>
            {
                (new Vector2(inner, 0.03f), Vector2.left),
                (new Vector2(inner, TableArt.RailHeight), new Vector2(-1f, 1f))
            };
            foreach (Edge edge in RoundOver) section.Add((new Vector2(outer - edge.Inset, edge.Height), edge.Normal));

            section.Add((new Vector2(outer, -0.035f), Vector2.right));

            builder.AddGrid(section.Count, 2, (row, column) =>
            {
                Vector2 normal = section[row].normal.normalized;
                Vector2 point = section[row].point + normal * (column * style.CornerRise);
                float x = side * (castingStart + column * CastingChamfer);
                var slope = new Vector3(-side, normal.y, normal.x);
                return new MeshVertex(new Vector3(x, point.y, point.x), slope, CastingUv(slope));
            });
        }

        // ---- Parts shared by wood and casting ----

        private void AddOutside(Edge[] edges, IReadOnlyList<OutlinePoint> outline, bool isCasting)
        {
            builder.AddGrid(edges.Length, outline.Count, (row, column) =>
            {
                Edge edge = edges[row];
                OutlinePoint point = outline[column];
                Vector3 position = TableSpace.ToWorld(point.Position - point.Outward * edge.Inset, edge.Height);
                Vector3 normal = TableSpace.ToWorld(point.Outward * edge.Normal.x, edge.Normal.y);
                return Vertex(position, normal, outer - edge.Inset + TableArt.RailHeight - edge.Height, isCasting);
            });
        }

        private void AddTop(List<Vector2> outline, bool isCasting)
        {
            builder.AddPolygon(outline.ConvertAll(point =>
                Vertex(TableSpace.ToWorld(point, TableArt.RailHeight), Vector3.up, point.y, isCasting)).ToArray());
        }

        /// <summary>The visible step between the cushions and the top of the rail.</summary>
        private void AddInnerEdge(float fromX, float toX, bool isCasting)
        {
            float top = TableArt.RailHeight + (isCasting ? style.CornerRise : 0f);
            builder.AddGrid(2, 2, (row, column) =>
            {
                float height = row == 0 ? 0.03f : top;
                return Vertex(new Vector3(column == 0 ? fromX : toX, height, inner), Vector3.back, inner + height, isCasting);
            });
        }

        private MeshVertex Vertex(Vector3 position, Vector3 normal, float acrossGrain, bool isCasting)
        {
            if (isCasting) return new MeshVertex(position + normal.normalized * style.CornerRise, normal, CastingUv(normal));
            return new MeshVertex(position, normal, SurfaceTextures.WoodUv(position.x + grainOffset, acrossGrain + grainOffset));
        }

        /// <summary>A shallow four-sided pyramid, so each diamond catches the light on one facet.</summary>
        private void AddSight(Vector2 center)
        {
            const float halfLength = 0.011f;
            const float halfWidth = 0.006f;
            const float height = 0.0008f;
            Vector2 uv = TrimSheet.Uv(Swatch.Ivory, 0.5f, 0.5f);
            Vector3 top = TableSpace.ToWorld(center, TableArt.RailHeight + height);
            Vector2[] corners =
            {
                new Vector2(0f, halfLength), new Vector2(halfWidth, 0f), new Vector2(0f, -halfLength), new Vector2(-halfWidth, 0f)
            };

            for (int i = 0; i < corners.Length; i++)
            {
                Vector3 a = TableSpace.ToWorld(center + corners[i], TableArt.RailHeight);
                Vector3 b = TableSpace.ToWorld(center + corners[(i + 1) % corners.Length], TableArt.RailHeight);
                Vector3 normal = Vector3.Cross(b - top, a - top);
                if (normal.y < 0f) normal = -normal;
                builder.AddPolygon(new MeshVertex(top, normal, uv), new MeshVertex(a, normal, uv), new MeshVertex(b, normal, uv));
            }
        }

        // ---- Outlines ----

        private OutlinePoint Straight(float x) => new OutlinePoint(new Vector2(x, outer), Vector2.up);

        /// <summary>From the start of the casting along the rail to the middle of the rounded corner.</summary>
        private OutlinePoint[] CornerOutline(float side)
        {
            var points = new List<OutlinePoint> { Straight(side * CastingTopStart) };
            var center = new Vector2(outerEnd - CornerRadius, outer - CornerRadius);
            foreach (float angle in Shapes.Angles(90f, 45f, ArcStep))
            {
                Vector2 outward = Shapes.OnCircle(angle);
                points.Add(new OutlinePoint(Mirror(center + outward * CornerRadius, side), Mirror(outward, side)));
            }
            return points.ToArray();
        }

        private static Vector2 Mirror(Vector2 point, float side) => new Vector2(point.x * side, point.y);

        /// <summary>Angle at which a pocket circle crosses a line parallel to the rail.</summary>
        private static float PocketEdgeAngle(Vector2 pocket, float radius, float across)
        {
            return Mathf.Asin((across - pocket.y) / radius) * Mathf.Rad2Deg;
        }

        private static void AddArc(List<Vector2> outline, Vector2 center, float radius, float from, float to)
        {
            foreach (float angle in Shapes.Angles(from, to, ArcStep)) outline.Add(center + Shapes.OnCircle(angle) * radius);
        }
    }
}
