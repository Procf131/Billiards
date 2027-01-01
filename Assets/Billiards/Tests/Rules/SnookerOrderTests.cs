using Billiards.Core;
using Billiards.Rules;
using NUnit.Framework;
using static Billiards.Tests.Rules.Shots;
using static Billiards.Tests.Rules.SnookerFrames;

namespace Billiards.Tests.Rules
{
    /// <summary>What is on, what it is worth and what comes back.</summary>
    public class SnookerOrderTests
    {
        [Test]
        public void FrameStartsFromTheDWithRedOn()
        {
            MatchSnapshot start = new SnookerRules(1).Snapshot;

            Assert.That(start.Mode, Is.EqualTo(GameMode.Snooker));
            Assert.That(start.Phase, Is.EqualTo(MatchPhase.Break));
            Assert.That(start.CurrentPlayer, Is.EqualTo(1));
            Assert.That(start.BallInHand, Is.EqualTo(BallInHand.InTheD));
            Assert.That(start.BallOn, Is.EqualTo(BallOn.Red));
            Assert.That(start.TouchingBall, Is.EqualTo(-1));
            Assert.That(start.Winner, Is.EqualTo(-1));
            for (int id = 0; id < SnookerSet.Count; id++) Assert.That(start.IsPocketed(id), Is.False, "ball " + id);
        }

        [TestCase(1, true)]
        [TestCase(15, true)]
        [TestCase(Yellow, false)]
        [TestCase(Cue, false)]
        [TestCase(-1, false)]
        public void OnlyRedsMayBeHitFirstAtTheStart(int ballId, bool legal)
        {
            Assert.That(new SnookerRules(0).IsLegalFirstContact(ballId), Is.EqualTo(legal));
        }

        [Test]
        public void PottedRedScoresOneStaysDownAndPutsAnyColourOn()
        {
            var rules = new SnookerRules(0);

            TurnResult result = rules.Resolve(Pot(1));

            Assert.That(result.WasBreak, Is.True);
            Assert.That(result.Points, Is.EqualTo(1));
            Assert.That(result.TurnContinues, Is.True);
            Assert.That(result.Respots, Is.Empty);
            Assert.That(rules.Snapshot.IsPocketed(1), Is.True);
            Assert.That(rules.Snapshot.BallOn, Is.EqualTo(BallOn.AnyColour));
            Assert.That(rules.Snapshot.Phase, Is.EqualTo(MatchPhase.Reds));
            Assert.That(rules.Snapshot.BallInHand, Is.EqualTo(BallInHand.None));
            Assert.That(rules.IsLegalFirstContact(Black), Is.True);
            Assert.That(rules.IsLegalFirstContact(2), Is.False);
        }

        [Test]
        public void TwoRedsInOneShotBothCount()
        {
            Assert.That(new SnookerRules(0).Resolve(Hit(1).AndDrop(1, 2)).Points, Is.EqualTo(2));
        }

        [Test]
        public void HittingARedSoftlyIsLegalWithoutACushion()
        {
            var rules = new SnookerRules(0);

            TurnResult result = rules.Resolve(Hit(1).WithoutCushion());

            Assert.That(result.Foul, Is.EqualTo(Foul.None));
            Assert.That(result.TurnContinues, Is.False);
            Assert.That(rules.Snapshot.CurrentPlayer, Is.EqualTo(1));
            Assert.That(rules.Snapshot.BallOn, Is.EqualTo(BallOn.Red));
            Assert.That(rules.Snapshot.HasChoices, Is.False);
        }

        [TestCase(Yellow, 2)]
        [TestCase(Green, 3)]
        [TestCase(Brown, 4)]
        [TestCase(Blue, 5)]
        [TestCase(Pink, 6)]
        [TestCase(Black, 7)]
        public void ColourAfterARedScoresItsValueReturnsAndPutsRedOn(int colour, int value)
        {
            SnookerRules rules = AfterARed();

            TurnResult result = rules.Resolve(Pot(colour));

            Assert.That(result.Points, Is.EqualTo(value));
            Assert.That(result.TurnContinues, Is.True);
            Assert.That(result.Respots, Is.EqualTo(new[] { colour }));
            Assert.That(rules.Snapshot.IsPocketed(colour), Is.False);
            Assert.That(rules.Snapshot.BallOn, Is.EqualTo(BallOn.Red));
        }

