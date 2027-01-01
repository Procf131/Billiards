using System.Collections.Generic;
using Billiards.Core;
using UnityEngine;

namespace Billiards.Simulation
{
    /// <summary>Where the bridge hand stands, and how.</summary>
    public struct HandPlace
    {
        /// <summary>From the cue ball back to the point where the cue lies on the hand, in metres.</summary>
        public float Distance;

        /// <summary>Degrees the hand is tipped up onto its fingertips.</summary>
        public float Tilt;

        /// <summary>Height of what the fingertips stand on: 0 on the cloth, more on the cushion and the wood.</summary>
        public float Surface;

        /// <summary>How far the cue runs above (+) or below (-) the place where this hand can hold it, in metres.</summary>
        public float Gap;

        internal HandShape Shape;

        /// <summary>The hand touches no ball and no wood, except with its fingertips.</summary>
        public bool IsFree => Shape != null;

        /// <summary>The high bridge has a second pose for a steep cue.</summary>
        public bool IsSteep => Shape == HandShape.Steep;

        /// <summary>It hangs over the table and touches nothing.</summary>
        public bool IsInAir => Shape == HandShape.Air;

        /// <summary>How high above the surface the hand carries the cue before it tips up, in metres.</summary>
        public float CueHeight => Shape.CueHeight;

        /// <summary>The fingertips that stand on the table, seen from the hand.</summary>
        public IReadOnlyList<Vector3> Tips => Shape.Tips;

        /// <summary>The fingertips stand firmly and the cue lies on the hand.</summary>
        public bool IsGood => IsFree && Gap > -MostLift && Gap < MostAir;

        private const float MostLift = 0.018f; // the cue gets lifted onto the hand this far; the ball doesn't notice
        private const float MostAir = 0.006f;
    }

    /// <summary>
    /// Finds a place for a bridge hand behind the cue ball. All fingertips have to stand on the same surface, no part
    /// of the hand may be inside a ball or the rail, and the cue has to lie on the hand. For that the hand can move
    /// back and forth. The high bridge can tip up a little around its fingertips, which lets it arch over a ball, and has a
    /// steeper pose that stands still: tipped up, its upright fingers would lose the table. Where the cue comes down too steeply for that, players hold their hand in the air.
    /// </summary>
    public static class HandPlacement
    {
        private const float Closest = 0.07f;
        private const int Steps = 22; // to each side of the comfortable distance
        private const float Step = 0.01f;
        private const float MaxTilt = 16f; // further up only the first finger would still touch
        private const float GapWeight = 12f; // a cue that floats over the hand looks worse than an unusual distance
        private const float TiltWeight = 0.004f; // rather closer to the ball than up on the fingertips
        private const float Comfortable = 0.2f;
        private const float ClosestSteep = 0.03f; // on its fingertips it can stand right behind the ball
        private const float FinestStep = 0.004f; // change of the cue's height from one place to the next
        private const float AirAngle = 75f; // of the cue the hand in the air is made for, in degrees
        private const float AlwaysAir = 66f;
        private const float SometimesAir = 45f; // from here on, if it can't stand
        private const float EvenGround = 0.004f; // metres the fingertips may differ in height
        private const float WidestHand = 0.3f;
        private const float LongestHand = 0.8f;

        // Kept from call to call, because this runs several times per frame.
        private static readonly List<Vector2> Nearby = new List<Vector2>();

        public static HandPlace Find(TableSimulation table, Vector2 aim, float heightAtBall, float slope, Bridge bridge, bool rightHanded)
        {
            var spot = new Spot(table, aim, rightHanded);
            var best = new HandPlace { Distance = Comfortable, Gap = float.PositiveInfinity };
            float lowestCost = float.PositiveInfinity;
            Search(HandShape.Of(bridge), bridge == Bridge.HighOpen ? MaxTilt : 0f, Comfortable, Step, Closest);
            if (bridge != Bridge.HighOpen) return best;

            float angle = Mathf.Atan(slope) * Mathf.Rad2Deg;
            float rightHeight = (HandShape.Steep.CueHeight - heightAtBall) / Mathf.Max(slope, 0.01f);
            if (angle < AlwaysAir) Search(HandShape.Steep, 0f, Mathf.Min(Comfortable, rightHeight), Mathf.Min(Step, FinestStep / Mathf.Max(slope, 0.01f)), ClosestSteep);
            return angle >= AlwaysAir || angle >= SometimesAir && !best.IsGood ? InAir(heightAtBall, slope, angle) : best;

            void Search(HandShape shape, float maxTilt, float start, float step, float closest)
            {
                // From the start outwards, which finds the best place early and makes the rest quick.
                for (int i = 0; i <= 2 * Steps; i++)
                {
                    float offset = (i + 1) / 2 * step;
                    float distance = start + (i % 2 == 0 ? offset : -offset);
                    if (distance < closest || Mathf.Abs(distance - Comfortable) >= lowestCost) continue;

                    float axis = heightAtBall + distance * slope;
                    float tilt = maxTilt > 0f ? TiltFor(spot, shape, distance, axis, maxTilt) : 0f;
                    Vector3 rest = Tipped(shape, new Vector3(0f, shape.CueHeight, 0f), tilt);
                    if (!spot.TryStand(shape, distance, tilt, rest, out float surface)) continue;

                    float gap = axis - surface - rest.y;
                    float cost = Mathf.Abs(gap) * GapWeight + Mathf.Abs(distance - Comfortable) + tilt * TiltWeight;
                    if (cost >= lowestCost || !spot.IsFree(shape, distance, tilt, rest, surface)) continue;

                    lowestCost = cost;
                    best = new HandPlace { Shape = shape, Distance = distance, Tilt = tilt, Surface = surface, Gap = gap };
                }
            }
        }

