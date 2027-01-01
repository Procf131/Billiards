using System.Collections.Generic;
using System.Linq;
using Billiards.Progress;
using NUnit.Framework;

namespace Billiards.Tests.Progress
{
    public class PerkBankTests
    {
        private PerkBank bank;

        [SetUp]
        public void OpenBank()
        {
            bank = new PerkBank();
        }

        [Test]
        public void EverySuccessfulShotEarnsABitEvenWithoutATrick()
        {
            Assert.That(Pot(0), Is.EqualTo(20));
            Assert.That(bank.PointsOf(0), Is.EqualTo(20));
            Assert.That(bank.StreakOf(0), Is.EqualTo(1));
        }

        [Test]
        public void TricksOfOneShotAddUp()
        {
            Assert.That(Pot(0, 30, 50), Is.EqualTo(100));
        }

        [Test]
        public void StreakRaisesTheMultiplierUpToThree()
        {
            int[] gained = Enumerable.Range(0, 7).Select(_ => Pot(0, 80)).ToArray();

            Assert.That(gained, Is.EqualTo(new[] { 100, 150, 200, 250, 300, 300, 300 }));
            Assert.That(bank.MultiplierOf(0), Is.EqualTo(3f));
        }

        [Test]
        public void MissEndsTheStreakButCostsNoPoints()
        {
            Pot(0);
            Pot(0);

            Assert.That(Miss(0), Is.EqualTo(0));
            Assert.That(bank.StreakOf(0), Is.EqualTo(0));
            Assert.That(bank.MultiplierOf(0), Is.EqualTo(1f));
            Assert.That(bank.PointsOf(0), Is.EqualTo(50));
        }

        [Test]
        public void TricksOfTheShotThatEndsTheRackCount()
        {
            int gained = bank.EndShot(0, false, Awards(60));

            Assert.That(gained, Is.EqualTo(80));
            Assert.That(bank.StreakOf(0), Is.EqualTo(1));
        }

        [Test]
        public void PlayersHaveSeparatePointsStreaksAndPerks()
        {
            SaveUp(0);
            bank.Buy(0, Perk.LongLines);
            Miss(1);

            Assert.That(bank.PointsOf(1), Is.EqualTo(0));
            Assert.That(bank.StreakOf(1), Is.EqualTo(0));
            Assert.That(bank.StreakOf(0), Is.GreaterThan(0));
            Assert.That(bank.IsActive(1, Perk.LongLines), Is.False);
            Assert.That(bank.IsActive(0, Perk.LongLines), Is.True, "the opponent's shot does not use it up");
        }

        [Test]
        public void BuyingTakesThePriceOnce()
        {
            SaveUp(0);
            int before = bank.PointsOf(0);

            Assert.That(bank.Buy(0, Perk.SteadyHand), Is.True);
            Assert.That(bank.Buy(0, Perk.SteadyHand), Is.False, "already has it");
            Assert.That(bank.CanBuy(0, Perk.SteadyHand), Is.False);
            Assert.That(bank.PointsOf(0), Is.EqualTo(before - PerkBank.PriceOf(Perk.SteadyHand)));
        }

        [Test]
        public void NothingToBuyWithoutEnoughPoints()
        {
            Pot(0);

            Assert.That(bank.CanBuy(0, Perk.SteadyHand), Is.False);
            Assert.That(bank.Buy(0, Perk.SteadyHand), Is.False);
            Assert.That(bank.PointsOf(0), Is.EqualTo(20));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void PerksLastForExactlyOneOwnShot(bool successful)
        {
            SaveUp(0);
            bank.Buy(0, Perk.LongLines);
            bank.Buy(0, Perk.TrickSpotter);

            bank.EndShot(0, successful, Awards());

            Assert.That(bank.IsActive(0, Perk.LongLines), Is.False);
            Assert.That(bank.IsActive(0, Perk.TrickSpotter), Is.False);
        }

        [TestCase(Perk.LongLines)]
        [TestCase(Perk.TrickSpotter)]
        [TestCase(Perk.SteadyHand)]
        public void FourGoodShotsInARowBuyAnyPerkButTwoNeverDo(Perk perk)
        {
            const int smallTrick = 30;
            Pot(0, smallTrick);
            Pot(0, smallTrick);
            Assert.That(bank.CanBuy(0, perk), Is.False);

            Pot(0, smallTrick);
            Pot(0, smallTrick);
            Assert.That(bank.CanBuy(0, perk), Is.True);
        }

        private int Pot(int player, params int[] trickPoints)
        {
            return bank.EndShot(player, true, Awards(trickPoints));
        }

        private int Miss(int player)
        {
            return bank.EndShot(player, false, Awards());
        }

        private void SaveUp(int player)
        {
            for (int i = 0; i < 10; i++) Pot(player, 100);
        }

        private static List<TrickAward> Awards(params int[] points)
        {
            return points.Select(value => new TrickAward { Name = "Trick", Points = value }).ToList();
        }
    }
}
