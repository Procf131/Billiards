using System;
using System.Collections.Generic;
using Billiards.Core;
using UnityEngine;

namespace Billiards.EditorTools
{
    /// <summary>
    /// A pocket: the cloth rolling over the edge of a black hole, and around the part of the hole that cuts
    /// into the wooden rail a leather rim. A black liner, or on a snooker table a net, hangs from the rim down
    /// past the cloth, so there is no gap to look through.
    /// </summary>
    public static class PocketArt
    {
        /// <summary>The rail is cut a little narrower than the ring, so the ring covers the cut edge.</summary>
        public const float RailCutMargin = RimWidth - 0.003f;

        private const float RimWidth = 0.014f;
        private const float LeatherWidth = 0.01f;
        private const float LipRadius = 0.004f;
        private const float ArcStep = 7.5f;

        /// <summary>The rim stands a little higher than the rails and castings around it.</summary>
        private const float RimHeight = TableArt.RailHeight + 0.0025f;

        /// <summary>Where the rounded leather turns into the liner.</summary>
        private const float LinerTop = RimHeight - 0.007f;

        /// <summary>The rim ends are closed down to here, which is below the top of the cushions.</summary>
        private const float RimEndBottom = 0.04f;

        /// <summary>One ring of a pocket surface: offset from the hole radius, height, and normal (outwards, up).</summary>
        private readonly struct Ring
        {
            public readonly float Offset;
            public readonly float Height;
            public readonly Vector2 Normal;

            public Ring(float offset, float height, float outwards, float up)
            {
                Offset = offset;
                Height = height;
                Normal = new Vector2(outwards, up);
            }
        }

        private static readonly Ring[] Lip =
        {
            new Ring(LipRadius, 0f, 0f, 1f),
            new Ring(LipRadius * 0.3f, -LipRadius * 0.3f, -1f, 1f),
            new Ring(0f, -LipRadius, -1f, 0f),
            new Ring(0f, -0.01f, -1f, 0f)
        };

        private static readonly Ring[] Cup =
        {
            new Ring(0.002f, -0.006f, -1f, 0f),
            new Ring(-0.004f, -0.11f, -1f, 0f),
            new Ring(-1f, -0.11f, 0f, 1f) // clamped to the centre of the hole
        };

        private static readonly Ring[] Liner =
        {
            new Ring(0.0004f, LinerTop, -1f, 0f),
            new Ring(-0.0005f, LinerTop - 0.011f, -1f, 0f),
            new Ring(-0.0005f, -0.03f, -1f, 0f)
        };

        private static readonly Ring[] Leather =
        {
            new Ring(0.0004f, LinerTop, -1f, 0.1f),
            new Ring(0.0015f, RimHeight - 0.003f, -0.8f, 0.6f),
            new Ring(0.0045f, RimHeight - 0.0003f, -0.2f, 1f),
            new Ring(LeatherWidth, RimHeight - 0.0005f, 0.2f, 1f)
        };

        private static readonly Ring[] RimEdge =
        {
            new Ring(LeatherWidth, RimHeight - 0.0005f, -0.3f, 1f),
            new Ring(LeatherWidth + 0.0025f, RimHeight - 0.0005f, 0.4f, 1f)
        };

        /// <summary>Dark outer side of the rim, so that a brass edge stays a thin line from every direction.</summary>
        private static readonly Ring[] Skirt =
        {
            new Ring(LeatherWidth + 0.0025f, RimHeight - 0.0005f, 1f, 0.6f),
            new Ring(RimWidth, RimHeight - 0.007f, 1f, 0.3f)
        };

        // ---- Cloth ----

        /// <summary>The bed outline around one hole, from the rail before it to the rail after it (clockwise).</summary>
        public static Vector2[] ClothEdge(Pocket pocket)
        {
            Arc arc = ClothArc(pocket);
            var points = new Vector2[arc.Columns];
            for (int i = 0; i < points.Length; i++) points[i] = OnPocket(pocket, arc.AngleAt(i, LipRadius), LipRadius);
            return points;
        }

        public static void AddClothLip(MeshBuilder builder, Pocket pocket)
        {
            Vector3 center = TableSpace.ToWorld(pocket.Center);
            AddRings(builder, pocket, Lip, ClothArc(pocket), (position, _, _) =>
            {
                // Continues the weave of the bed down into the hole instead of smearing it.
                Vector3 outwards = Vector3.ProjectOnPlane(position - center, Vector3.up).normalized;
                return SurfaceTextures.ClothUv(position + outwards * position.y);
            });
        }

