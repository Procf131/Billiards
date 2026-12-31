using Billiards.Core;
using UnityEngine;

namespace Billiards.AI
{
    /// <summary>A straight pot seen as pure geometry.</summary>
    public struct PotLine
    {
        public Vector2 Direction;
        public float CueDistance;
        public float PocketDistance;

        /// <summary>Cosine of the cut angle: 1 = straight in, 0 = impossibly thin.</summary>
        public float CutCosine;

        /// <summary>How far the aim can be off, to either side, with the ball still dropping.</summary>
        public float ToleranceDegrees;
    }

    /// <summary>Ghost ball aiming and swept-circle path checks. Ball arrays are indexed by ball id.</summary>
    public static class ShotGeometry
    {
        private const float MaxCutDegrees = 75f;
        private const float MaxSideApproachDegrees = 52f;
        private const float Radius = TableSpec.BallRadius;
        private const float Diameter = TableSpec.BallDiameter;

        /// <summary>
        /// Line for potting a ball from a cue position. False when the cut is too thin, the pocket is
        /// closed from that side or a ball is in the way.
        /// </summary>
        public static bool TryFindPot(BallState[] balls, Vector2 cue, int target, int pocketIndex, out PotLine line)
        {
            line = default;
            Pocket pocket = TableGeometry.Pockets[pocketIndex];
            Vector2 ball = balls[target].Position;
            Vector2 aimPoint = PocketAimPoint(ball, pocket);
            Vector2 objectDirection = (aimPoint - ball).normalized;

            float opening = PocketOpening(objectDirection, pocket);
            if (opening <= 0f) return false;

            Vector2 ghost = GhostBall(ball, objectDirection);
            if (!IsInsideCushions(ghost)) return false;

            float cueDistance = Vector2.Distance(cue, ghost);
            Vector2 direction = cueDistance > 0.001f ? (ghost - cue) / cueDistance : objectDirection;
            float cutCosine = Vector2.Dot(direction, objectDirection);
            if (cutCosine < Mathf.Cos(MaxCutDegrees * Mathf.Deg2Rad)) return false;

            if (!IsPathClear(balls, cue, ghost, target)) return false;
            if (!IsPathClear(balls, ball, aimPoint, target)) return false;

            line.Direction = direction;
            line.CueDistance = cueDistance;
            line.PocketDistance = Vector2.Distance(ball, aimPoint);
            line.CutCosine = cutCosine;
            line.ToleranceDegrees = AimTolerance(line, opening);
            return true;
        }

        /// <summary>Where the cue ball centre must be at contact to send the ball along objectDirection.</summary>
        public static Vector2 GhostBall(Vector2 ball, Vector2 objectDirection)
        {
            return ball - objectDirection * Diameter;
        }

        /// <summary>The point to roll the ball to: the middle of the pocket mouth, with two exceptions.</summary>
        public static Vector2 PocketAimPoint(Vector2 ball, Pocket pocket)
        {
            Vector2 mouth = MouthCenter(pocket);

            // Already between the jaws: the mouth is beside or behind the ball, so aim at the hole.
            if (Vector2.Dot(mouth - ball, Facing(pocket)) < Radius) return pocket.Center;

            // Along a rail the ball has to stay parallel to it, or the ghost ball ends up inside the cushion.
            if (pocket.IsCorner)
            {
                if (Mathf.Abs(ball.x) > Mathf.Abs(mouth.x) && ball.x * mouth.x > 0f) mouth.x = ball.x;
                if (Mathf.Abs(ball.y) > Mathf.Abs(mouth.y) && ball.y * mouth.y > 0f) mouth.y = ball.y;
            }
            return mouth;
        }

        /// <summary>True when a ball can roll from one point to another without touching another object ball.</summary>
        public static bool IsPathClear(BallState[] balls, Vector2 from, Vector2 to, int ignoreBall)
        {
            // A moving ball sweeps a corridor; it hits another ball whose centre is closer than one diameter.
            for (int id = 1; id < balls.Length; id++)
            {
                if (id == ignoreBall || !balls[id].InPlay) continue;
                if (SqrDistanceToSegment(balls[id].Position, from, to) < Diameter * Diameter) return false;
            }
            return true;
        }

