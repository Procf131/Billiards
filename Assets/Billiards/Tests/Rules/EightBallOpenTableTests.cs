using Billiards.Core;
using Billiards.Rules;
using NUnit.Framework;
using static Billiards.Tests.Rules.Shots;

namespace Billiards.Tests.Rules
{
    /// <summary>Open table without called shots; see EightBallCallShotTests for the called version.</summary>
    public class EightBallOpenTableTests
    {
        [TestCase(1, true)]
        [TestCase(15, true)]
        [TestCase(Eight, false)]
        [TestCase(Cue, false)]
        public void AnyBallButTheEightMayBeHitFirst(int ballId, bool legal)
        {
            Assert.That(EightBallRacks.OpenTable().IsLegalFirstContact(ballId), Is.EqualTo(legal));
        }

        [Test]
        public void HittingTheEightFirstIsAFoul()
        {
            EightBallRules rules = EightBallRacks.OpenTable();

            TurnResult result = rules.Resolve(Hit(Eight));

            Assert.That(result.Foul, Is.EqualTo(Foul.WrongBallFirst));
            Assert.That(rules.Snapshot.BallInHand, Is.EqualTo(BallInHand.Anywhere));
        }

        [TestCase(0, 3, BallGroup.Solids, BallGroup.Stripes)]
        [TestCase(0, 11, BallGroup.Stripes, BallGroup.Solids)]
        [TestCase(1, 3, BallGroup.Stripes, BallGroup.Solids)]
        [TestCase(1, 11, BallGroup.Solids, BallGroup.Stripes)]
        public void FirstLegalDropDecidesGroupsAndKeepsTheTurn(
            int shooter, int ballId, BallGroup player0Group, BallGroup player1Group)
        {
            EightBallRules rules = EightBallRacks.OpenTable(shooter);

            TurnResult result = rules.Resolve(Hit(ballId).AndDrop(ballId));

            Assert.That(result.GroupsJustAssigned, Is.True);
            Assert.That(result.TurnContinues, Is.True);
            Assert.That(rules.Snapshot.Phase, Is.EqualTo(MatchPhase.GroupsAssigned));
            Assert.That(rules.Snapshot.CurrentPlayer, Is.EqualTo(shooter));
            Assert.That(rules.Snapshot.Player0Group, Is.EqualTo(player0Group));
            Assert.That(rules.Snapshot.Player1Group, Is.EqualTo(player1Group));
        }

        [TestCase(3, 10, BallGroup.Solids)]
        [TestCase(10, 3, BallGroup.Stripes)]
        public void WhenBothGroupsDropTheFirstOneDownCounts(int firstDown, int secondDown, BallGroup shooterGroup)
        {
            EightBallRules rules = EightBallRacks.OpenTable();

            TurnResult result = rules.Resolve(Hit(3).AndDrop(firstDown, secondDown));

            Assert.That(rules.Snapshot.Player0Group, Is.EqualTo(shooterGroup));
            Assert.That(result.TurnContinues, Is.True);
        }

        [Test]
        public void BallsDroppedOnAFoulStayDownButDoNotDecideGroups()
        {
            EightBallRules rules = EightBallRacks.OpenTable();

            TurnResult result = rules.Resolve(Hit(3).AndDrop(3, Cue));

            Assert.That(result.Foul, Is.EqualTo(Foul.Scratch));
            Assert.That(result.GroupsJustAssigned, Is.False);
            Assert.That(result.TurnContinues, Is.False);
            Assert.That(rules.Snapshot.Phase, Is.EqualTo(MatchPhase.OpenTable));
            Assert.That(rules.Snapshot.IsPocketed(3), Is.True);
        }

        [Test]
        public void OnceTheSolidsAreGoneTheEightMayBeHitFirstToo()
        {
            EightBallRules rules = EightBallRacks.OpenTableWithoutSolids(calls: CallRule.Off);

            Assert.That(rules.IsLegalFirstContact(Eight), Is.True);
            Assert.That(rules.IsLegalFirstContact(9), Is.True);
        }

        [Test]
        public void OnceTheStripesAreGoneTheEightMayBeHitFirstToo()
        {
            var rules = new EightBallRules(0, calls: CallRule.Off);
            rules.Resolve(BreakSending(4).AndDrop(9, 10, 11, 12, 13, 14, 15));

            Assert.That(rules.IsLegalFirstContact(Eight), Is.True);
            Assert.That(rules.IsLegalFirstContact(1), Is.True);
        }

        [Test]
        public void HittingTheEightFirstOnceAGroupIsGoneLeavesTheTableOpen()
        {
            EightBallRules rules = EightBallRacks.OpenTableWithoutSolids(calls: CallRule.Off);

            TurnResult result = rules.Resolve(Hit(Eight));

            Assert.That(result.Foul, Is.EqualTo(Foul.None));
            Assert.That(rules.Snapshot.Phase, Is.EqualTo(MatchPhase.OpenTable));
            Assert.That(rules.Snapshot.CurrentPlayer, Is.EqualTo(1));
        }

        [Test]
        public void LegalShotWithoutADropPassesTheTurn()
        {
            EightBallRules rules = EightBallRacks.OpenTable();

            TurnResult result = rules.Resolve(Hit(3));

            Assert.That(result.Foul, Is.EqualTo(Foul.None));
            Assert.That(result.TurnContinues, Is.False);
            Assert.That(rules.Snapshot.Phase, Is.EqualTo(MatchPhase.OpenTable));
            Assert.That(rules.Snapshot.CurrentPlayer, Is.EqualTo(1));
            Assert.That(rules.Snapshot.BallInHand, Is.EqualTo(BallInHand.None));
        }
    }
}
