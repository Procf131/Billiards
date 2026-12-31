using UnityEngine;

namespace Billiards.EditorTools
{
    /// <summary>
    /// Ball numbers drawn from lines and arcs, so they stay sharp at any size and need no font.
    /// A digit is 1 unit tall and centred on the origin.
    /// </summary>
    public static class NumberGlyphs
    {
        private const float StrokeRadius = 0.1f;
        private const float DigitGap = 0.3f;

        private static readonly Stroke[] Six =
        {
            Stroke.Arc(0f, -0.22f, 0.28f, 0f, 360f),
            Stroke.Arc(0.547f, -0.22f, 0.827f, 119.5f, 180f)
        };

        private static readonly Stroke[][] Digits =
        {
            new[]
            {
                Stroke.Arc(0f, 0.25f, 0.25f, 0f, 180f), Stroke.Arc(0f, -0.25f, 0.25f, 180f, 360f),
                Stroke.Line(0.25f, 0.25f, 0.25f, -0.25f), Stroke.Line(-0.25f, 0.25f, -0.25f, -0.25f)
            },
            new[] { Stroke.Line(0.08f, -0.5f, 0.08f, 0.5f), Stroke.Line(0.08f, 0.5f, -0.12f, 0.33f) },
            new[]
            {
                Stroke.Arc(0f, 0.24f, 0.26f, -39f, 165f),
                Stroke.Line(0.202f, 0.076f, -0.26f, -0.5f), Stroke.Line(-0.26f, -0.5f, 0.27f, -0.5f)
            },
            new[] { Stroke.Arc(0f, 0.265f, 0.235f, -90f, 155f), Stroke.Arc(0f, -0.235f, 0.265f, -155f, 90f) },
            new[]
            {
                Stroke.Line(0.12f, -0.5f, 0.12f, 0.5f),
                Stroke.Line(0.12f, 0.5f, -0.28f, -0.2f), Stroke.Line(-0.28f, -0.2f, 0.29f, -0.2f)
            },
            new[]
            {
                Stroke.Line(0.23f, 0.5f, -0.18f, 0.5f), Stroke.Line(-0.18f, 0.5f, -0.214f, -0.04f),
                Stroke.Arc(0f, -0.22f, 0.28f, -145f, 140f)
            },
            Six,
            new[] { Stroke.Line(-0.26f, 0.5f, 0.27f, 0.5f), Stroke.Line(0.27f, 0.5f, -0.08f, -0.5f) },
            new[] { Stroke.Arc(0f, 0.265f, 0.235f, 0f, 360f), Stroke.Arc(0f, -0.235f, 0.265f, 0f, 360f) },
            Six // turned upside down in DigitDistance
        };

        private static readonly Stroke Underline = Stroke.Line(-0.2f, -0.76f, 0.2f, -0.76f);

        /// <summary>Signed distance from a point to the ink of a number from 0 to 19; negative is inside.</summary>
        public static float Distance(int number, Vector2 point)
        {
            return CentreLineDistance(number, point) - StrokeRadius;
        }

        private static float CentreLineDistance(int number, Vector2 point)
        {
            if (number >= 10) return TwoDigitDistance(number / 10, number % 10, point);
            if (number != 6 && number != 9) return DigitDistance(number, point);

            point.y -= 0.12f; // make room for the line that tells 6 from 9
            return Mathf.Min(DigitDistance(number, point), Underline.Distance(point));
        }

        private static float TwoDigitDistance(int tens, int units, Vector2 point)
        {
            float halfWidth = HalfWidth(tens) + DigitGap * 0.5f + HalfWidth(units);
            var tensCentre = new Vector2(HalfWidth(tens) - halfWidth, 0f);
            var unitsCentre = new Vector2(halfWidth - HalfWidth(units), 0f);
            return Mathf.Min(DigitDistance(tens, point - tensCentre), DigitDistance(units, point - unitsCentre));
        }

        private static float DigitDistance(int digit, Vector2 point)
        {
            if (digit == 9) point = -point;

            float distance = float.MaxValue;
            foreach (Stroke stroke in Digits[digit]) distance = Mathf.Min(distance, stroke.Distance(point));
            return distance;
        }

        private static float HalfWidth(int digit) => digit == 1 ? 0.11f : 0.27f;

        /// <summary>A straight line, or an arc if it has a radius.</summary>
        private readonly struct Stroke
        {
            private readonly Vector2 start;
            private readonly Vector2 end;
            private readonly Vector2 center;
            private readonly float radius;
            private readonly float fromAngle;
            private readonly float sweep;

            private Stroke(Vector2 start, Vector2 end, Vector2 center, float radius, float fromAngle, float sweep)
            {
                this.start = start;
                this.end = end;
                this.center = center;
                this.radius = radius;
                this.fromAngle = fromAngle;
                this.sweep = sweep;
            }

            public static Stroke Line(float ax, float ay, float bx, float by)
            {
                return new Stroke(new Vector2(ax, ay), new Vector2(bx, by), Vector2.zero, 0f, 0f, 0f);
            }

            public static Stroke Arc(float cx, float cy, float radius, float fromAngle, float toAngle)
            {
                var center = new Vector2(cx, cy);
                Vector2 start = center + Shapes.OnCircle(fromAngle) * radius;
                Vector2 end = center + Shapes.OnCircle(toAngle) * radius;
                return new Stroke(start, end, center, radius, fromAngle, toAngle - fromAngle);
            }

            public float Distance(Vector2 point)
            {
                return radius > 0f ? ArcDistance(point) : LineDistance(point);
            }

            private float ArcDistance(Vector2 point)
            {
                Vector2 offset = point - center;
                float angle = Mathf.Atan2(offset.y, offset.x) * Mathf.Rad2Deg;
                if (Mathf.Repeat(angle - fromAngle, 360f) <= sweep) return Mathf.Abs(offset.magnitude - radius);
                return Mathf.Min((point - start).magnitude, (point - end).magnitude);
            }

            private float LineDistance(Vector2 point)
            {
                Vector2 line = end - start;
                float along = Mathf.Clamp01(Vector2.Dot(point - start, line) / line.sqrMagnitude);
                return (point - start - line * along).magnitude;
            }
        }
    }
}
