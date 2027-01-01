using System.Collections.Generic;
using Billiards.Core;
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
        private const float LastResortSpeed = 2f;
        private const float KickSpeed = 2.2f;
        private const int FreeRollDirections = 12;

        private static readonly float[] PlacementAngles = { 0f, 25f, -25f };
        private static readonly float[] PlacementDistances = { 0.2f, 0.45f };
        private static readonly float[] FreeRollSpeeds = { 0.8f, 1.6f };

        // From full to thin, on both sides. Thin hits let the cue ball run away to a safe place.
        private static readonly float[] SafetyOffsets = { 0f, 0.7f, -0.7f, 0.9f, -0.9f };
        private static readonly float[] SafetySpeeds = { 1f, 2f, 3f };

        // Cushions don't reflect like a mirror, so also try a few directions around the mirror aim.
        private static readonly float[] KickCorrections = { 0f, 1.5f, -1.5f, 3f, -3f, 4.5f, -4.5f, 6f, -6f };

        private readonly Situation situation;
        private readonly float aimErrorDegrees;
        private readonly BridgeHand hand;
        private readonly List<Vector2> cueSpots = new List<Vector2>();

        // Never simulated: only answers where the cue ball fits and what the cue can reach.
        private readonly TableSimulation layout;

        public ShotGenerator(Situation situation, float aimErrorDegrees)
        {
            this.situation = situation;
            this.aimErrorDegrees = aimErrorDegrees;
            layout = situation.CopyTable();
            hand = new BridgeHand(layout, situation);
            CollectCueSpots();
        }

        /// <summary>
        /// Full power at the front ball, half a ball off centre. Of the offsets tried in 100 simulated racks
        /// each, this one lost the cue ball least often and kept the turn most often.
        /// </summary>
        public ShotCandidate Break()
        {
            Vector2 cue = situation.BallInHand ? Table.Spec.CueSpot : situation.CueBall;
            Vector2 aim = Table.Spec.FootSpot + new Vector2(0f, BreakOffset * Table.Spec.BallDiameter);
            return NewShot(cue, aim - cue, float.MaxValue, ShotCall.None);
        }

        /// <summary>Straight at the nearest legal ball. Never clever, but always playable.</summary>
        public ShotCandidate LastResort()
        {
            Vector2 cue = cueSpots[0];
            Vector2 aim = Table.Spec.FootSpot;
            float nearest = float.MaxValue;
            foreach (int target in DirectTargets())
            {
                float distance = Vector2.Distance(cue, situation.Balls[target].Position);
                if (distance >= nearest) continue;
                nearest = distance;
                aim = situation.Balls[target].Position;
            }
            return NewShot(cue, aim - cue, LastResortSpeed, Safety);
        }

        /// <summary>Every direct pot that geometry allows, at the slowest speed that gets the ball there.</summary>
        public IEnumerable<ShotCandidate> Pots()
        {
            foreach (int target in DirectTargets())
            {
                for (int pocket = 0; pocket < Table.Geometry.Pockets.Length; pocket++)
                {
                    foreach (Vector2 cue in cueSpots)
                    {
                        if (TryMakePot(cue, target, pocket, out ShotCandidate shot)) yield return shot;
                    }
                    if (!situation.BallInHand) continue;
                    foreach (Vector2 cue in PlacementsBehind(target, pocket))
                    {
                        if (TryMakePot(cue, target, pocket, out ShotCandidate shot)) yield return shot;
                    }
                }
            }
        }

        /// <summary>The same shot, played harder or with another tip position, as far as the stance allows.</summary>
        public ShotCandidate Vary(ShotCandidate pot, float speedFactor, float follow)
        {
            float speed = situation.SpeedForPower(pot.Power01) * speedFactor;
            pot.Power01 = situation.PowerForSpeed(speed);
            pot.TipOffset = new Vector2(0f, follow);
            return Prepare(pot);
        }

        /// <summary>
        /// Full to thin hits on every legal ball that can be reached directly. There can be hundreds, so this
        /// walks through the combinations in big steps: the first few dozen already cover the whole table.
        /// </summary>
        public IEnumerable<ShotCandidate> Safeties()
        {
            const int bigPrime = 7919; // shares no factor with the count, so every combination comes up once
            var targets = new List<int>(DirectTargets());
            int count = cueSpots.Count * targets.Count * SafetyOffsets.Length * SafetySpeeds.Length;
            for (int i = 0; i < count; i++)
            {
                int pick = i * bigPrime % count;
                float speed = Take(ref pick, SafetySpeeds);
                float offset = Take(ref pick, SafetyOffsets);
                int target = Take(ref pick, targets);
                Vector2 cue = Take(ref pick, cueSpots);
                if (!TryAimAtBall(cue, target, offset, out Vector2 direction)) continue;

                ShotCandidate shot = NewShot(cue, direction, speed, Safety);
                shot.HitChance = HitChance(shot, target, offset);
                yield return shot;
            }
        }

        /// <summary>One-cushion shots: aim at the target's mirror image behind each cushion.</summary>
        public IEnumerable<ShotCandidate> Kicks()
        {
            float mirrorX = 2f * (Table.Spec.HalfLength - Table.Spec.BallRadius);
            float mirrorY = 2f * (Table.Spec.HalfWidth - Table.Spec.BallRadius);
            foreach (float correction in KickCorrections)
            {
                foreach (int target in LegalTargets())
                {
                    Vector2 ball = situation.Balls[target].Position;
                    yield return Kick(new Vector2(mirrorX - ball.x, ball.y), correction);
                    yield return Kick(new Vector2(-mirrorX - ball.x, ball.y), correction);
                    yield return Kick(new Vector2(ball.x, mirrorY - ball.y), correction);
                    yield return Kick(new Vector2(ball.x, -mirrorY - ball.y), correction);
                }
            }
        }

        /// <summary>
        /// Rolls the cue ball anywhere, for the two cases where it needn't hit anything: a push-out in 9-ball,
        /// and playing away from a touching ball in snooker.
        /// </summary>
        public IEnumerable<ShotCandidate> FreeRolls()
        {
            ShotCall call = situation.Match.PushOutAvailable ? PushOut : Safety;
            foreach (float speed in FreeRollSpeeds)
            {
                for (int i = 0; i < FreeRollDirections; i++)
                {
                    Vector2 direction = ShotGeometry.Rotate(Vector2.right, i * 360f / FreeRollDirections);
                    yield return NewShot(cueSpots[0], direction, speed, call);
                }
            }
        }

        private static ShotCall Safety => new ShotCall { BallId = -1, PocketIndex = -1, Safety = true };

        private static ShotCall PushOut => new ShotCall { BallId = -1, PocketIndex = -1, PushOut = true };

        /// <summary>Reads one digit off the number, like splitting seconds into hours, minutes and seconds.</summary>
        private static T Take<T>(ref int number, IReadOnlyList<T> options)
        {
            T option = options[number % options.Count];
            number /= options.Count;
            return option;
        }

        private void CollectCueSpots()
        {
            if (!situation.BallInHand)
            {
                cueSpots.Add(situation.CueBall);
                return;
            }

            BallInHand right = situation.Match.BallInHand;
            foreach (Vector2 spot in CueSpots.Grid(right))
            {
                if (CueSpots.IsAllowed(layout, spot, right)) cueSpots.Add(spot);
            }
        }

        private IEnumerable<int> LegalTargets()
        {
            for (int id = 1; id < BallSet.Count; id++)
            {
                if (situation.IsOn(id)) yield return id;
            }
        }

        /// <summary>
        /// With the cue ball behind the head string, balls on that side may only be hit after the cue ball
        /// has crossed the line, so they are no use for a direct shot.
        /// </summary>
        private IEnumerable<int> DirectTargets()
        {
            bool onlyPastLine = situation.Match.BallInHand == BallInHand.BehindHeadString;
            foreach (int id in LegalTargets())
            {
                if (!onlyPastLine || situation.Balls[id].Position.x > Table.Spec.HeadStringX) yield return id;
            }
        }

        private IEnumerable<Vector2> PlacementsBehind(int target, int pocketIndex)
        {
            Vector2 ball = situation.Balls[target].Position;
            Vector2 toPocket = ShotGeometry.PocketAimPoint(ball, Table.Geometry.Pockets[pocketIndex]) - ball;
            Vector2 objectDirection = toPocket.normalized;
            Vector2 ghost = ShotGeometry.GhostBall(ball, objectDirection);
            foreach (float distance in PlacementDistances)
            {
                foreach (float angle in PlacementAngles)
                {
                    Vector2 cue = ghost - ShotGeometry.Rotate(objectDirection, angle) * distance;
                    if (CueSpots.IsAllowed(layout, cue, situation.Match.BallInHand)) yield return cue;
                }
            }
        }

        private bool TryMakePot(Vector2 cue, int target, int pocket, out ShotCandidate shot)
        {
            shot = default;
            if (!ShotGeometry.TryFindPot(situation.Balls, cue, target, pocket, out PotLine pot)) return false;

            shot = NewShot(cue, pot.Direction, SpeedToReach(pot), new ShotCall { BallId = target, PocketIndex = pocket });
            shot.Pot = pot;
            shot = Prepare(shot);
            return true;
        }

        // Works backwards from the pocket. A sliding ball loses 2/7 of its speed until it rolls, hence the 7/5.
        private float SpeedToReach(PotLine pot)
        {
            const float speedAtPocket = 0.3f;
            const float slideLoss = 7f / 5f;
            float drag = 2f * situation.Physics.RollingFriction * situation.Physics.Gravity;

            float objectSpeed = slideLoss * Mathf.Sqrt(speedAtPocket * speedAtPocket + drag * pot.PocketDistance);
            float hitSpeed = objectSpeed * 2f / ((1f + situation.Physics.BallRestitution) * pot.CutCosine);
            return slideLoss * Mathf.Sqrt(hitSpeed * hitSpeed + drag * pot.CueDistance);
        }

        /// <param name="offset">-1..1, where the ball is hit: 0 = full, 1 = barely touched.</param>
        private bool TryAimAtBall(Vector2 cue, int target, float offset, out Vector2 direction)
        {
            Vector2 ball = situation.Balls[target].Position;
            Vector2 straight = (ball - cue).normalized;
            var side = new Vector2(-straight.y, straight.x);
            Vector2 passingPoint = ball + side * (offset * Table.Spec.BallDiameter);

            direction = (passingPoint - cue).normalized;
            float backToContact = Mathf.Sqrt(1f - offset * offset) * Table.Spec.BallDiameter;
            return ShotGeometry.IsPathClear(situation.Balls, cue, passingPoint - direction * backToContact, target);
        }

        /// <summary>A thin hit leaves little room before the cue ball passes the target without touching it.</summary>
        private float HitChance(ShotCandidate shot, int target, float offset)
        {
            float room = (1f - Mathf.Abs(offset)) * Table.Spec.BallDiameter;
            float distance = Vector2.Distance(shot.CuePosition, situation.Balls[target].Position);
            return ShotGeometry.ChanceWithin(room / distance * Mathf.Rad2Deg, aimErrorDegrees * shot.ErrorScale);
        }

        private ShotCandidate Kick(Vector2 mirroredTarget, float correctionDegrees)
        {
            Vector2 direction = ShotGeometry.Rotate(mirroredTarget - cueSpots[0], correctionDegrees);
            return NewShot(cueSpots[0], direction, KickSpeed, Safety);
        }

        private ShotCandidate NewShot(Vector2 cue, Vector2 direction, float speed, ShotCall call)
        {
            return Prepare(new ShotCandidate
            {
                CuePosition = cue,
                Direction = direction.sqrMagnitude > 0f ? direction.normalized : Vector2.right,
                Power01 = situation.PowerForSpeed(speed),
                HitChance = 1f,
                Call = call
            });
        }

        private ShotCandidate Prepare(ShotCandidate shot)
        {
            shot = hand.TakeStance(shot);
            shot.PotChance = ShotGeometry.ChanceWithin(shot.Pot.ToleranceDegrees, aimErrorDegrees * shot.ErrorScale);
            return shot;
        }
    }
}
