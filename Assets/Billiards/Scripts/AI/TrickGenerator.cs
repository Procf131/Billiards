using System.Collections.Generic;
using Billiards.Core;
using UnityEngine;

namespace Billiards.AI
{
    /// <summary>
    /// Lists trick shots that could work on this table, from geometry alone. Every kind is built from the same
    /// two ideas: a cushion works like a mirror, and a chain of two hits multiplies the aim error.
    /// </summary>
    public sealed class TrickGenerator
    {
        // Metres per second on a pool table, enough to get everything there with some life in it.
        private const float Speed = 3f;

        private readonly Situation situation;
        private readonly BallState[] balls;
        private readonly Vector2 cue;

        public TrickGenerator(Situation situation)
        {
            this.situation = situation;
            balls = situation.Balls;
            cue = situation.CueBall;
        }

        public IEnumerable<TrickShot> All()
        {
            for (int ball = 1; ball < BallSet.Count; ball++)
            {
                if (!CountsWhenPotted(ball)) continue;
                for (int pocket = 0; pocket < Table.Geometry.Pockets.Length; pocket++)
                {
                    if (situation.IsOn(ball))
                    {
                        foreach (TrickShot trick in Banks(ball, pocket)) yield return trick;
                        foreach (TrickShot trick in Kicks(ball, pocket)) yield return trick;
                    }
                    for (int first = 1; first < BallSet.Count; first++)
                    {
                        if (first == ball || !situation.IsOn(first)) continue;
                        if (TryCombination(first, ball, pocket, out TrickShot combination)) yield return combination;
                        foreach (TrickShot trick in Caroms(first, ball, pocket)) yield return trick;
                    }
                }
            }
        }

        /// <summary>In 9-ball every ball counts as long as the lowest is hit first, otherwise only the balls on.</summary>
        private bool CountsWhenPotted(int ball)
        {
            return situation.Match.Mode == GameMode.NineBall ? balls[ball].InPlay : situation.IsOn(ball);
        }

        /// <summary>Object ball off one cushion: aim it at the mirror image of the pocket.</summary>
        private IEnumerable<TrickShot> Banks(int ball, int pocketIndex)
        {
            Pocket pocket = Table.Geometry.Pockets[pocketIndex];
            Vector2 start = balls[ball].Position;
            Vector2 mouth = ShotGeometry.MouthCenter(pocket);
            for (int rail = 0; rail < Mirror.Count; rail++)
            {
                if (!Mirror.TryBounce(rail, start, mouth, out Vector2 bounce)) continue;
                if (!ShotGeometry.IsPathClear(balls, bounce, mouth, ball)) continue;

                float opening = ShotGeometry.PocketOpening(mouth - bounce, pocket);
                Vector2 image = Mirror.Reflect(rail, mouth);
                if (!ShotGeometry.TryAim(balls, cue, ball, image, opening, out PotLine line)) continue;
                yield return NewTrick("Bank shot", 1f, line.Direction, line.ToleranceDegrees, ball, pocketIndex);
            }
        }

        /// <summary>Cue ball off one cushion: from behind the cushion, the mirrored cue ball plays a direct pot.</summary>
        private IEnumerable<TrickShot> Kicks(int ball, int pocketIndex)
        {
            for (int rail = 0; rail < Mirror.Count; rail++)
            {
                Vector2 image = Mirror.Reflect(rail, cue);
                if (!ShotGeometry.TryFindPot(balls, image, ball, pocketIndex, out PotLine line)) continue;

                Vector2 ghost = image + line.Direction * line.CueDistance;
                if (!Mirror.TryBounce(rail, cue, ghost, out Vector2 bounce)) continue;
                if (!ShotGeometry.IsPathClear(balls, cue, bounce, -1)) continue;
                yield return NewTrick("Kick shot", 1.5f, bounce - cue, line.ToleranceDegrees, ball, pocketIndex);
            }
        }

        /// <summary>The first ball knocks the second one in.</summary>
        private bool TryCombination(int first, int second, int pocket, out TrickShot trick)
        {
            trick = default;
            if (!ShotGeometry.TryFindPot(balls, balls[first].Position, second, pocket, out PotLine last, first)) return false;

            Vector2 ghost = ShotGeometry.GhostBall(balls[second].Position, last.ObjectDirection);
            if (!ShotGeometry.TryAim(balls, cue, first, ghost, Table.Spec.BallRadius, out PotLine start, second)) return false;

            trick = NewTrick("Combination", 1.2f, start.Direction, last.ToleranceDegrees / start.Leverage, second, pocket);
            return true;
        }

        /// <summary>
        /// The cue ball glances off the first ball and pots the second. It leaves the first ball at a right
        /// angle to the line of centres, so it must hit where a line from the second contact touches the circle
        /// of possible hits around the first ball.
        /// </summary>
        private IEnumerable<TrickShot> Caroms(int first, int second, int pocketIndex)
        {
            Vector2 centre = balls[first].Position;
            Vector2 target = balls[second].Position;
            Vector2 aimPoint = ShotGeometry.PocketAimPoint(target, Table.Geometry.Pockets[pocketIndex]);
            Vector2 toSecond = ShotGeometry.GhostBall(target, (aimPoint - target).normalized) - centre;
            float ratio = Table.Spec.BallDiameter / toSecond.magnitude;
            if (ratio >= 1f) yield break;

            float angle = Mathf.Acos(ratio) * Mathf.Rad2Deg;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector2 contact = centre + ShotGeometry.Rotate(toSecond.normalized, side * angle) * Table.Spec.BallDiameter;
                if (!ShotGeometry.TryFindPot(balls, contact, second, pocketIndex, out PotLine last, first)) continue;

                // The first ball flies off along the line of centres; aiming it there puts the cue ball on the contact.
                Vector2 flight = centre + (centre - contact);
                if (!ShotGeometry.TryAim(balls, cue, first, flight, Table.Spec.BallRadius, out PotLine start, second)) continue;
                if (Vector2.Dot(start.Direction, last.Direction) <= 0f) continue;
                yield return NewTrick("Carom", 2f, start.Direction, last.ToleranceDegrees / start.Leverage, second, pocketIndex);
            }
        }

        private TrickShot NewTrick(string name, float style, Vector2 direction, float tolerance, int ball, int pocket)
        {
            // Speed for the same number of table lengths grows with the square root of the length.
            float speed = Speed * Mathf.Sqrt(Table.Spec.HalfLength / TableSpec.Pool.HalfLength);
            return new TrickShot
            {
                Name = name,
                Style = style,
                ToleranceDegrees = tolerance,
                Shot = new ShotCandidate
                {
                    CuePosition = cue,
                    Direction = direction.normalized,
                    Power01 = situation.PowerForSpeed(speed),
                    Call = new ShotCall { BallId = ball, PocketIndex = pocket }
                }
            };
        }
    }
}
