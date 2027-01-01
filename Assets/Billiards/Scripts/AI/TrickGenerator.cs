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

        // Slow enough that the ball has time to curve before it gets there. Tried out in the simulation: this gets
        // around any ball that doesn't sit right in the middle of the way.
        private const float SwerveSpeed = 2.2f;
        private static readonly float[] SwerveElevations = { 42f, 30f };
        private static readonly float[] SwerveAimOffs = { 8f, 13f, 18f };
        private static readonly Vector2 SwerveTip = new Vector2(0.7f, -0.3f);

        // The blocker has to leave part of the way open, as a share of the ball diameter.
        private const float MinOpenShare = 0.35f;

        // Cue angle and speed of short, medium and long jumps: nearly all the power a raised cue allows.
        private static readonly (float Angle, float Speed)[] Jumps = { (45f, 3.05f), (38f, 3.3f), (30f, 3.55f) };

        // What the slate gives back of the downward push, and what is left of the forward speed.
        private const float JumpRise = 0.6f;
        private const float JumpForward = 0.7f;
        private const float Gravity = 9.81f;

        private const float MinBankDistance = 3.5f; // in ball diameters
        private const float MinBankTurn = 30f;

        // A direct pot only counts as a trick if it is very thin or very long.
        private const float ThinCutDegrees = 60f;
        private const float LongPotShare = 0.6f; // of the table length

        private readonly Situation situation;
        private readonly BallState[] balls;
        private readonly Vector2 cue;
        private readonly List<Vector2> corners = new List<Vector2>();

        public TrickGenerator(Situation situation)
        {
            this.situation = situation;
            balls = situation.Balls;
            cue = situation.CueBall;
        }

        /// <summary>All ideas that end with this ball in this pocket.</summary>
        public IEnumerable<TrickShot> For(int ball, int pocket)
        {
            if (!CountsWhenPotted(ball)) yield break;
            if (situation.IsOn(ball))
            {
                foreach (TrickShot trick in Banks(ball, pocket)) yield return trick;
            }

            // Everything else ends with the ball going straight in.
            if (!ShotGeometry.IsPocketOpen(balls, ball, pocket)) yield break;
            if (situation.IsOn(ball))
            {
                foreach (TrickShot trick in Kicks(ball, pocket)) yield return trick;
                foreach (TrickShot trick in DirectShots(ball, pocket)) yield return trick;
            }
            for (int first = 1; first < BallSet.Count; first++)
            {
                if (first == ball || !situation.IsOn(first)) continue;
                if (TryCombination(first, ball, pocket, out TrickShot combination)) yield return combination;
                foreach (TrickShot trick in Caroms(first, ball, pocket)) yield return trick;
            }
        }

        /// <summary>In 9-ball every ball counts as long as the lowest is hit first, otherwise only the balls on.</summary>
        private bool CountsWhenPotted(int ball)
        {
            return situation.Match.Mode == GameMode.NineBall ? balls[ball].InPlay : situation.IsOn(ball);
        }

        // --- Cushions ---

        /// <summary>Object ball off one or two cushions: aim it at the mirror image of the pocket.</summary>
        private IEnumerable<TrickShot> Banks(int ball, int pocketIndex)
        {
            Pocket pocket = Table.Geometry.Pockets[pocketIndex];
            Vector2 mouth = ShotGeometry.MouthCenter(pocket);
            foreach (int[] route in Mirror.Routes)
            {
                if (!Mirror.TryTrace(route, balls[ball].Position, mouth, corners)) continue;
                if (!AreLaterLegsClear(ball) || !LooksLikeABank(pocket.Center)) continue;

                float opening = ShotGeometry.PocketOpening(mouth - corners[corners.Count - 2], pocket);
                Vector2 image = Mirror.ImageOfTarget(route, mouth);
                if (!ShotGeometry.TryAim(balls, cue, ball, image, opening, out PotLine line)) continue;
                yield return NewTrick(TrickKind.Bank, line, line.ToleranceDegrees, ball, pocketIndex, route.Length);
            }
        }

        /// <summary>A ball that brushes a cushion, or bounces right at the pocket, impresses nobody.</summary>
        private bool LooksLikeABank(Vector2 pocket)
        {
            for (int i = 1; i + 1 < corners.Count; i++)
            {
                if (Vector2.Distance(corners[i], pocket) < MinBankDistance * Table.Spec.BallDiameter) return false;
                if (Vector2.Angle(corners[i] - corners[i - 1], corners[i + 1] - corners[i]) < MinBankTurn) return false;
            }
            return true;
        }

        /// <summary>Cue ball off one or two cushions: from behind the last one, its image plays a direct pot.</summary>
        private IEnumerable<TrickShot> Kicks(int ball, int pocketIndex)
        {
            foreach (int[] route in Mirror.Routes)
            {
                Vector2 image = Mirror.ImageOfStart(route, cue);
                if (!ShotGeometry.TryFindPot(balls, image, ball, pocketIndex, out PotLine line)) continue;

                Vector2 ghost = image + line.Direction * line.CueDistance;
                if (!Mirror.TryTrace(route, cue, ghost, corners)) continue;
                if (!ShotGeometry.IsPathClear(balls, cue, corners[1], -1)) continue;
                if (!AreLaterLegsClear(ball)) continue;

                line.Direction = (corners[1] - cue).normalized;
                line.CueCushions = route.Length;
                if (route.Length % 2 == 1) line.Leverage = -line.Leverage; // a mirror swaps left and right
                yield return NewTrick(TrickKind.Kick, line, line.ToleranceDegrees, ball, pocketIndex);
            }
        }

        private bool AreLaterLegsClear(int ignore)
        {
            for (int i = 1; i + 1 < corners.Count; i++)
            {
                if (!ShotGeometry.IsPathClear(balls, corners[i], corners[i + 1], ignore)) return false;
            }
            return true;
        }

        // --- Two balls ---

        /// <summary>The first ball knocks the second one in.</summary>
        private bool TryCombination(int first, int second, int pocket, out TrickShot trick)
        {
            trick = default;
            if (!ShotGeometry.TryFindPot(balls, balls[first].Position, second, pocket, out PotLine last, first)) return false;

            Vector2 ghost = ShotGeometry.GhostBall(balls[second].Position, last.ObjectDirection);
            if (!ShotGeometry.TryAim(balls, cue, first, ghost, Table.Spec.BallRadius, out PotLine start, second)) return false;

            trick = NewTrick(TrickKind.Combination, start, last.ToleranceDegrees / start.Leverage, second, pocket);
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

                TrickShot trick = NewTrick(TrickKind.Carom, start, last.ToleranceDegrees / start.Leverage, second, pocketIndex);
                trick.SecondContact = centre + toSecond;
                yield return trick;
            }
        }

        // --- Straight pots, or straight if there were no blocker ---

        private IEnumerable<TrickShot> DirectShots(int ball, int pocketIndex)
        {
            if (ShotGeometry.TryFindPot(balls, cue, ball, pocketIndex, out PotLine line))
            {
                if (IsHardByItself(line)) yield return NewTrick(TrickKind.Precision, line, line.ToleranceDegrees, ball, pocketIndex);
                yield break;
            }

            int blocker = OnlyBlocker(balls[ball].Position, ball);
            if (blocker < 0 || !ShotGeometry.TryFindPot(balls, cue, ball, pocketIndex, out line, blocker)) yield break;
            foreach (TrickShot trick in Swerves(line, blocker)) yield return trick;
            foreach (TrickShot trick in JumpsOver(line, blocker)) yield return trick;
        }

        private static bool IsHardByItself(PotLine line)
        {
            bool isThin = line.CutCosine < Mathf.Cos(ThinCutDegrees * Mathf.Deg2Rad);
            return isThin || line.PocketDistance > LongPotShare * 2f * Table.Spec.HalfLength;
        }

        /// <summary>
        /// Side spin with the butt up makes the cue ball curve towards the side that was hit. Goes around the
        /// blocker on the side where less of it is in the way. How far to aim off is hard to calculate, but from
        /// close to the right angle the practice strokes find it.
        /// </summary>
        private IEnumerable<TrickShot> Swerves(PotLine line, int blocker)
        {
            Vector2 toBlocker = balls[blocker].Position - cue;
            float offset = line.Direction.x * toBlocker.y - line.Direction.y * toBlocker.x; // positive = left of the line
            if (Mathf.Abs(offset) < MinOpenShare * Table.Spec.BallDiameter) yield break;

            // Aimed to the left it has to curve back to the right, and the other way round.
            float side = offset > 0f ? -1f : 1f;
            Vector2 straight = line.Direction;
            foreach (float elevation in SwerveElevations)
            {
                foreach (float aimOff in SwerveAimOffs)
                {
                    line.Direction = ShotGeometry.Rotate(straight, side * aimOff);
                    TrickShot trick = NewTrick(TrickKind.Swerve, line, line.ToleranceDegrees * 0.6f, line.Ball, line.Pocket);
                    trick.Shot.Power01 = situation.PowerForSpeed(SwerveSpeed);
                    trick.Shot.RaisedBy = elevation;
                    trick.Shot.TipOffset = new Vector2(side * SwerveTip.x, SwerveTip.y);
                    yield return trick;
                }
            }
        }

        /// <summary>
        /// Hit from above, the cue ball bounces off the slate. Only offers jumps that are high enough over the
        /// blocker and back down before the target: the path of a thrown stone decides both.
        /// </summary>
        private IEnumerable<TrickShot> JumpsOver(PotLine line, int blocker)
        {
            float toBlocker = Vector2.Dot(balls[blocker].Position - cue, line.Direction);
            foreach ((float angle, float speed) in Jumps)
            {
                float rise = JumpRise * speed * Mathf.Sin(angle * Mathf.Deg2Rad);
                float forward = JumpForward * speed * Mathf.Cos(angle * Mathf.Deg2Rad);
                float seconds = toBlocker / forward;
                float heightOverBlocker = rise * seconds - 0.5f * Gravity * seconds * seconds;
                float landing = forward * 2f * rise / Gravity;
                if (heightOverBlocker < Table.Spec.BallDiameter || landing > line.CueDistance) continue;

                TrickShot trick = NewTrick(TrickKind.Jump, line, line.ToleranceDegrees, line.Ball, line.Pocket);
                trick.Shot.Power01 = situation.PowerForSpeed(speed);
                trick.Shot.RaisedBy = angle;
                yield return trick;
            }
        }

        /// <summary>The ball without which the way would be clear, or -1 if there are several.</summary>
        private int OnlyBlocker(Vector2 target, int targetBall)
        {
            for (int id = 1; id < BallSet.Count; id++)
            {
                if (id == targetBall || !balls[id].InPlay) continue;
                if (ShotGeometry.IsPathClear(balls, cue, target, targetBall, id)) return id;
            }
            return -1;
        }

        /// <param name="start">Where the first ball has to go. The practice strokes aim for that.</param>
        /// <param name="tolerance">For the whole trick, in degrees of aim.</param>
        /// <param name="banks">Cushions the potted ball touches on purpose.</param>
        private TrickShot NewTrick(TrickKind kind, PotLine start, float tolerance, int ball, int pocket, int banks = 0)
        {
            // Speed for the same number of table lengths grows with the square root of the length.
            float speed = Speed * Mathf.Sqrt(Table.Spec.HalfLength / TableSpec.Pool.HalfLength);
            return new TrickShot
            {
                Kind = kind,
                Banks = banks,
                AimTolerance = tolerance,
                Shot = new ShotCandidate
                {
                    CuePosition = cue,
                    Direction = start.Direction,
                    Pot = start,
                    Power01 = situation.PowerForSpeed(speed),
                    Call = new ShotCall { BallId = ball, PocketIndex = pocket }
                }
            };
        }
    }
}
