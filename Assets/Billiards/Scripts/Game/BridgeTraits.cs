using Billiards.Core;
using Billiards.Simulation;
using UnityEngine;

namespace Billiards.Game
{
    /// <summary>What a bridge hand allows, in percent of what the best hand for it allows.</summary>
    public static class BridgeTraits
    {
        private static readonly Stance Best = FindBest();

        /// <summary>What this hand allows when nothing is in the way.</summary>
        public static string Describe(Bridge bridge) => Describe(StanceJudge.TraitsOf(bridge));

        public static string Describe(in Stance stance)
        {
            return $"Power {Percent(stance.MaxPower, Best.MaxPower)}   Backspin {Percent(stance.MaxDraw, Best.MaxDraw)}   "
                + $"Topspin {Percent(stance.MaxFollow, Best.MaxFollow)}   Sidespin {Percent(stance.MaxSide, Best.MaxSide)}   "
                + $"Steady {Percent(stance.Steadiness, Best.Steadiness)}";
        }

        private static string Percent(float value, float best)
        {
            return $"{Mathf.RoundToInt(Mathf.Min(1f, value / best) * 100f)}%";
        }

        private static Stance FindBest()
        {
            var best = new Stance();
            foreach (Bridge bridge in System.Enum.GetValues(typeof(Bridge)))
            {
                Stance traits = StanceJudge.TraitsOf(bridge);
                best.MaxPower = Mathf.Max(best.MaxPower, traits.MaxPower);
                best.MaxDraw = Mathf.Max(best.MaxDraw, traits.MaxDraw);
                best.MaxFollow = Mathf.Max(best.MaxFollow, traits.MaxFollow);
                best.MaxSide = Mathf.Max(best.MaxSide, traits.MaxSide);
                best.Steadiness = Mathf.Max(best.Steadiness, traits.Steadiness);
            }
            return best;
        }
    }
}
