using System;
using System.Collections.Generic;
using Billiards.Core;
using UnityEngine;

namespace Billiards.EditorTools
{
    /// <summary>
    /// A pocket: the cloth rolling over the edge of a black hole, and around the part of the hole that cuts
    /// into the wooden rail a leather collar. A black liner, or on a snooker table a net, hangs from it down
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
        private const float CollarStep = 3f;

        /// <summary>The rim stands a little higher than the rails and castings around it.</summary>
        private const float RimHeight = TableArt.RailHeight + 0.0025f;

        /// <summary>Where the rounded leather turns into the liner.</summary>
        private const float LinerTop = RimHeight - 0.007f;

        /// <summary>Over this arc each end of the collar runs out into the top of the cushion.</summary>
        private const float TaperArc = 12f;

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

        /// <summary>The upper part of the hole below the cloth, where a net can be seen.</summary>
        private static readonly Ring[] Wall =
        {
            new Ring(0.002f, -0.006f, -1f, 0f),
            new Ring(0.002f, -0.045f, -1f, 0f)
        };

        /// <summary>Everything further down is black in any case.</summary>
        private static readonly Ring[] Bottom =
        {
            new Ring(0.002f, -0.045f, -1f, 0f),
            new Ring(-0.004f, -0.11f, -1f, 0f),
            new Ring(-1f, -0.11f, 0f, 1f) // clamped to the centre of the hole
        };

        private static readonly Ring[] Liner =
        {
            new Ring(0.0004f, LinerTop, -1f, 0f),
            new Ring(-0.0005f, LinerTop - 0.011f, -1f, 0f),
            new Ring(-0.0005f, -0.03f, -1f, 0f)
        };

        // The collar of a pool pocket: rounded leather, a thin brass edge and a dark outer side.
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

        /// <summary>The collar of a snooker pocket: one round leather roll.</summary>
        private static readonly Ring[] Roll = BuildRoll();

        private static Ring[] BuildRoll()
        {
            const float halfWidth = 0.008f;
            const float height = 0.007f;
            const float bottom = TableArt.RailHeight - 0.002f;
            return Array.ConvertAll(Shapes.Angles(180f, 0f, 20f), angle =>
            {
                Vector2 circle = Shapes.OnCircle(angle);
                return new Ring(halfWidth * (1f + circle.x), bottom + height * circle.y, circle.x, circle.y);
            });
        }

        // ---- Cloth ----

        /// <summary>The bed outline around one hole, from the rail before it to the rail after it (clockwise).</summary>
        public static Vector2[] ClothEdge(Pocket pocket)
        {
            Arc arc = ClothArc(pocket);
            var points = new Vector2[arc.Columns];
            for (int i = 0; i < points.Length; i++) points[i] = OnPocket(pocket, arc.AngleAt(i), LipRadius);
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
            var hole = new Arc(0f, 180f, ArcStep);
            builder.UseSubmesh(TableArt.MatteSubmesh);
            AddRings(builder, pocket, Bottom, hole, LinerUv);
            if (style.HasNets) builder.UseSubmesh(TableArt.NetSubmesh);
            AddRings(builder, pocket, Wall, hole, WallUv(hole));

            var collar = new Arc(OutwardAngle(pocket), HalfCollarAngle(pocket, out float cushionTop), CollarStep);
            AddCollarRings(builder, pocket, Liner, collar, cushionTop, WallUv(collar));

            builder.UseSubmesh(style.FittingsSubmesh);
            if (style.HasRoundCollar)
            {
                AddCollarRings(builder, pocket, Roll, collar, cushionTop, (_, around, along) =>
                    TrimSheet.Uv(style.Collar, around, Mathf.Sin(along * Mathf.PI))); // lightest on its crest
            }
            else
            {
                AddCollarRings(builder, pocket, Leather, collar, cushionTop, Trim(style.Collar));
                AddCollarRings(builder, pocket, RimEdge, collar, cushionTop, Trim(Swatch.Brass));
                AddCollarRings(builder, pocket, Skirt, collar, cushionTop, Trim(style.Collar));
            }

            Func<Vector3, float, float, Vector2> WallUv(Arc arc)
            {
                if (!style.HasNets) return LinerUv;
                return (position, around, _) => NetUv(position, arc.AngleAt(around), pocket);
            }
        }

