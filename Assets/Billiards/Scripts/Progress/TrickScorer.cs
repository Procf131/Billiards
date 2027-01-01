using System.Collections.Generic;
using Billiards.Core;

namespace Billiards.Progress
{
    /// <summary>One thing about a shot that earned points, for example "Bank shot".</summary>
    public struct TrickAward
    {
        public string Name;
        public int Points;

        public TrickAward(string name, int points)
        {
            Name = name;
            Points = points;
        }
    }

    /// <summary>
    /// Turns what was special about a shot into points. The shot recorder has already recognised the tricks. The
    /// break earns nothing, because what drops there is luck.
    /// </summary>
    public static class TrickScorer
    {
        // All rewards in one place: the harder, the more.
        private static readonly (Trick Trick, TrickAward Award)[] Rewards =
        {
            (Trick.LongPot, new TrickAward("Long pot", 30)),
            (Trick.ThinCut, new TrickAward("Thin cut", 40)),
            (Trick.RailRunner, new TrickAward("Rail runner", 40)),
            (Trick.Combination, new TrickAward("Combination", 50)),
            (Trick.Carom, new TrickAward("Carom", 60)),
            (Trick.Bank, new TrickAward("Bank shot", 60)),
            (Trick.Kick, new TrickAward("Kick shot", 75)),
            (Trick.Jump, new TrickAward("Jump shot", 90)),
            (Trick.Swerve, new TrickAward("Swerve", 100)),
            (Trick.DoubleBank, new TrickAward("Double bank", 125))
        };

        private static readonly TrickAward TwoBalls = new TrickAward("Two balls", 40);
        private static readonly TrickAward ThreeBalls = new TrickAward("Three balls", 100);

        // Snooker colours, from yellow to black.
        private static readonly TrickAward[] Colours =
        {
            new TrickAward("Yellow", 25), new TrickAward("Green", 30), new TrickAward("Brown", 35),
            new TrickAward("Blue", 40), new TrickAward("Pink", 45), new TrickAward("Black", 50)
        };

        /// <returns>Empty unless the shot was legal and potted something that counts.</returns>
        public static List<TrickAward> Score(ShotReport report, TurnResult result)
        {
            var awards = new List<TrickAward>();
            if (!PottedSomethingThatCounts(report, result)) return awards;

            foreach ((Trick trick, TrickAward award) in Rewards)
            {
                if ((report.Tricks & trick) != 0) awards.Add(award);
            }

            foreach (int ball in report.Pocketed)
            {
                if (IsColourForItsValue(ball, result)) awards.Add(Colours[ball - SnookerSet.Yellow]);
            }

            if (report.Pocketed.Count == 2) awards.Add(TwoBalls);
            if (report.Pocketed.Count > 2) awards.Add(ThreeBalls);
            return awards;
        }

        private static bool PottedSomethingThatCounts(ShotReport report, TurnResult result)
        {
            if (result.Foul != Foul.None || result.WasBreak || result.WasPushOut || report.Pocketed.Count == 0) return false;

            // The last ball of a rack doesn't keep the turn: in pool it wins, in snooker it only has to score.
            return result.TurnContinues || result.Winner == result.Shooter || result.Points > 0;
        }

        private static bool IsColourForItsValue(int ball, TurnResult result)
        {
            // Only snooker gives points. A free ball scores less than its own value and is no achievement.
            return result.Points > 0 && SnookerSet.IsColour(ball) && result.Points >= SnookerSet.ValueOf(ball);
        }
    }
}
