using System;
using System.Collections.Generic;
using Billiards.Core;
using Billiards.Rules;
using Billiards.Simulation;
using UnityEngine;

namespace Billiards.AI
{
    /// <summary>
    /// Lists the shots worth trying, from geometry alone. It proposes; the simulation decides if they work.
    /// The sequences are lazy, so the planner can stop asking as soon as it has a good shot.
    /// </summary>
    public sealed class ShotGenerator
    {
        private const float BreakOffset = 0.5f;
        private const float SafetyOffset = 0.7f;
        private const float KickSpeed = 2.2f;
        private const int PushOutDirections = 12;

        private static readonly float[] PlacementAngles = { 0f, 25f, -25f };
        private static readonly float[] PlacementDistances = { 0.2f, 0.45f };
        private static readonly float[] SafetySpeeds = { 1f, 2f };
        private static readonly float[] PushOutSpeeds = { 0.8f, 1.6f };

        // Cushions don't reflect like a mirror, so also try a few directions around the mirror aim.
        private static readonly float[] KickCorrections = { 0f, 1.5f, -1.5f, 3f, -3f, 4.5f, -4.5f, 6f, -6f };

        private readonly BallState[] balls;
        private readonly IPoolRules rules;
        private readonly PhysicsParams physics;
        private readonly Func<float, float> speedForPower;
        private readonly float aimErrorDegrees;
        private readonly bool ballInHand;
        private readonly bool behindHeadString;
        private readonly TableSimulation layout;
        private readonly List<Vector2> cueSpots = new List<Vector2>();

        public ShotGenerator(BallState[] balls, IPoolRules rules, PhysicsParams physics,
            Func<float, float> speedForPower, float aimErrorDegrees, bool ballInHand)
        {
            this.balls = balls;
            this.rules = rules;
            this.physics = physics;
            this.speedForPower = speedForPower;
            this.aimErrorDegrees = aimErrorDegrees;
            this.ballInHand = ballInHand;
            behindHeadString = rules.Snapshot.BallInHand == BallInHand.BehindHeadString;

            // Never simulated: only answers whether the cue ball fits somewhere.
            layout = new TableSimulation(physics);
            for (int id = 1; id < balls.Length; id++)
            {
                if (balls[id].InPlay) layout.PlaceBall(id, balls[id].Position);
            }
            CollectCueSpots();
        }

        /// <summary>
        /// 20 spots behind the head string, more than two ball diameters apart. Each of the 15 object balls can
        /// block only one of them, so there is always a free one, whatever the table looks like.
        /// </summary>
        public static IEnumerable<Vector2> HeadSpots()
        {
            for (int column = 0; column < 4; column++)
            {
                for (int row = -2; row <= 2; row++)
                {
                    yield return new Vector2(TableSpec.HeadStringX - 0.01f - column * 0.12f, row * 0.17f);
                }
            }
        }

        /// <summary>
        /// Full power at the front ball, half a ball off centre. Of the offsets tried in 100 simulated racks
        /// each, this one lost the cue ball least often and kept the turn most often.
        /// </summary>
        public ShotCandidate Break()
        {
            Vector2 cue = cueSpots[0];
            Vector2 aim = TableSpec.FootSpot + new Vector2(0f, BreakOffset * TableSpec.BallDiameter);
            return NewShot(cue, aim - cue, 1f, ShotCall.None);
        }

        /// <summary>Straight at the nearest legal ball. Never clever, but always playable.</summary>
        public ShotCandidate LastResort()
        {
            Vector2 cue = cueSpots[0];
            Vector2 aim = TableSpec.FootSpot;
            float nearest = float.MaxValue;
            foreach (int target in DirectTargets())
            {
                float distance = Vector2.Distance(cue, balls[target].Position);
                if (distance >= nearest) continue;
                nearest = distance;
                aim = balls[target].Position;
            }
            return NewShot(cue, aim - cue, PowerForSpeed(SafetySpeeds[1]), Safety);
        }

