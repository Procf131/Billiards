using System;
using System.Linq;
using Billiards.Core;
using Billiards.Progress;
using NUnit.Framework;

namespace Billiards.Tests.Progress
{
    public class TrickScorerTests
    {
        private static readonly TurnResult KeptTheTurn = new TurnResult { TurnContinues = true, Winner = -1 };

        [Test]
        public void SimplePotEarnsNothing()
        {
            Assert.That(NamesFor(Potting(3), KeptTheTurn), Is.Empty);
        }

        [Test]
        public void EveryTrickHasItsOwnReward()
        {
            Trick[] tricks = Enum.GetValues(typeof(Trick)).Cast<Trick>().Where(trick => trick != Trick.None).ToArray();

            string[] names = tricks.SelectMany(trick => NamesFor(PottingWith(trick), KeptTheTurn)).ToArray();

            Assert.That(names.Length, Is.EqualTo(tricks.Length));
            Assert.That(names, Is.Unique);
        }

        [Test]
        public void SeveralTricksInOneShotAllCount()
        {
            Assert.That(
                NamesFor(PottingWith(Trick.Kick | Trick.LongPot), KeptTheTurn),
                Is.EqualTo(new[] { "Long pot", "Kick shot" }));
        }

        [Test]
        public void RewardsAreWorthHavingButNoneIsHuge()
        {
            int all = Enum.GetValues(typeof(Trick)).Cast<int>().Sum();
            var awards = TrickScorer.Score(PottingWith((Trick)all), KeptTheTurn);

            Assert.That(awards.Select(award => award.Points), Is.All.InRange(25, 150));
        }

        [Test]
        public void SeveralBallsAtOnce()
        {
            Assert.That(NamesFor(Potting(3, 4), KeptTheTurn), Is.EqualTo(new[] { "Two balls" }));
            Assert.That(NamesFor(Potting(3, 4, 5), KeptTheTurn), Is.EqualTo(new[] { "Three balls" }));
        }

        [TestCase(SnookerSet.Yellow, 2, "Yellow", 25)]
        [TestCase(SnookerSet.Black, 7, "Black", 50)]
        public void SnookerColoursEarnByValue(int colour, int points, string name, int reward)
        {
            TrickAward award = TrickScorer.Score(Potting(colour), Scoring(points)).Single();

            Assert.That(award.Name, Is.EqualTo(name));
            Assert.That(award.Points, Is.EqualTo(reward));
        }

        [Test]
        public void SnookerRedsAndFreeBallsEarnNothingForTheirValue()
        {
            Assert.That(NamesFor(Potting(1), Scoring(1)), Is.Empty);
            Assert.That(NamesFor(Potting(SnookerSet.Black), Scoring(1)), Is.Empty, "black as a free ball for a red");
        }

        [Test]
        public void FoulsMissesPushOutsAndBreaksEarnNothing()
        {
            ShotReport bank = PottingWith(Trick.Bank);

            Assert.That(NamesFor(bank, new TurnResult { Foul = Foul.Scratch, Winner = -1 }), Is.Empty);
            Assert.That(NamesFor(bank, new TurnResult { Winner = -1 }), Is.Empty);
            Assert.That(NamesFor(bank, new TurnResult { WasPushOut = true, Winner = -1 }), Is.Empty);
            Assert.That(NamesFor(bank, new TurnResult { TurnContinues = true, WasBreak = true, Winner = -1 }), Is.Empty);
        }

        [Test]
        public void StrokeWithoutAPotEarnsNothingEvenIfTheTurnGoesOn()
        {
            var jumpedAndMissed = new ShotReport { Tricks = Trick.Jump };

            Assert.That(NamesFor(jumpedAndMissed, KeptTheTurn), Is.Empty, "a challenge keeps the turn after a miss");
        }

        [Test]
        public void TheLastBallCountsAlthoughTheTurnIsOver()
        {
            ShotReport bank = PottingWith(Trick.Bank);

            Assert.That(NamesFor(bank, new TurnResult { Shooter = 1, Winner = 1 }), Is.Not.Empty);
            Assert.That(NamesFor(bank, new TurnResult { Points = 7, Winner = 1 }), Is.Not.Empty, "snooker, even if the frame is lost");
        }

        private static ShotReport PottingWith(Trick tricks)
        {
            ShotReport report = Potting(3);
            report.Tricks = tricks;
            return report;
        }

        private static ShotReport Potting(params int[] balls)
        {
            var report = new ShotReport();
            report.Pocketed.AddRange(balls);
            return report;
        }

        private static TurnResult Scoring(int points)
        {
            return new TurnResult { TurnContinues = true, Winner = -1, Points = points };
        }

        private static string[] NamesFor(ShotReport report, TurnResult result)
        {
            return TrickScorer.Score(report, result).Select(award => award.Name).ToArray();
        }
    }
}