        /// <summary>Counter-clockwise rotation.</summary>
        public static Vector2 Rotate(Vector2 v, float degrees)
        {
            float cos = Mathf.Cos(degrees * Mathf.Deg2Rad);
            float sin = Mathf.Sin(degrees * Mathf.Deg2Rad);
            return new Vector2(v.x * cos - v.y * sin, v.x * sin + v.y * cos);
        }

        /// <summary>Chance that a bell-curve aim error stays within the tolerance.</summary>
        public static float PotChance(float toleranceDegrees, float aimErrorDegrees)
        {
            // Never quite zero error, so a perfect player still prefers the easier of two pots.
            float ratio = toleranceDegrees / Mathf.Max(aimErrorDegrees, 0.05f);

            // Closed-form approximation of the Gaussian integral between -ratio and +ratio.
            return Mathf.Sqrt(1f - Mathf.Exp(-2f / Mathf.PI * ratio * ratio));
        }

        // An aim error of e moves the hit point sideways by e * CueDistance. On a ball that shift turns the
        // object direction by shift / (Diameter * cos cut), and the pocket forgives opening / PocketDistance.
        private static float AimTolerance(PotLine line, float opening)
        {
            float objectTolerance = opening / Mathf.Max(line.PocketDistance, Radius);
            float leverage = Mathf.Max(line.CueDistance, Diameter) / (Diameter * line.CutCosine);
            return objectTolerance / leverage * Mathf.Rad2Deg;
        }

        /// <summary>Free room on each side of the ball in the pocket mouth, or 0 when the pocket is closed.</summary>
        private static float PocketOpening(Vector2 objectDirection, Pocket pocket)
        {
            // A corner is a funnel: both rails lead into it, so it takes a ball equally well from any angle.
            if (pocket.IsCorner) return TableSpec.CornerMouth * 0.5f - Radius;

            // A side pocket is a slot: the mouth looks narrower the flatter the ball comes in.
            float approachCosine = Vector2.Dot(objectDirection, Facing(pocket));
            if (approachCosine < Mathf.Cos(MaxSideApproachDegrees * Mathf.Deg2Rad)) return 0f;
            return TableSpec.SideMouth * 0.5f * approachCosine - Radius;
        }

        private static Vector2 MouthCenter(Pocket pocket)
        {
            if (!pocket.IsCorner) return new Vector2(0f, Mathf.Sign(pocket.Center.y) * TableSpec.HalfWidth);

            // A corner mouth is a 45 degree line between two cushion tips, each CornerMouth / sqrt(2) from the
            // corner, so its middle is half of that away from both rails.
            float inset = TableSpec.CornerMouth / Mathf.Sqrt(2f) * 0.5f;
            return new Vector2(
                Mathf.Sign(pocket.Center.x) * (TableSpec.HalfLength - inset),
                Mathf.Sign(pocket.Center.y) * (TableSpec.HalfWidth - inset));
        }

        /// <summary>Unit direction straight into the pocket.</summary>
        private static Vector2 Facing(Pocket pocket)
        {
            return (pocket.Center - MouthCenter(pocket)).normalized;
        }

        private static bool IsInsideCushions(Vector2 position)
        {
            const float slack = 0.001f;
            return Mathf.Abs(position.x) <= TableSpec.HalfLength - Radius + slack
                && Mathf.Abs(position.y) <= TableSpec.HalfWidth - Radius + slack;
        }

        private static float SqrDistanceToSegment(Vector2 point, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float lengthSquared = ab.sqrMagnitude;
            float t = lengthSquared > 0f ? Mathf.Clamp01(Vector2.Dot(point - a, ab) / lengthSquared) : 0f;
            return (point - (a + ab * t)).sqrMagnitude;
        }
    }
}
