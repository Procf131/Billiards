using Billiards.Core;
using Billiards.Rules;
using NUnit.Framework;
using static Billiards.Tests.Rules.Shots;

namespace Billiards.Tests.Rules
{
    /// <summary>Player 0 owns the solids and is at the table, no called shots.</summary>
    public class EightBallGroupsTests
    {
        private EightBallRules rules;

        [SetUp]
        public void PlayerZeroShootsSolids()
        {
            rules = EightBallRacks.ShooterOnSolids();
        }

        [TestCase(2, true)]
        [TestCase(9, false)]
        [TestCase(Eight, false)]
        [TestCase(Cue, false)]
        public void OnlyTheOwnGroupMayBeHitFirst(int ballId, bool legal)
        {
            Assert.That(rules.IsLegalFirstContact(ballId), Is.EqualTo(legal));
        }

        [Test]
        public void LegalFirstContactFollowsTheCurrentPlayer()
        {
            rules.Resolve(Hit(2));

            Assert.That(rules.IsLegalFirstContact(9), Is.True);
            Assert.That(rules.IsLegalFirstContact(2), Is.False);
        }

        [Test]
        public void DroppingAnOwnBallKeepsTheTurn()
        {
            TurnResult result = rules.Resolve(Hit(2).AndDrop(2));

            Assert.That(result.TurnContinues, Is.True);
            Assert.That(result.GroupsJustAssigned, Is.False, "groups are decided only once");
            Assert.That(rules.Snapshot.CurrentPlayer, Is.EqualTo(0));
            Assert.That(rules.Snapshot.Remaining(0), Is.EqualTo(5));
        }

        [Test]
        public void DroppingOneOfEachKeepsTheTurn()
        {
            Assert.That(rules.Resolve(Hit(2).AndDrop(9, 2)).TurnContinues, Is.True);
        }

        [Test]
        public void DroppingOnlyAnOpponentBallPassesTheTurnWithoutAFoul()
        {
            TurnResult result = rules.Resolve(Hit(2).AndDrop(9));

            Assert.That(result.Foul, Is.EqualTo(Foul.None));
            Assert.That(result.TurnContinues, Is.False);
            Assert.That(rules.Snapshot.CurrentPlayer, Is.EqualTo(1));
            Assert.That(rules.Snapshot.BallInHand, Is.EqualTo(BallInHand.None));
            Assert.That(rules.Snapshot.Remaining(1), Is.EqualTo(6));
        }

        [Test]
        public void HittingNothingIsAFoul()
        {
            AssertFoul(rules.Resolve(HitNothing()), Foul.NoContact);
        }

        [TestCase(9)]
        [TestCase(Eight)]
        public void HittingTheWrongBallFirstIsAFoul(int ballId)
        {
            AssertFoul(rules.Resolve(Hit(ballId)), Foul.WrongBallFirst);
        }

        [Test]
        public void ReachingNoCushionAfterContactIsAFoul()
        {
            AssertFoul(rules.Resolve(Hit(2).WithoutCushion()), Foul.NoCushionAfterContact);
        }

        [Test]
        public void ReachingNoCushionIsFineWhenABallDrops()
        {
            Assert.That(rules.Resolve(Hit(2).WithoutCushion().AndDrop(2)).Foul, Is.EqualTo(Foul.None));
        }

        [Test]
        public void ScratchWhileDroppingAnOwnBallIsAFoulAndTheBallStaysDown()
        {
            AssertFoul(rules.Resolve(Hit(2).AndDrop(2, Cue)), Foul.Scratch);

            Assert.That(rules.Snapshot.IsPocketed(2), Is.True);
            Assert.That(rules.Snapshot.IsPocketed(Cue), Is.False);
        }

        [Test]
        public void WrongBallFirstWhileDroppingAnOwnBallEndsTheTurn()
        {
            AssertFoul(rules.Resolve(Hit(9).AndDrop(2)), Foul.WrongBallFirst);

            Assert.That(rules.Snapshot.IsPocketed(2), Is.True);
        }

        [Test]
        public void ScratchOutranksNoContact()
        {
            AssertFoul(rules.Resolve(HitNothing().AndDrop(Cue)), Foul.Scratch);
        }

        [Test]
        public void ScratchOutranksWrongBallFirst()
        {
            AssertFoul(rules.Resolve(Hit(9).AndDrop(Cue)), Foul.Scratch);
        }

        [Test]
        public void WrongBallFirstOutranksNoCushion()
        {
            AssertFoul(rules.Resolve(Hit(9).WithoutCushion()), Foul.WrongBallFirst);
        }

        [Test]
        public void BallInHandLastsForOneShot()
        {
            rules.Resolve(HitNothing());
            Assert.That(rules.Snapshot.BallInHand, Is.EqualTo(BallInHand.Anywhere));

            rules.Resolve(Hit(9).AndDrop(9));
            Assert.That(rules.Snapshot.BallInHand, Is.EqualTo(BallInHand.None));
        }

        private void AssertFoul(TurnResult result, Foul expected)
        {
            Assert.That(result.Foul, Is.EqualTo(expected));
            Assert.That(result.Shooter, Is.EqualTo(0));
            Assert.That(result.TurnContinues, Is.False);
            Assert.That(result.End, Is.EqualTo(RackEnd.None));
            Assert.That(rules.Snapshot.CurrentPlayer, Is.EqualTo(1));
            Assert.That(rules.Snapshot.BallInHand, Is.EqualTo(BallInHand.Anywhere));
        }
    }
}
