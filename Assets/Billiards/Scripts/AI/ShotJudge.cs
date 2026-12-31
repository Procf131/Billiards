using Billiards.Core;
using Billiards.Rules;
using UnityEngine;

namespace Billiards.AI
{
    /// <summary>
    /// Puts a number on a simulated shot, using the real referee's verdict. Pots, safeties and push-outs share
    /// one scale so they compare directly: +3 wins the rack, +1 pots a ball, 0 leaves the opponent nothing,
    /// -1 is a foul, -3 loses the rack.
    /// </summary>
    public static class ShotJudge
    {
        public const float FoulValue = -1f;

        /// <summary>A shot this likely is worth taking; anything harder is better left to the opponent.</summary>
        public const float FairChance = 0.4f;

        /// <summary>Chance that a ball dropped by accident would drop again.</summary>
        public const float FlukeChance = 0.15f;

        private const float RackValue = 3f;
        private const float PotValue = 1f;
        private const float NextShotWeight = 0.5f;
        private const float OpponentShotWeight = 0.7f;

        // A missed pot leaves the balls somewhere random; on average the opponent gets a fair shot.
        private const float MissValue = -0.4f;

        /// <param name="after">The referee after judging the shot; its current player shoots next.</param>
        /// <param name="ballsAfter">Where the balls ended up.</param>
        /// <param name="successChance">Chance that a human stroke repeats the simulated pot.</param>
        public static float Evaluate(TurnResult result, IPoolRules after, BallState[] ballsAfter,
            float successChance, float aimErrorDegrees)
        {
            if (result.Winner >= 0)
            {
                bool won = result.Winner == result.Shooter;
                return won ? Mathf.Lerp(MissValue, RackValue, successChance) : -RackValue;
            }
            if (result.Foul != Foul.None) return FoulValue;

            float nextChance = BestPotChance(after, ballsAfter, aimErrorDegrees);

            // After a push-out the opponent plays an easy table and passes a hard one back, so leave an even one.
            if (result.WasPushOut) return -Mathf.Abs(nextChance - FairChance);
            if (!result.TurnContinues) return -OpponentShotWeight * nextChance;
            return Mathf.Lerp(MissValue, PotValue + NextShotWeight * nextChance, successChance);
        }

        /// <summary>Chance of the easiest pot the current player has from where the cue ball lies.</summary>
        public static float BestPotChance(IPoolRules rules, BallState[] balls, float aimErrorDegrees)
        {
            float tolerance = 0f;
            for (int id = 1; id < BallSet.Count; id++)
            {
                if (!balls[id].InPlay || !rules.IsLegalFirstContact(id)) continue;
                for (int pocket = 0; pocket < TableGeometry.Pockets.Length; pocket++)
                {
                    if (ShotGeometry.TryFindPot(balls, balls[BallSet.Cue].Position, id, pocket, out PotLine line))
                    {
                        tolerance = Mathf.Max(tolerance, line.ToleranceDegrees);
                    }
                }
            }
            return ShotGeometry.PotChance(tolerance, aimErrorDegrees);
        }
    }
}
