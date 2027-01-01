using System.Collections.Generic;
using System.Linq;
using Billiards.Core;
using Billiards.Progress;
using NUnit.Framework;

namespace Billiards.Tests.Progress
{
    public class PerkBankTests
    {
        private static readonly Perk[] AllPerks =
        {
            Perk.LongLines, Perk.TrickPlay, Perk.MagnetPocket, Perk.SecondChance, Perk.SteadyHand
        };

        private PerkBank bank;

        [SetUp]
        public void OpenBank()
        {
            bank = new PerkBank(realisticCue: true);
        }

        [Test]
        public void InTheSandboxHelpIsFreeAndCanBeTakenAgainForEveryShot()
        {
            var free = new PerkBank(realisticCue: true, isFree: true);
            for (int shot = 0; shot < 3; shot++)
            {
                Assert.That(free.Buy(0, Perk.MagnetPocket), Is.True);
                free.EndShot(new TurnResult { TurnContinues = true }, new ShotCall(), new TrickAward[0]);
                Assert.That(free.IsActive(0, Perk.MagnetPocket), Is.False);
            }
            Assert.That(free.PointsOf(0), Is.GreaterThanOrEqualTo(0));
            Assert.That(free.CanBuy(0, Perk.SecondChance), Is.False, "there is nothing to take back");
        }

        [Test]
        public void RefundTakesTheHelpBackAndReturnsItsPrice()
        {
            for (int shot = 0; shot < 8; shot++) Pot(0);
            int before = bank.PointsOf(0);
            Assert.That(bank.Buy(0, Perk.SecondChance));

            bank.Refund(0, Perk.SecondChance);
            bank.Refund(0, Perk.SecondChance); // only once

            Assert.That(bank.PointsOf(0), Is.EqualTo(before));
            Assert.That(bank.IsActive(0, Perk.SecondChance), Is.False);
        }

        // --- Points and streaks ---

        [Test]
        public void EverySuccessfulShotEarnsABitEvenWithoutATrick()
        {
            Assert.That(Pot(0).Points, Is.EqualTo(20));
            Assert.That(bank.PointsOf(0), Is.EqualTo(20));
            Assert.That(bank.StreakOf(0), Is.EqualTo(1));
        }

        [Test]
        public void TricksOfOneShotAddUp()
        {
            Assert.That(Pot(0, 30, 50).Points, Is.EqualTo(100));
        }

        [Test]
        public void StreakRaisesTheMultiplierUpToThree()
        {
            int[] gained = Enumerable.Range(0, 7).Select(_ => Pot(0, 80).Points).ToArray();

            Assert.That(gained, Is.EqualTo(new[] { 100, 150, 200, 250, 300, 300, 300 }));
            Assert.That(bank.MultiplierOf(0), Is.EqualTo(3f));
        }

        [Test]
        public void MissAndFoulEndTheStreakButCostNoPoints()
        {
            foreach (TurnResult failure in new[] { Miss(0), FoulBy(0) })
            {
                OpenBank();
                Pot(0);
                Pot(0);

                Assert.That(End(failure).Points, Is.EqualTo(0));
                Assert.That(bank.StreakOf(0), Is.EqualTo(0));
                Assert.That(bank.MultiplierOf(0), Is.EqualTo(1f));
                Assert.That(bank.PointsOf(0), Is.EqualTo(50));
            }
        }

        [Test]
        public void LastBallOfARackIsASuccessAlthoughTheTurnIsOver()
        {
            Assert.That(End(new TurnResult { Shooter = 0, Winner = 0 }, 60).Points, Is.EqualTo(80));

            var lostFrame = new TurnResult { Shooter = 0, Winner = 1, Points = 7 };
            Assert.That(End(lostFrame).Points, Is.GreaterThan(0), "snooker: the black was potted, but the frame is lost");
        }

        [Test]
        public void PlayersHaveSeparatePointsStreaksAndPerks()
        {
            SaveUp(0);
            bank.Buy(0, Perk.LongLines);
            End(Miss(1));

            Assert.That(bank.PointsOf(1), Is.EqualTo(0));
            Assert.That(bank.StreakOf(1), Is.EqualTo(0));
            Assert.That(bank.StreakOf(0), Is.GreaterThan(0));
            Assert.That(bank.IsActive(1, Perk.LongLines), Is.False);
            Assert.That(bank.IsActive(0, Perk.LongLines), Is.True, "the opponent's shot does not use it up");
        }

