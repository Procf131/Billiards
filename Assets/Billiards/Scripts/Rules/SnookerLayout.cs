using System;
using System.Collections.Generic;
using System.Linq;
using Billiards.Core;
using UnityEngine;

namespace Billiards.Rules
{
    /// <summary>Where the balls lie, for the questions only a snooker referee asks. Pure geometry.</summary>
    public sealed class SnookerLayout
    {
        // Balls this close count as touching. A player can't see the gap.
        private const float TouchTolerance = 0.0001f;

        // Places in the D that are tried for a cue ball in hand: half circles of nine places each.
        private const int RingsInD = 4;
        private const int StepsPerQuarter = 4;

        private static readonly TableSpec Spec = TableSpec.Snooker;

        /// <summary>Indexed by ball id, null when off the table.</summary>
        private readonly Vector2?[] balls = new Vector2?[SnookerSet.Count];

        /// <param name="offTheTable">Bit n is set when ball n is off the table. Bit 0 stands for a cue ball in hand.</param>
        public SnookerLayout(Vector2[] positions, int offTheTable)
        {
            for (int id = 0; id < balls.Length; id++)
            {
                if ((offTheTable & (1 << id)) == 0) balls[id] = positions[id];
            }
        }

        private Vector2? CueBall => balls[BallSet.Cue];

        /// <summary>
        /// Puts colours back and returns the order in which that has to happen: first those whose own spot is
        /// free, then the others by value (WPBSA 3.7f).
        /// </summary>
        public int[] Respot(IEnumerable<int> colours)
        {
            int[] order = colours
                .OrderByDescending(id => Spotting.IsAvailable(SnookerSet.SpotOf(id), IsFree, CueBall, Spec))
                .ThenByDescending(SnookerSet.ValueOf)
                .ToArray();

            foreach (int id in order) balls[id] = Spotting.FindSpot(id, GameMode.Snooker, IsFree, CueBall);
            return order;
        }

        /// <summary>A ball on that the cue ball rests against, or -1.</summary>
        public int FindTouchingBall(Func<int, bool> isOn)
        {
            if (CueBall == null) return -1;
            for (int id = 1; id < balls.Length; id++)
            {
                if (balls[id] == null || !isOn(id)) continue;
                if (Vector2.Distance(CueBall.Value, balls[id].Value) <= Spec.BallDiameter + TouchTolerance) return id;
            }
            return -1;
        }

        /// <summary>
        /// WPBSA 2.17: the cue ball is snookered unless it can hit at least one ball on, in a straight line, on
        /// both its outer edges without touching a ball that is not on. In hand it is only snookered if that
        /// fails everywhere in the D.
        /// </summary>
        /// <param name="ignoredBall">Pretend this ball is not in the way.</param>
        public bool IsSnookered(Func<int, bool> isOn, int ignoredBall = -1)
        {
            IEnumerable<Vector2> starts = CueBall == null ? FreePlacesInTheD() : new[] { CueBall.Value };
            return !starts.Any(start => SeesABallOn(start, isOn, ignoredBall));
        }

        private bool SeesABallOn(Vector2 start, Func<int, bool> isOn, int ignoredBall)
        {
            // Balls on never hide each other, so they are no blockers (a red in front of a red is fine).
            var blockers = new List<Vector2>();
            for (int id = 1; id < balls.Length; id++)
            {
                if (balls[id] != null && id != ignoredBall && !isOn(id)) blockers.Add(balls[id].Value);
            }

            for (int id = 1; id < balls.Length; id++)
            {
                if (balls[id] != null && isOn(id) && CanHitBothEdges(start, balls[id].Value, blockers)) return true;
            }
            return false;
        }

        private static bool CanHitBothEdges(Vector2 start, Vector2 target, List<Vector2> blockers)
        {
            float distance = Vector2.Distance(start, target);
            float reach = Spec.BallDiameter; // distance between the centres of two balls that touch
            if (distance <= reach + TouchTolerance) return true;

            // The cue ball grazes an edge when its path is a tangent to the circle of all touching positions.
            // Start, target and the point where they touch form a right triangle.
            float pathLength = Mathf.Sqrt(distance * distance - reach * reach);
            float sin = reach / distance;
            float cos = pathLength / distance;
            Vector2 ahead = (target - start) / distance;
            var sideways = new Vector2(-ahead.y, ahead.x);

            Vector2 leftEdge = start + (ahead * cos + sideways * sin) * pathLength;
            Vector2 rightEdge = start + (ahead * cos - sideways * sin) * pathLength;
            return !blockers.Exists(ball => IsInTheWay(ball, start, leftEdge) || IsInTheWay(ball, start, rightEdge));
        }

        private static bool IsInTheWay(Vector2 ball, Vector2 from, Vector2 to)
        {
            Vector2 path = to - from;
            float along = Mathf.Clamp01(Vector2.Dot(ball - from, path) / path.sqrMagnitude);
            return Vector2.Distance(ball, from + path * along) < Spec.BallDiameter - TouchTolerance;
        }

        private bool IsFree(Vector2 spot)
        {
            for (int id = 1; id < balls.Length; id++)
            {
                if (balls[id] != null && Vector2.Distance(balls[id].Value, spot) <= Spec.BallDiameter) return false;
            }
            return true;
        }

        private IEnumerable<Vector2> FreePlacesInTheD()
        {
            var centre = new Vector2(Spec.HeadStringX, 0f);
            for (int ring = 1; ring <= RingsInD; ring++)
            {
                float radius = Spec.DRadius * ring / RingsInD;
                for (int step = -StepsPerQuarter; step <= StepsPerQuarter; step++)
                {
                    float angle = Mathf.PI * 0.5f * step / StepsPerQuarter;
                    Vector2 place = centre + new Vector2(-Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                    if (IsFree(place)) yield return place;
                }
            }
        }
    }
}