        // ---- Hole and rim ----

        public static void AddPocket(MeshBuilder builder, Pocket pocket, TableStyle style)
        {
            var rim = new Arc(OutwardAngle(pocket), offset => HalfRimAngle(pocket, offset));

            builder.UseSubmesh(style.HasNets ? TableArt.NetSubmesh : TableArt.MatteSubmesh);
            var fullCircle = new Arc(0f, _ => 180f);
            AddRings(builder, pocket, Cup, fullCircle, WallUv(fullCircle));
            AddRings(builder, pocket, Liner, rim, WallUv(rim));

            builder.UseSubmesh(style.FittingsSubmesh);
            AddRings(builder, pocket, Leather, rim, Trim(style.Rim));
            AddRings(builder, pocket, RimEdge, rim, Trim(style.RimEdge));
            AddRings(builder, pocket, Skirt, rim, Trim(style.Rim));
            AddRimEnd(builder, pocket, rim, 0, style.Rim);
            AddRimEnd(builder, pocket, rim, rim.Columns - 1, style.Rim);

            Func<Vector3, float, float, Vector2> WallUv(Arc arc)
            {
                if (!style.HasNets) return LinerUv;
                return (position, around, _) => NetUv(position, arc.AngleAt(around, 0f), pocket);
            }
        }

        /// <summary>Closes one end of the rim. The cap lies in the plane of the cushion facing, flush with it.</summary>
        private static void AddRimEnd(MeshBuilder builder, Pocket pocket, Arc rim, int column, Swatch swatch)
        {
            Vector2 inside = PointAt(Leather[0].Offset);
            Vector2 outside = PointAt(RimWidth);
            Vector2 normal = Vector2.Perpendicular(outside - inside);
            Vector2 rimBody = PointAt(0f, column == 0 ? 1 : column - 1);
            if (Vector2.Dot(normal, rimBody - inside) > 0f) normal = -normal;

            var outline = new List<MeshVertex> { Vertex(inside, RimEndBottom) };
            foreach (Ring ring in Leather) outline.Add(Vertex(PointAt(ring.Offset), ring.Height));
            foreach (Ring ring in Skirt) outline.Add(Vertex(PointAt(ring.Offset), ring.Height));
            outline.Add(Vertex(outside, RimEndBottom));
            builder.AddPolygon(outline.ToArray());

            Vector2 PointAt(float offset, int at = -1) => OnPocket(pocket, rim.AngleAt(at < 0 ? column : at, offset), offset);
            MeshVertex Vertex(Vector2 point, float height) => new MeshVertex(
                TableSpace.ToWorld(point, height), TableSpace.ToWorld(normal), TrimSheet.Uv(swatch, 0.5f, 0.5f));
        }

        /// <summary>
        /// How far along a cushion facing (0 = nose, 1 = back) it meets a circle around a pocket, or 1 if it doesn't.
        /// </summary>
        /// <param name="offset">How much larger than the hole the circle is.</param>
        public static float FacingLength(Vector2 nose, Vector2 back, Pocket pocket, float offset = 0f)
        {
            // "Distance to the pocket centre = radius" is a quadratic in the position along the facing.
            Vector2 facing = back - nose;
            Vector2 fromCentre = nose - pocket.Center;
            float radius = pocket.Radius + offset;
            float a = facing.sqrMagnitude;
            float halfB = Vector2.Dot(fromCentre, facing);
            float c = fromCentre.sqrMagnitude - radius * radius;
            float discriminant = halfB * halfB - a * c;
            if (discriminant < 0f) return 1f;

            float entry = (-halfB - Mathf.Sqrt(discriminant)) / a;
            return entry > 0f ? Mathf.Min(entry, 1f) : 1f;
        }

        /// <summary>The rim runs from the cushion facing on one side of the pocket to the one on the other side.</summary>
        private static float HalfRimAngle(Pocket pocket, float offset)
        {
            foreach (CushionShape cushion in Table.Geometry.Cushions)
            {
                if (TryGetContactAngle(cushion.NoseStart, cushion.BackStart, pocket, offset, out float angle)
                    || TryGetContactAngle(cushion.NoseEnd, cushion.BackEnd, pocket, offset, out angle))
                {
                    return Mathf.Abs(Mathf.DeltaAngle(angle, OutwardAngle(pocket)));
                }
            }
            throw new InvalidOperationException("No cushion ends at this pocket.");
        }