        // --- Buying ---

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
        public void DifferentPerksCanBeActiveTogether()
        {
            SaveUp(0);

            Assert.That(AllPerks.All(perk => bank.Buy(0, perk)), Is.True);
            Assert.That(AllPerks.All(perk => bank.IsActive(0, perk)), Is.True);
        }

        [Test]
        public void NothingToBuyWithoutEnoughPoints()
        {
            Pot(0);

            Assert.That(AllPerks.Any(perk => bank.CanBuy(0, perk)), Is.False);
            Assert.That(bank.Buy(0, Perk.SteadyHand), Is.False);
            Assert.That(bank.PointsOf(0), Is.EqualTo(20));
        }

        [Test]
        public void SteadyHandOnlyExistsWithRealisticCueing()
        {
            bank = new PerkBank(realisticCue: false);
            SaveUp(0);

            Assert.That(bank.IsOffered(Perk.SteadyHand), Is.False);
            Assert.That(bank.Buy(0, Perk.SteadyHand), Is.False);
            Assert.That(bank.IsOffered(Perk.SecondChance), Is.True);
        }

        [TestCase(Perk.SteadyHand, 2)]
        [TestCase(Perk.LongLines, 2)]
        [TestCase(Perk.MagnetPocket, 3)]
        [TestCase(Perk.TrickPlay, 3)]
        [TestCase(Perk.SecondChance, 4)]
        public void StreakWithSmallTricksBuysAPerkAfterThisManyShots(Perk perk, int shots)
        {
            const int smallTrick = 30;
            for (int i = 1; i < shots; i++) Pot(0, smallTrick);
            Assert.That(bank.PointsOf(0), Is.LessThan(PerkBank.PriceOf(perk)));

            Pot(0, smallTrick);
            Assert.That(bank.PointsOf(0), Is.GreaterThanOrEqualTo(PerkBank.PriceOf(perk)));
        }

        // --- Using up ---

        [TestCase(Perk.LongLines)]
        [TestCase(Perk.TrickPlay)]
        [TestCase(Perk.MagnetPocket)]
        [TestCase(Perk.SteadyHand)]
        public void PerksLastForExactlyOneOwnShot(Perk perk)
        {
            SaveUp(0);
            bank.Buy(0, perk);
            Pot(0);
            Assert.That(bank.IsActive(0, perk), Is.False, "after a pot");

            bank.Buy(0, perk);
            End(Miss(0));
            Assert.That(bank.IsActive(0, perk), Is.False, "after a miss");
        }

        [Test]
        public void TricksCountDoubleWithTrickPlayButTheShotItselfDoesNot()
        {
            SaveUp(0);
            End(Miss(0));
            bank.Buy(0, Perk.TrickPlay);

            ShotEarnings withHelp = Pot(0, 60);
            Assert.That(withHelp.TricksCountDouble, Is.True);
            Assert.That(withHelp.Points, Is.EqualTo(20 + 2 * 60));

            End(Miss(0));
            ShotEarnings without = Pot(0, 60);
            Assert.That(without.TricksCountDouble, Is.False);
            Assert.That(without.Points, Is.EqualTo(20 + 60));
        }

        // --- Streak rewards ---

        [Test]
        public void ThirdFifthAndSeventhShotOfAStreakWinAPerk()
        {
            Perk?[] won = Enumerable.Range(0, 9).Select(_ => Pot(0).FreePerk).ToArray();

            Assert.That(won, Is.EqualTo(new Perk?[]
            {
                null, null, Perk.LongLines, null, Perk.MagnetPocket, null, Perk.TrickPlay, null, null
            }));
        }

        [Test]
        public void RewardTableAgreesWithWhatIsWon()
        {
            for (int streak = 1; streak <= 9; streak++)
            {
                Assert.That(Pot(0).FreePerk, Is.EqualTo(PerkBank.RewardAt(streak)), "streak " + streak);
            }
        }

        [Test]
        public void WonPerkIsActiveForTheNextShotAndCostsNothing()
        {
            Pot(0);
            Pot(0);
            int before = bank.PointsOf(0);
            ShotEarnings third = Pot(0);

            Assert.That(bank.IsActive(0, Perk.LongLines), Is.True);
            Assert.That(bank.PointsOf(0), Is.EqualTo(before + third.Points));

            Pot(0);
            Assert.That(bank.IsActive(0, Perk.LongLines), Is.False);
        }