        /// <summary>Every direct pot that geometry allows, without a power yet.</summary>
        public IEnumerable<ShotCandidate> Pots()
        {
            foreach (int target in DirectTargets())
            {
                for (int pocket = 0; pocket < TableGeometry.Pockets.Length; pocket++)
                {
                    foreach (Vector2 cue in cueSpots)
                    {
                        if (TryMakePot(cue, target, pocket, out ShotCandidate shot)) yield return shot;
                    }
                    if (!ballInHand) continue;
                    foreach (Vector2 cue in PlacementsBehind(target, pocket))
                    {
                        if (TryMakePot(cue, target, pocket, out ShotCandidate shot)) yield return shot;
                    }
                }
            }
        }

        /// <summary>Full, left and right hits on every legal ball that can be reached directly.</summary>
        public IEnumerable<ShotCandidate> Safeties()
        {
            foreach (Vector2 cue in cueSpots)
            {
                foreach (float speed in SafetySpeeds)
                {
                    for (int side = -1; side <= 1; side++)
                    {
                        foreach (int target in DirectTargets())
                        {
                            if (!TryAimAtBall(cue, target, side * SafetyOffset, out Vector2 direction)) continue;
                            yield return NewShot(cue, direction, PowerForSpeed(speed), Safety);
                        }
                    }
                }
            }
        }

        /// <summary>One-cushion shots: aim at the target's mirror image behind each cushion.</summary>
        public IEnumerable<ShotCandidate> Kicks()
        {
            const float mirrorX = 2f * (TableSpec.HalfLength - TableSpec.BallRadius);
            const float mirrorY = 2f * (TableSpec.HalfWidth - TableSpec.BallRadius);
            Vector2 cue = cueSpots[0];
            foreach (float correction in KickCorrections)
            {
                foreach (int target in LegalTargets())
                {
                    Vector2 ball = balls[target].Position;
                    yield return Kick(cue, new Vector2(mirrorX - ball.x, ball.y), correction);
                    yield return Kick(cue, new Vector2(-mirrorX - ball.x, ball.y), correction);
                    yield return Kick(cue, new Vector2(ball.x, mirrorY - ball.y), correction);
                    yield return Kick(cue, new Vector2(ball.x, -mirrorY - ball.y), correction);
                }
            }
        }

        /// <summary>9-ball push-out: roll the cue ball anywhere.</summary>
        public IEnumerable<ShotCandidate> PushOuts()
        {
            ShotCall call = ShotCall.None;
            call.PushOut = true;
            foreach (float speed in PushOutSpeeds)
            {
                for (int i = 0; i < PushOutDirections; i++)
                {
                    Vector2 direction = ShotGeometry.Rotate(Vector2.right, i * 360f / PushOutDirections);
                    yield return NewShot(cueSpots[0], direction, PowerForSpeed(speed), call);
                }
            }
        }

        /// <summary>Inverse of the game's power curve. The curve only rises, so halving the interval finds it.</summary>
        public float PowerForSpeed(float speed)
        {
            float low = 0f;
            float high = 1f;
            for (int i = 0; i < 12; i++)
            {
                float middle = (low + high) * 0.5f;
                if (speedForPower(middle) < speed) low = middle;
                else high = middle;
            }
            return high;
        }

        private static ShotCall Safety
        {
            get
            {
                ShotCall call = ShotCall.None;
                call.Safety = true;
                return call;
            }
        }

        private void CollectCueSpots()
        {
            if (!ballInHand)
            {
                cueSpots.Add(balls[BallSet.Cue].Position);
                return;
            }
            foreach (Vector2 spot in HeadSpots())
            {
                if (CanPlaceCueBall(spot)) cueSpots.Add(spot);
            }
        }

        private bool CanPlaceCueBall(Vector2 position)
        {
            // Stay a millimetre inside the legal area, so rounding never makes the game move or refuse the ball.
            const float margin = TableSpec.BallRadius + 0.001f;
            float maxX = behindHeadString ? TableSpec.HeadStringX - 0.001f : TableSpec.HalfLength - margin;
            if (position.x > maxX || position.x < margin - TableSpec.HalfLength) return false;
            if (Mathf.Abs(position.y) > TableSpec.HalfWidth - margin) return false;
            return layout.IsFree(position);
        }