        private static bool TryGetContactAngle(Vector2 nose, Vector2 back, Pocket pocket, float offset, out float angle)
        {
            float length = FacingLength(nose, back, pocket, offset);
            Vector2 contact = Vector2.Lerp(nose, back, length) - pocket.Center;
            angle = Mathf.Atan2(contact.y, contact.x) * Mathf.Rad2Deg;
            return length < 1f;
        }

        // ---- Shared ----

        /// <summary>Evenly spaced columns around a pocket. The width may differ per ring, so ends can be cut straight.</summary>
        private readonly struct Arc
        {
            public readonly int Columns;
            private readonly float middle;
            private readonly Func<float, float> halfAngleAt;

            public Arc(float middle, Func<float, float> halfAngleAt)
            {
                this.middle = middle;
                this.halfAngleAt = halfAngleAt;
                Columns = Mathf.CeilToInt(2f * halfAngleAt(0f) / ArcStep) + 1;
            }

            public float AngleAt(int column, float offset) => AngleAt(column / (Columns - 1f), offset);

            /// <param name="around">0..1 from one end to the other.</param>
            public float AngleAt(float around, float offset)
            {
                float half = halfAngleAt(offset);
                return middle + Mathf.Lerp(-half, half, around);
            }
        }

        private static void AddRings(MeshBuilder builder, Pocket pocket, Ring[] rings, Arc arc,
            Func<Vector3, float, float, Vector2> uvAt)
        {
            builder.AddGrid(rings.Length, arc.Columns, (row, column) =>
            {
                Ring ring = rings[row];
                float angle = arc.AngleAt(column, ring.Offset);
                Vector3 position = TableSpace.ToWorld(OnPocket(pocket, angle, ring.Offset), ring.Height);
                Vector3 normal = TableSpace.ToWorld(Shapes.OnCircle(angle) * ring.Normal.x, ring.Normal.y);
                return new MeshVertex(position, normal, uvAt(position, column / (arc.Columns - 1f), row / (rings.Length - 1f)));
            });
        }

        /// <summary>Leather brown right below the rim, then black: a pocket must read as a hole.</summary>
        private static Vector2 LinerUv(Vector3 position, float around, float along)
        {
            return TrimSheet.Uv(Swatch.PocketWall, around, Mathf.InverseLerp(LinerTop, LinerTop - 0.009f, position.y));
        }

        /// <summary>Whole meshes around the pocket and square ones downwards; the bottom is mapped flat.</summary>
        private static Vector2 NetUv(Vector3 position, float angle, Pocket pocket)
        {
            const float mesh = 0.021f;
            Vector2 fromCenter = TableSpace.ToTable(position) - pocket.Center;
            if (fromCenter.magnitude < pocket.Radius * 0.5f) return fromCenter / mesh;
            return new Vector2(angle / 360f * Mathf.Round(2f * Mathf.PI * pocket.Radius / mesh), position.y / mesh);
        }

        private static Func<Vector3, float, float, Vector2> Trim(Swatch swatch)
        {
            return (_, around, along) => TrimSheet.Uv(swatch, around, along);
        }

        private static Arc ClothArc(Pocket pocket)
        {
            float half = HalfBedAngle(pocket);
            return new Arc(OutwardAngle(pocket) + 180f, _ => half);
        }

        private static Vector2 OnPocket(Pocket pocket, float degrees, float offset)
        {
            return pocket.Center + Shapes.OnCircle(degrees) * Mathf.Max(0f, pocket.Radius + offset);
        }

        private static float OutwardAngle(Pocket pocket)
        {
            float x = pocket.IsCorner ? Mathf.Sign(pocket.Center.x) : 0f;
            return Mathf.Atan2(Mathf.Sign(pocket.Center.y), x) * Mathf.Rad2Deg;
        }

        /// <summary>Half of the arc that lies on the bed, before the circle runs into the wooden rails.</summary>
        private static float HalfBedAngle(Pocket pocket)
        {
            float toRail = Table.Spec.HalfWidth + Table.Spec.CushionDepth - Mathf.Abs(pocket.Center.y);
            float pastCentre = Mathf.Asin(toRail / (pocket.Radius + LipRadius)) * Mathf.Rad2Deg;
            return (pocket.IsCorner ? 45f : 90f) + pastCentre;
        }
    }
}