        /// <summary>It turns with the cue and is always high enough to have nothing in its way.</summary>
        private static HandPlace InAir(float heightAtBall, float slope, float angle)
        {
            HandShape shape = HandShape.Air;
            float tilt = angle - AirAngle;
            float height = Tipped(shape, new Vector3(0f, shape.CueHeight, 0f), tilt).y;
            return new HandPlace { Shape = shape, Distance = (height - heightAtBall) / slope, Tilt = tilt };
        }

        /// <summary>The tilt that brings this hand up to the cue, as far as it can.</summary>
        private static float TiltFor(in Spot spot, HandShape shape, float distance, float axis, float maxTilt)
        {
            float flatRest = shape.CueHeight;
            if (!spot.TryStand(shape, distance, 0f, new Vector3(0f, flatRest, 0f), out float surface)) surface = 0f;

            float low = 0f;
            float high = maxTilt;
            if (surface + flatRest >= axis) return 0f;
            for (int i = 0; i < 7; i++)
            {
                float middle = (low + high) * 0.5f;
                if (surface + Tipped(shape, new Vector3(0f, flatRest, 0f), middle).y < axis) low = middle;
                else high = middle;
            }
            return high;
        }

        /// <summary>Where a point of the hand is after it was tipped up around its fingertips.</summary>
        internal static Vector3 Tipped(HandShape shape, Vector3 point, float tilt)
        {
            float pivot = shape.Pivot;
            float sin = Mathf.Sin(tilt * Mathf.Deg2Rad);
            float cos = Mathf.Cos(tilt * Mathf.Deg2Rad);
            float fromTips = point.z - pivot;
            return new Vector3(point.x, point.y * cos - fromTips * sin, pivot + point.y * sin + fromTips * cos);
        }

        /// <summary>The surroundings behind the cue ball, seen from the cue.</summary>
        private readonly struct Spot
        {
            private readonly Vector2 cueBall;
            private readonly Vector2 aim;
            private readonly Vector2 right;
            private readonly List<Vector2> balls; // only the ones the hand could reach: x = right of the cue, y = along it

            public Spot(TableSimulation table, Vector2 aim, bool rightHanded)
            {
                this.aim = aim;
                cueBall = table.GetBall(BallSet.Cue).Position;
                right = new Vector2(aim.y, -aim.x) * (rightHanded ? 1f : -1f); // a left-hander has the mirrored hand
                balls = Nearby;
                balls.Clear();
                for (int id = 0; id < BallSet.Count; id++)
                {
                    BallState ball = table.GetBall(id);
                    if (!ball.InPlay) continue;
                    var place = new Vector2(Vector2.Dot(ball.Position - cueBall, right), Vector2.Dot(ball.Position - cueBall, aim));
                    if (Mathf.Abs(place.x) < WidestHand && place.y < 0.1f && place.y > -LongestHand) balls.Add(place);
                }
            }

            /// <summary>False if the fingertips would be on different levels or over a pocket.</summary>
            public bool TryStand(HandShape shape, float distance, float tilt, Vector3 rest, out float surface)
            {
                surface = 0f;
                for (int i = 0; i < shape.Tips.Length; i++)
                {
                    Vector2 tip = OnTable(Tipped(shape, shape.Tips[i], tilt), distance, rest);
                    if (!TableArea.TrySurfaceAt(tip, out float height)) return false;
                    if (i > 0 && Mathf.Abs(height - surface) > EvenGround) return false;
                    surface = i == 0 ? height : Mathf.Max(surface, height);
                }
                return true;
            }

            public bool IsFree(HandShape shape, float distance, float tilt, Vector3 rest, float surface)
            {
                Vector3 wrist = Tipped(shape, shape.Wrist, tilt);
                if (TouchesRail(wrist, wrist + shape.Arm, HandShape.ArmRadius, distance, rest, surface)
                    || TouchesBall(wrist, wrist + shape.Arm, HandShape.ArmRadius, distance, rest, surface)) return false;

                foreach (Rod rod in shape.Rods)
                {
                    Vector3 from = Tipped(shape, rod.From, tilt);
                    Vector3 to = Tipped(shape, rod.To, tilt);
                    if (TouchesRail(from, to, rod.Radius, distance, rest, surface) || TouchesBall(from, to, rod.Radius, distance, rest, surface)) return false;
                }
                return true;
            }

            private bool TouchesRail(Vector3 from, Vector3 to, float radius, float distance, Vector3 rest, float surface)
            {
                for (int i = 0; i <= 2; i++)
                {
                    Vector3 point = Vector3.Lerp(from, to, i * 0.5f);
                    if (!TableArea.TrySurfaceAt(OnTable(point, distance, rest), out float below)) continue; // over a pocket
                    if (below > surface + EvenGround && point.y + surface < below + radius * 0.7f) return true;
                }
                return false;
            }

            private bool TouchesBall(Vector3 from, Vector3 to, float radius, float distance, Vector3 rest, float surface)
            {
                foreach (Vector2 ball in balls)
                {
                    var centre = new Vector3(ball.x, Table.Spec.BallRadius - surface, ball.y + distance + rest.z);
                    if (DistanceToRod(centre, from, to) < radius + Table.Spec.BallRadius) return true;
                }
                return false;
            }

            private Vector2 OnTable(Vector3 point, float distance, Vector3 rest)
            {
                return cueBall + right * point.x + aim * (point.z - rest.z - distance);
            }

            private static float DistanceToRod(Vector3 point, Vector3 from, Vector3 to)
            {
                Vector3 rod = to - from;
                float along = Mathf.Clamp01(Vector3.Dot(point - from, rod) / rod.sqrMagnitude);
                return (point - from - rod * along).magnitude;
            }
        }
    }
}
