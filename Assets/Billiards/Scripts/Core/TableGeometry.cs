using UnityEngine;

namespace Billiards.Core
{
    /// <summary>
    /// One rubber cushion seen from above. The outline runs
    /// NoseStart -> NoseEnd -> BackEnd -> BackStart; the two short edges are the pocket facings.
    /// </summary>
    public readonly struct CushionShape
    {
        public readonly Vector2 NoseStart;
        public readonly Vector2 NoseEnd;
        public readonly Vector2 BackEnd;
        public readonly Vector2 BackStart;

        public CushionShape(Vector2 noseStart, Vector2 noseEnd, Vector2 backEnd, Vector2 backStart)
        {
            NoseStart = noseStart;
            NoseEnd = noseEnd;
            BackEnd = backEnd;
            BackStart = backStart;
        }
    }

    /// <summary>A straight collision edge. Normal is unit length and points towards the playing side.</summary>
    public readonly struct CushionSegment
    {
        public readonly Vector2 A;
        public readonly Vector2 B;
        public readonly Vector2 Normal;

        public CushionSegment(Vector2 a, Vector2 b, Vector2 normal)
        {
            A = a;
            B = b;
            Normal = normal;
        }
    }

    /// <summary>A ball drops when its centre comes within Radius of Center.</summary>
    public readonly struct Pocket
    {
        public readonly Vector2 Center;
        public readonly float Radius;
        public readonly bool IsCorner;

        public Pocket(Vector2 center, float radius, bool isCorner)
        {
            Center = center;
            Radius = radius;
            IsCorner = isCorner;
        }
    }

    /// <summary>
    /// The table outline derived from <see cref="TableSpec"/>. Both the ball simulation and the mesh
    /// generator read this, so what you see is always what the balls collide with.
    /// </summary>
    public sealed class TableGeometry
    {
        internal TableGeometry(TableSpec table)
        {
            Cushions = BuildCushions(table);
            Segments = BuildSegments(Cushions);
            Pockets = BuildPockets(table);
        }

        public CushionShape[] Cushions { get; }
        public CushionSegment[] Segments { get; }

        /// <summary>Clockwise from the top left corner, as seen from above.</summary>
        public Pocket[] Pockets { get; }

        private static CushionShape[] BuildCushions(TableSpec table)
        {
            float hx = table.HalfLength;
            float hy = table.HalfWidth;
            float depth = table.CushionDepth;

            // Distance from the corner to each cushion tip; the mouth is the diagonal between two tips.
            float cornerGap = table.CornerMouth / Mathf.Sqrt(2f);
            float sideGap = table.SideMouth * 0.5f;

            // How far each facing travels along the rail while it recedes by the cushion depth.
            float cornerRun = depth / Mathf.Tan((180f - table.CornerFacingAngle) * Mathf.Deg2Rad);
            float sideRun = depth / Mathf.Tan((180f - table.SideFacingAngle) * Mathf.Deg2Rad);

            // Top-right long cushion, from the side pocket to the corner pocket.
            var longCushion = new CushionShape(
                new Vector2(sideGap, hy),
                new Vector2(hx - cornerGap, hy),
                new Vector2(hx - cornerGap + cornerRun, hy + depth),
                new Vector2(sideGap - sideRun, hy + depth));

            // Right short cushion, from the top corner to the bottom corner.
            var shortCushion = new CushionShape(
                new Vector2(hx, hy - cornerGap),
                new Vector2(hx, -hy + cornerGap),
                new Vector2(hx + depth, -hy + cornerGap - cornerRun),
                new Vector2(hx + depth, hy - cornerGap + cornerRun));

            return new[]
            {
                longCushion,
                shortCushion,
                Mirror(longCushion, 1f, -1f),
                Mirror(longCushion, -1f, -1f),
                Mirror(shortCushion, -1f, 1f),
                Mirror(longCushion, -1f, 1f)
            };
        }

        private static CushionShape Mirror(CushionShape shape, float sx, float sy)
        {
            var scale = new Vector2(sx, sy);
            return new CushionShape(
                Vector2.Scale(shape.NoseStart, scale),
                Vector2.Scale(shape.NoseEnd, scale),
                Vector2.Scale(shape.BackEnd, scale),
                Vector2.Scale(shape.BackStart, scale));
        }

        private static CushionSegment[] BuildSegments(CushionShape[] cushions)
        {
            var segments = new CushionSegment[cushions.Length * 3];
            for (int i = 0; i < cushions.Length; i++)
            {
                CushionShape c = cushions[i];
                Vector2 inside = (c.NoseStart + c.NoseEnd + c.BackEnd + c.BackStart) * 0.25f;
                segments[i * 3] = MakeSegment(c.NoseStart, c.NoseEnd, inside);
                segments[i * 3 + 1] = MakeSegment(c.NoseEnd, c.BackEnd, inside);
                segments[i * 3 + 2] = MakeSegment(c.BackStart, c.NoseStart, inside);
            }
            return segments;
        }

        private static CushionSegment MakeSegment(Vector2 a, Vector2 b, Vector2 insideCushion)
        {
            Vector2 along = (b - a).normalized;
            var normal = new Vector2(-along.y, along.x);
            if (Vector2.Dot(normal, insideCushion - a) > 0f) normal = -normal;
            return new CushionSegment(a, b, normal);
        }

        private static Pocket[] BuildPockets(TableSpec table)
        {
            float cx = table.HalfLength + table.CornerPocketOffset;
            float cy = table.HalfWidth + table.CornerPocketOffset;
            float sy = table.HalfWidth + table.SidePocketOffset;

            return new[]
            {
                new Pocket(new Vector2(-cx, cy), table.CornerPocketRadius, true),
                new Pocket(new Vector2(0f, sy), table.SidePocketRadius, false),
                new Pocket(new Vector2(cx, cy), table.CornerPocketRadius, true),
                new Pocket(new Vector2(cx, -cy), table.CornerPocketRadius, true),
                new Pocket(new Vector2(0f, -sy), table.SidePocketRadius, false),
                new Pocket(new Vector2(-cx, -cy), table.CornerPocketRadius, true)
            };
        }
    }
}
