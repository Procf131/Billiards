using Billiards.Core;
using UnityEngine;

namespace Billiards.AI
{
    /// <summary>A straight pot seen as pure geometry.</summary>
    public struct PotLine
    {
        public int Ball;
        public int Pocket;

        /// <summary>Aim of the cue ball and path of the object ball, both unit length.</summary>
        public Vector2 Direction;
        public Vector2 ObjectDirection;
        public float CueDistance;

        /// <summary>Cushions the cue ball touches on its way. An odd number turns the picture around, like a mirror.</summary>
        public int CueCushions;
        public float PocketDistance;

        /// <summary>Cosine of the cut angle: 1 = straight in, 0 = impossibly thin.</summary>
        public float CutCosine;

        /// <summary>How many degrees the object ball turns for one degree of aim, to the other side.</summary>
        public float Leverage;

        /// <summary>How far the aim can be off, to either side, with the ball still dropping.</summary>
        public float ToleranceDegrees;
    }

    /// <summary>Ghost ball aiming and swept-circle path checks. Ball arrays are indexed by ball id.</summary>
    public static class ShotGeometry
    {
        private const float MaxCutDegrees = 75f;
        private const float MaxSideApproachDegrees = 52f;
        private static float Radius => Table.Spec.BallRadius;
        private static float Diameter => Table.Spec.BallDiameter;

        /// <summary>
        /// Line for potting a ball from a cue position. False when the cut is too thin, the pocket is
        /// closed from that side or a ball is in the way.
        /// </summary>
        /// <param name="alsoIgnore">A ball that will be gone or moving by then, or -1.</param>
        public static bool TryFindPot(BallState[] balls, Vector2 cue, int target, int pocketIndex, out PotLine line,
            int alsoIgnore = -1)
        {
            Pocket pocket = Table.Geometry.Pockets[pocketIndex];
            Vector2 aimPoint = PocketAimPoint(balls[target].Position, pocket);
            float opening = PocketOpening(aimPoint - balls[target].Position, pocket);

            bool found = TryAim(balls, cue, target, aimPoint, opening, out line, alsoIgnore);
            line.Pocket = pocketIndex;
            return found;
        }

        /// <summary>Line for sending a ball to a point that forgives a miss of up to opening to either side.</summary>
        public static bool TryAim(BallState[] balls, Vector2 cue, int target, Vector2 aimPoint, float opening,
            out PotLine line, int alsoIgnore = -1)
        {
            line = default;
            if (opening <= 0f) return false;

            Vector2 ball = balls[target].Position;
            Vector2 objectDirection = (aimPoint - ball).normalized;
            Vector2 ghost = GhostBall(ball, objectDirection);
            if (!IsInsideCushions(ghost)) return false;

            float cueDistance = Vector2.Distance(cue, ghost);
            Vector2 direction = cueDistance > 0.001f ? (ghost - cue) / cueDistance : objectDirection;
            float cutCosine = Vector2.Dot(direction, objectDirection);
            if (cutCosine < Mathf.Cos(MaxCutDegrees * Mathf.Deg2Rad)) return false;

            if (!IsPathClear(balls, cue, ghost, target, alsoIgnore)) return false;
            if (!IsPathClear(balls, ball, aimPoint, target, alsoIgnore)) return false;

            line.Ball = target;
            line.Direction = direction;
            line.ObjectDirection = objectDirection;
            line.CueDistance = cueDistance;
            line.PocketDistance = Vector2.Distance(ball, aimPoint);
            line.CutCosine = cutCosine;

            // An aim error of e moves the hit point sideways by e * CueDistance, and on a ball that shift turns
            // the object direction by shift / (Diameter * cos cut).
            line.Leverage = Mathf.Max(cueDistance, Diameter) / (Diameter * cutCosine);

            float objectTolerance = opening / Mathf.Max(line.PocketDistance, Radius);
            line.ToleranceDegrees = objectTolerance / line.Leverage * Mathf.Rad2Deg;
            return true;
        }

        /// <summary>Can this ball go straight into this pocket, if only something hit it right?</summary>
        public static bool IsPocketOpen(BallState[] balls, int ball, int pocketIndex)
        {
            Pocket pocket = Table.Geometry.Pockets[pocketIndex];
            Vector2 start = balls[ball].Position;
            Vector2 aimPoint = PocketAimPoint(start, pocket);
            return PocketOpening(aimPoint - start, pocket) > 0f && IsPathClear(balls, start, aimPoint, ball);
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
        public static bool IsPathClear(BallState[] balls, Vector2 from, Vector2 to, int ignore, int alsoIgnore = -1)
        {
            // A moving ball sweeps a corridor; it hits another ball whose centre is closer than one diameter.
            for (int id = 1; id < balls.Length; id++)
            {
                if (id == ignore || id == alsoIgnore || !balls[id].InPlay) continue;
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
        public static float ChanceWithin(float toleranceDegrees, float aimErrorDegrees)
        {
            // Never quite zero error, so a perfect player still prefers the easier of two pots.
            float ratio = toleranceDegrees / Mathf.Max(aimErrorDegrees, 0.05f);

            // Closed-form approximation of the Gaussian integral between -ratio and +ratio.
            return Mathf.Sqrt(1f - Mathf.Exp(-2f / Mathf.PI * ratio * ratio));
        }

        /// <summary>Free room on each side of the ball in the pocket mouth, or 0 when the pocket is closed.</summary>
        public static float PocketOpening(Vector2 approach, Pocket pocket)
        {
            // A corner is a funnel: both rails lead into it, so it takes a ball equally well from any angle.
            if (pocket.IsCorner) return Table.Spec.CornerMouth * 0.5f - Radius;

            // A side pocket is a slot: the mouth looks narrower the flatter the ball comes in.
            float approachCosine = Vector2.Dot(approach.normalized, Facing(pocket));
            if (approachCosine < Mathf.Cos(MaxSideApproachDegrees * Mathf.Deg2Rad)) return 0f;
            return Table.Spec.SideMouth * 0.5f * approachCosine - Radius;
        }

        public static Vector2 MouthCenter(Pocket pocket)
        {
            if (!pocket.IsCorner) return new Vector2(0f, Mathf.Sign(pocket.Center.y) * Table.Spec.HalfWidth);

            // A corner mouth is a 45 degree line between two cushion tips, each CornerMouth / sqrt(2) from the
            // corner, so its middle is half of that away from both rails.
            float inset = Table.Spec.CornerMouth / Mathf.Sqrt(2f) * 0.5f;
            return new Vector2(
                Mathf.Sign(pocket.Center.x) * (Table.Spec.HalfLength - inset),
                Mathf.Sign(pocket.Center.y) * (Table.Spec.HalfWidth - inset));
        }

        /// <summary>Unit direction straight into the pocket.</summary>
        private static Vector2 Facing(Pocket pocket)
        {
            return (pocket.Center - MouthCenter(pocket)).normalized;
        }

        private static bool IsInsideCushions(Vector2 position)
        {
            const float slack = 0.001f;
            return Mathf.Abs(position.x) <= Table.Spec.HalfLength - Radius + slack
                && Mathf.Abs(position.y) <= Table.Spec.HalfWidth - Radius + slack;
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