        [Test]
        public void MissingTheColourPutsTheOpponentOnRed()
        {
            SnookerRules rules = AfterARed();

            TurnResult result = rules.Resolve(Hit(Blue));

            Assert.That(result.Foul, Is.EqualTo(Foul.None));
            Assert.That(rules.Snapshot.CurrentPlayer, Is.EqualTo(1));
            Assert.That(rules.Snapshot.BallOn, Is.EqualTo(BallOn.Red));
        }

        [Test]
        public void AfterTheLastRedAnyColourIsOnAndReturnsBeforeTheOrderStarts()
        {
            SnookerRules rules = OnTheLastRed();

            rules.Resolve(Pot(15));
            Assert.That(rules.Snapshot.BallOn, Is.EqualTo(BallOn.AnyColour));

            TurnResult result = rules.Resolve(Pot(Yellow));
            Assert.That(result.Respots, Is.EqualTo(new[] { Yellow }));
            Assert.That(rules.Snapshot.BallOn, Is.EqualTo(BallOn.Yellow));
            Assert.That(rules.Snapshot.Phase, Is.EqualTo(MatchPhase.Colours));
        }

        [Test]
        public void MissingTheColourAfterTheLastRedPutsTheOpponentOnYellow()
        {
            SnookerRules rules = OnTheLastRed();
            rules.Resolve(Pot(15));

            rules.Resolve(Hit(Black));

            Assert.That(rules.Snapshot.CurrentPlayer, Is.EqualTo(1));
            Assert.That(rules.Snapshot.BallOn, Is.EqualTo(BallOn.Yellow));
        }

        [Test]
        public void WithoutRedsTheColoursGoInOrderAndStayDown()
        {
            SnookerRules rules = OnColour(Yellow);

            TurnResult result = rules.Resolve(Pot(Yellow));

            Assert.That(result.Points, Is.EqualTo(2));
            Assert.That(result.Respots, Is.Empty);
            Assert.That(rules.Snapshot.IsPocketed(Yellow), Is.True);
            Assert.That(rules.Snapshot.BallOn, Is.EqualTo(BallOn.Green));
            Assert.That(rules.IsLegalFirstContact(Green), Is.True);
            Assert.That(rules.IsLegalFirstContact(Black), Is.False);
        }

        [Test]
        public void BreakAddsUpAndEndsWithTheVisitWhileThePointsStay()
        {
            SnookerRules rules = AfterARed();
            rules.Resolve(Pot(Black));
            Assert.That(rules.Snapshot.BreakPoints, Is.EqualTo(8));

            rules.Resolve(Hit(2));

            Assert.That(rules.Snapshot.BreakPoints, Is.EqualTo(0));
            Assert.That(rules.Snapshot.PointsOf(0), Is.EqualTo(8));
            Assert.That(rules.Snapshot.PointsOf(1), Is.EqualTo(0));
        }

        [Test]
        public void MaximumBreakIsOneHundredAndFortySeven()
        {
            var rules = new SnookerRules(0);
            for (int red = 1; red <= SnookerSet.Reds; red++)
            {
                rules.Resolve(Pot(red));
                rules.Resolve(Pot(Black));
            }
            for (int colour = Yellow; colour <= Black; colour++) rules.Resolve(Pot(colour));

            Assert.That(rules.Snapshot.PointsOf(0), Is.EqualTo(147));
            Assert.That(rules.Snapshot.BreakPoints, Is.EqualTo(147));
            Assert.That(rules.Snapshot.Winner, Is.EqualTo(0));
        }
    }
}