        [Test]
        public void NewStreakWinsTheSamePerksAgain()
        {
            for (int i = 0; i < 3; i++) Pot(0);
            End(Miss(0));
            Pot(0);
            Pot(0);

            Assert.That(Pot(0).FreePerk, Is.EqualTo(Perk.LongLines));
        }

        // --- Second chance ---

        [Test]
        public void SecondChanceUndoesAMissOrAFoulOnce()
        {
            foreach (TurnResult failure in new[] { Miss(0), FoulBy(0), LostRack(0) })
            {
                BuySecondChance();

                Assert.That(End(failure).UsedSecondChance, Is.True);
                Assert.That(bank.IsActive(0, Perk.SecondChance), Is.False);
                Assert.That(End(failure).UsedSecondChance, Is.False, "only once");
            }
        }

        [Test]
        public void AnUndoneShotChangesNothingElse()
        {
            BuySecondChance();
            bank.Buy(0, Perk.LongLines);
            int points = bank.PointsOf(0);
            int streak = bank.StreakOf(0);

            ShotEarnings earnings = End(Miss(0));

            Assert.That(earnings.Points, Is.EqualTo(0));
            Assert.That(bank.PointsOf(0), Is.EqualTo(points));
            Assert.That(bank.StreakOf(0), Is.EqualTo(streak));
            Assert.That(bank.IsActive(0, Perk.LongLines), Is.True, "the help bought for this shot is still there");
        }

        [Test]
        public void SecondChanceWaitsUntilItIsNeeded()
        {
            BuySecondChance();

            Assert.That(Pot(0).UsedSecondChance, Is.False);
            Assert.That(bank.IsActive(0, Perk.SecondChance), Is.True);
            Assert.That(End(Miss(0)).UsedSecondChance, Is.True);
        }

        [Test]
        public void ShotsThatWereMeantToPassTheTurnAreNotUndone()
        {
            BuySecondChance();

            var safety = new ShotCall { Safety = true };
            Assert.That(bank.EndShot(Miss(0), safety, Tricks()).UsedSecondChance, Is.False);
            Assert.That(End(new TurnResult { Winner = -1, WasPushOut = true }).UsedSecondChance, Is.False);
            Assert.That(End(new TurnResult { Winner = -1, WasBreak = true }).UsedSecondChance, Is.False);
            Assert.That(bank.IsActive(0, Perk.SecondChance), Is.True);

            TurnResult foulOnASafety = FoulBy(0);
            Assert.That(bank.EndShot(foulOnASafety, safety, Tricks()).UsedSecondChance, Is.True);
        }

        [Test]
        public void FoulThatStillWinsTheFrameEarnsNothingAndIsNotUndone()
        {
            BuySecondChance();

            ShotEarnings earnings = End(new TurnResult { Shooter = 0, Winner = 0, Foul = Foul.NoContact, PenaltyPoints = 7 });

            Assert.That(earnings.UsedSecondChance, Is.False, "nobody wants to take back a win");
            Assert.That(earnings.Points, Is.EqualTo(0));
            Assert.That(bank.StreakOf(0), Is.EqualTo(0));
        }

        private void BuySecondChance()
        {
            OpenBank();
            SaveUp(0);
            Assert.That(bank.Buy(0, Perk.SecondChance), Is.True);
        }

        private ShotEarnings Pot(int player, params int[] trickPoints)
        {
            return End(new TurnResult { Shooter = player, TurnContinues = true, Winner = -1 }, trickPoints);
        }

        private ShotEarnings End(TurnResult result, params int[] trickPoints)
        {
            return bank.EndShot(result, ShotCall.None, Tricks(trickPoints));
        }

        private static TurnResult Miss(int player)
        {
            return new TurnResult { Shooter = player, Winner = -1 };
        }

        private static TurnResult FoulBy(int player)
        {
            return new TurnResult { Shooter = player, Foul = Foul.Scratch, Winner = -1 };
        }

        private static TurnResult LostRack(int player)
        {
            return new TurnResult { Shooter = player, Winner = 1 - player, End = RackEnd.EightBallTooEarly };
        }

        private void SaveUp(int player)
        {
            for (int i = 0; i < 10; i++) Pot(player, 100);
        }

        private static List<TrickAward> Tricks(params int[] points)
        {
            return points.Select(value => new TrickAward { Name = "Trick", Points = value }).ToList();
        }
    }
}
