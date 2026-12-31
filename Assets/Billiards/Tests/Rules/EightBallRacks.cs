using Billiards.Core;
using Billiards.Rules;
using static Billiards.Tests.Rules.Shots;

namespace Billiards.Tests.Rules
{
    /// <summary>8-ball racks that are already at an interesting point, reached through legal play only.</summary>
    internal static class EightBallRacks
    {
        /// <summary>The other player broke without dropping anything, so the shooter faces an open table.</summary>
        public static EightBallRules OpenTable(int shooter = 0, CallRule calls = CallRule.Off)
        {
            var rules = new EightBallRules(1 - shooter, calls);
            rules.Resolve(BreakSending(4));
            return rules;
        }

        /// <summary>The shooter dropped every solid on the break, so the table is open with one group gone.</summary>
        public static EightBallRules OpenTableWithoutSolids(CallRule calls)
        {
            var rules = new EightBallRules(0, calls);
            rules.Resolve(BreakSending(4).AndDrop(1, 2, 3, 4, 5, 6, 7));
            return rules;
        }

        /// <summary>The shooter owns solids, has dropped the 1 and is still at the table.</summary>
        public static EightBallRules ShooterOnSolids(int shooter = 0, CallRule calls = CallRule.Off)
        {
            EightBallRules rules = OpenTable(shooter, calls);
            rules.Resolve(Pot(1));
            return rules;
        }

        /// <summary>The shooter has only the 7 left before the eight.</summary>
        public static EightBallRules ShooterOnLastSolid(int shooter = 0, CallRule calls = CallRule.Off)
        {
            EightBallRules rules = ShooterOnSolids(shooter, calls);
            for (int id = 2; id <= 6; id++)
            {
                rules.Resolve(Pot(id));
            }
            return rules;
        }

        /// <summary>The shooter has cleared the solids and plays the eight.</summary>
        public static EightBallRules ShooterOnEight(int shooter = 0, CallRule calls = CallRule.Off)
        {
            EightBallRules rules = ShooterOnLastSolid(shooter, calls);
            rules.Resolve(Pot(7));
            return rules;
        }
    }
}
