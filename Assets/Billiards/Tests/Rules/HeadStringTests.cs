using Billiards.Core;
using Billiards.Rules;
using NUnit.Framework;
using static Billiards.Tests.Rules.Shots;

namespace Billiards.Tests.Rules
{
    /// <summary>8-ball: player 0 scratched on the break, so player 1 plays from behind the head string.</summary>
    public class HeadStringTests
    {
        private EightBallRules rules;

        [SetUp]
        public void PlayerOnePlaysFromBehindTheHeadString()
        {
            rules = new EightBallRules(0, calls: CallRule.Off);
            rules.Resolve(BreakSending(4).AndDrop(Cue));
        }

        [Test]
        public void HittingABallBehindTheHeadStringIsAFoulWithBallInHandAnywhere()
        {
            TurnResult result = rules.Resolve(Hit(3).BehindHeadString().AndDrop(3));

            Assert.That(result.Foul, Is.EqualTo(Foul.PlayedBehindHeadString));
            Assert.That(result.TurnContinues, Is.False);
            Assert.That(rules.Snapshot.CurrentPlayer, Is.EqualTo(0));
            Assert.That(rules.Snapshot.BallInHand, Is.EqualTo(BallInHand.Anywhere));
        }

        [Test]
        public void HittingABallInFrontOfItIsFine()
        {
            Assert.That(rules.Resolve(Hit(3)).Foul, Is.EqualTo(Foul.None));
        }

        [Test]
        public void HittingABallBehindItIsFineWithoutTheRestriction()
        {
            rules.Resolve(Hit(3));

            Assert.That(rules.Resolve(Hit(3).BehindHeadString()).Foul, Is.EqualTo(Foul.None));
        }

        [Test]
        public void ScratchOutranksIt()
        {
            Assert.That(rules.Resolve(Hit(3).BehindHeadString().AndDrop(Cue)).Foul, Is.EqualTo(Foul.Scratch));
        }

        [Test]
        public void ItOutranksWrongBallFirst()
        {
            Assert.That(rules.Resolve(Hit(Eight).BehindHeadString()).Foul, Is.EqualTo(Foul.PlayedBehindHeadString));
        }
    }
}