        /// <summary>
        /// Rings that get thinner towards both ends and meet the cushion there in one point, so that the collar
        /// seems to grow out of it.
        /// </summary>
        private static void AddCollarRings(MeshBuilder builder, Pocket pocket, Ring[] rings, Arc arc, float cushionTop,
            Func<Vector3, float, float, Vector2> uvAt)
        {
            AddRings(builder, pocket, rings, arc, uvAt, (ring, column) =>
            {
                float size = Mathf.Clamp01(Mathf.Min(column, arc.Columns - 1 - column) * arc.Step / TaperArc);
                float height = ring.Height < 0f ? ring.Height : Mathf.Lerp(cushionTop, ring.Height, Mathf.SmoothStep(0f, 1f, size));
                return new Ring(ring.Offset * size * (2f - size), height, ring.Normal.x, ring.Normal.y);
            });
        }

        /// <summary>
        /// How far along a cushion facing (0 = nose, 1 = back) it meets the edge of a hole, or 1 if it doesn't.
        /// </summary>
        public static float FacingLength(Vector2 nose, Vector2 back, Pocket pocket)
        {
            // "Distance to the pocket centre = radius" is a quadratic in the position along the facing.
            Vector2 facing = back - nose;
            Vector2 fromCentre = nose - pocket.Center;
            float a = facing.sqrMagnitude;
            float halfB = Vector2.Dot(fromCentre, facing);
            float c = fromCentre.sqrMagnitude - pocket.Radius * pocket.Radius;
            float discriminant = halfB * halfB - a * c;
            if (discriminant < 0f) return 1f;

            float entry = (-halfB - Mathf.Sqrt(discriminant)) / a;
            return entry > 0f ? Mathf.Min(entry, 1f) : 1f;
        }

        /// <summary>The collar runs from the cushion facing on one side of the pocket to the one on the other side.</summary>
        /// <param name="cushionTop">Height of the cushion where the collar meets it.</param>
        private static float HalfCollarAngle(Pocket pocket, out float cushionTop)
        {
            foreach (CushionShape cushion in Table.Geometry.Cushions)
            {
                foreach ((Vector2 nose, Vector2 back) in new[] { (cushion.NoseStart, cushion.BackStart), (cushion.NoseEnd, cushion.BackEnd) })
                {
                    float length = FacingLength(nose, back, pocket);
                    if (length >= 1f) continue;

                    Vector2 contact = Vector2.Lerp(nose, back, length) - pocket.Center;
                    cushionTop = CushionArt.TopHeight(length * Table.Spec.CushionDepth);
                    return Mathf.Abs(Mathf.DeltaAngle(Mathf.Atan2(contact.y, contact.x) * Mathf.Rad2Deg, OutwardAngle(pocket)));
                }
            }
            throw new InvalidOperationException("No cushion ends at this pocket.");
        }

        // ---- Shared ----

        /// <summary>Evenly spaced columns around a pocket.</summary>
        private readonly struct Arc
        {
            public readonly int Columns;
            private readonly float middle;
            private readonly float half;

            public Arc(float middle, float half, float maxStep)
            {
                this.middle = middle;
                this.half = half;
                Columns = Mathf.CeilToInt(2f * half / maxStep) + 1;
            }

            /// <summary>Degrees between two columns.</summary>
            public float Step => 2f * half / (Columns - 1f);

            public float AngleAt(int column) => AngleAt(column / (Columns - 1f));

            /// <param name="around">0..1 from one end to the other.</param>
            public float AngleAt(float around) => middle + Mathf.Lerp(-half, half, around);
        }

        /// <param name="shapeAt">Changes a ring at one column, for surfaces that are not the same all around.</param>
        private static void AddRings(MeshBuilder builder, Pocket pocket, Ring[] rings, Arc arc,
            Func<Vector3, float, float, Vector2> uvAt, Func<Ring, int, Ring> shapeAt = null)
        {
            builder.AddGrid(rings.Length, arc.Columns, (row, column) =>
            {
                Ring ring = shapeAt == null ? rings[row] : shapeAt(rings[row], column);
                float angle = arc.AngleAt(column);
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

        /// <summary>Whole meshes around the pocket and square ones downwards.</summary>
        private static Vector2 NetUv(Vector3 position, float angle, Pocket pocket)
        {
            const float mesh = 0.021f;
            return new Vector2(angle / 360f * Mathf.Round(2f * Mathf.PI * pocket.Radius / mesh), position.y / mesh);
        }

        private static Func<Vector3, float, float, Vector2> Trim(Swatch swatch)
        {
            return (_, around, along) => TrimSheet.Uv(swatch, around, along);
        }

        private static Arc ClothArc(Pocket pocket)
        {
            return new Arc(OutwardAngle(pocket) + 180f, HalfBedAngle(pocket), ArcStep);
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
