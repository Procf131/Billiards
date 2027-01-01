using Billiards.Core;
using Billiards.Rules;
using UnityEngine;

namespace Billiards.AI
{
    /// <summary>
    /// Puts a number on a simulated shot, using the real referee's verdict. Pots, safeties and push-outs share
    /// one scale so they compare directly: +3 wins the rack, +1 pots a ball, 0 leaves the opponent nothing,
    /// -1 is a foul, -3 loses the rack. In snooker pots and fouls are worth more or less by their points.
    /// </summary>
    public static class ShotJudge
    {
        /// <summary>At least this bad: any foul, or worse.</summary>
        public const float FoulValue = -1f;

        /// <summary>A shot this likely is worth taking; anything harder is better left to the opponent.</summary>
        public const float FairChance = 0.4f;

        /// <summary>Chance that a ball dropped by accident would drop again.</summary>
        private const float FlukeChance = 0.15f;

        private const float RackValue = 3f;
        private const float NextShotWeight = 0.5f;
        private const float OpponentShotWeight = 0.7f;

        // A missed pot leaves the balls somewhere random; on average the opponent gets a fair shot.
        private const float MissValue = -0.4f;

        /// <param name="after">The referee after judging the shot; its current player shoots next.</param>
        /// <param name="ballsAfter">Where the balls ended up.</param>
        public static float Evaluate(ShotCandidate shot, TurnResult result, IPoolRules after, BallState[] ballsAfter,
            float aimErrorDegrees)
        {
            // A ball that drops by accident during a safety could drop again, but don't count on it.
            float successChance = shot.IsPot ? shot.PotChance : FlukeChance;

            if (result.Winner == result.Shooter) return Mathf.Lerp(MissValue, RackValue, successChance);
            bool lostOnPoints = result.End == RackEnd.MorePoints;
            if (result.Winner >= 0 && !lostOnPoints) return -RackValue;
            if (result.Foul != Foul.None) return -Worth(result.PenaltyPoints);

            // Potting the last ball while too far behind only ends a lost frame, so it counts as a normal pot.
            if (lostOnPoints) return Mathf.Lerp(MissValue, Worth(result.Points), successChance);

            float next = BestPotValue(after, ballsAfter, aimErrorDegrees);

            // After a push-out the opponent plays an easy table and passes a hard one back, so leave an even one.
            if (result.WasPushOut) return -Mathf.Abs(next - FairChance);
            if (!result.TurnContinues)
            {
                float chanceToHit = shot.IsPot ? 1f : shot.HitChance;
                return Mathf.Lerp(FoulValue, -OpponentShotWeight * next, chanceToHit);
            }
            return Mathf.Lerp(MissValue, Worth(result.Points) + NextShotWeight * next, successChance);
        }

        /// <summary>
        /// Chance times worth of the best pot the current player has from where the cue ball lies. In pool every
        /// ball is worth 1, so there it is simply the chance.
        /// </summary>
        public static float BestPotValue(IPoolRules rules, BallState[] balls, float aimErrorDegrees)
        {
            GameMode mode = rules.Snapshot.Mode;
            float best = 0f;
            for (int id = 1; id < BallSet.Count; id++)
            {
                if (!balls[id].InPlay || !rules.IsLegalFirstContact(id)) continue;
                for (int pocket = 0; pocket < Table.Geometry.Pockets.Length; pocket++)
                {
                    if (!ShotGeometry.TryFindPot(balls, balls[BallSet.Cue].Position, id, pocket, out PotLine line)) continue;
                    float chance = ShotGeometry.ChanceWithin(line.ToleranceDegrees, aimErrorDegrees);
                    best = Mathf.Max(best, chance * WorthOfBall(mode, id));
                }
            }
            return best;
        }

        public static float WorthOfBall(GameMode mode, int ballId)
        {
            return Worth(mode == GameMode.Snooker ? SnookerSet.ValueOf(ballId) : 0);
        }

        // Points matter, but staying at the table matters more: a black is worth about twice a red, not 7 times.
        private static float Worth(int points)
        {
            return points == 0 ? 1f : 0.6f + 0.1f * points;
        }
    }
}