        private IEnumerable<int> LegalTargets()
        {
            for (int id = 1; id < balls.Length; id++)
            {
                if (balls[id].InPlay && rules.IsLegalFirstContact(id)) yield return id;
            }
        }

        /// <summary>
        /// With the cue ball behind the head string, balls on that side may only be hit after the cue ball
        /// has crossed the line, so they are no use for a direct shot.
        /// </summary>
        private IEnumerable<int> DirectTargets()
        {
            foreach (int id in LegalTargets())
            {
                if (!behindHeadString || balls[id].Position.x > TableSpec.HeadStringX) yield return id;
            }
        }

        private IEnumerable<Vector2> PlacementsBehind(int target, int pocketIndex)
        {
            Vector2 ball = balls[target].Position;
            Vector2 toPocket = ShotGeometry.PocketAimPoint(ball, TableGeometry.Pockets[pocketIndex]) - ball;
            Vector2 objectDirection = toPocket.normalized;
            Vector2 ghost = ShotGeometry.GhostBall(ball, objectDirection);
            foreach (float distance in PlacementDistances)
            {
                foreach (float angle in PlacementAngles)
                {
                    Vector2 cue = ghost - ShotGeometry.Rotate(objectDirection, angle) * distance;
                    if (CanPlaceCueBall(cue)) yield return cue;
                }
            }
        }

        private bool TryMakePot(Vector2 cue, int target, int pocket, out ShotCandidate shot)
        {
            shot = default;
            if (!ShotGeometry.TryFindPot(balls, cue, target, pocket, out PotLine line)) return false;

            shot = NewShot(cue, line.Direction, 0f, new ShotCall { BallId = target, PocketIndex = pocket });
            shot.PotChance = ShotGeometry.PotChance(line.ToleranceDegrees, aimErrorDegrees);
            shot.SpeedToReach = SpeedToReach(line);
            return true;
        }

        // Works backwards from the pocket. A sliding ball loses 2/7 of its speed until it rolls, hence the 7/5.
        private float SpeedToReach(PotLine line)
        {
            const float speedAtPocket = 0.3f;
            const float slideLoss = 7f / 5f;
            float drag = 2f * physics.RollingFriction * physics.Gravity;

            float objectSpeed = slideLoss * Mathf.Sqrt(speedAtPocket * speedAtPocket + drag * line.PocketDistance);
            float hitSpeed = objectSpeed * 2f / ((1f + physics.BallRestitution) * line.CutCosine);
            return slideLoss * Mathf.Sqrt(hitSpeed * hitSpeed + drag * line.CueDistance);
        }

        /// <param name="offset">-1..1, where the ball is hit: 0 = full, 1 = barely touched.</param>
        private bool TryAimAtBall(Vector2 cue, int target, float offset, out Vector2 direction)
        {
            Vector2 ball = balls[target].Position;
            Vector2 straight = (ball - cue).normalized;
            var side = new Vector2(-straight.y, straight.x);
            Vector2 passingPoint = ball + side * (offset * TableSpec.BallDiameter);

            direction = (passingPoint - cue).normalized;
            float backToContact = Mathf.Sqrt(1f - offset * offset) * TableSpec.BallDiameter;
            return ShotGeometry.IsPathClear(balls, cue, passingPoint - direction * backToContact, target);
        }

        private ShotCandidate Kick(Vector2 cue, Vector2 mirroredTarget, float correctionDegrees)
        {
            Vector2 direction = ShotGeometry.Rotate(mirroredTarget - cue, correctionDegrees);
            return NewShot(cue, direction, PowerForSpeed(KickSpeed), Safety);
        }

        private static ShotCandidate NewShot(Vector2 cue, Vector2 direction, float power01, ShotCall call)
        {
            return new ShotCandidate
            {
                CuePosition = cue,
                Direction = direction.sqrMagnitude > 0f ? direction.normalized : Vector2.right,
                Power01 = power01,
                Call = call
            };
        }
    }
}
