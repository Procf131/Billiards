using System;
using Billiards.Core;
using Billiards.Rules;
using NUnit.Framework;
using UnityEngine;
using static Billiards.Tests.Rules.Shots;

namespace Billiards.Tests.Rules
{
    public class ChallengeRulesTests
    {
        private static readonly Vector2 Goal = new Vector2(0.2f, 0.1f);

        [Test]
        public void AttemptStartsWithThePlayerAtTheTable()
        {
            ChallengeLevel level = OneTarget();
            level.CueBallInHand = BallInHand.BehindHeadString;

            MatchSnapshot start = new ChallengeRules(level).Snapshot;

            Assert.That(start.Mode, Is.EqualTo(GameMode.Challenge));
            Assert.That(start.Phase, Is.EqualTo(MatchPhase.Challenge));
            Assert.That(start.CurrentPlayer, Is.EqualTo(0));
            Assert.That(start.ShotsLeft, Is.EqualTo(3));
            Assert.That(start.Stars, Is.EqualTo(0));
            Assert.That(start.BallInHand, Is.EqualTo(BallInHand.BehindHeadString));
            Assert.That(start.IsPocketed(1), Is.False);
            Assert.That(start.IsPocketed(2), Is.True, "not part of this level");
        }

        [Test]
        public void EveryBallOfTheLevelMayBeHitFirst()
        {
            var rules = new ChallengeRules(OneTarget());

            Assert.That(rules.IsLegalFirstContact(1), Is.True);
            Assert.That(rules.IsLegalFirstContact(9), Is.True);
            Assert.That(rules.IsLegalFirstContact(2), Is.False);
            Assert.That(rules.IsLegalFirstContact(Cue), Is.False);
        }

        [Test]
        public void FirstShotEarnsThreeStars()
        {
            AssertSolved(new ChallengeRules(OneTarget()), Hit(1).AndDrop(1), stars: 3);
        }

        [Test]
        public void EveryFurtherShotCostsAStar()
        {
            var rules = new ChallengeRules(OneTarget());
            rules.Resolve(Hit(1));
            AssertSolved(rules, Hit(1).AndDrop(1), stars: 2);

            rules = new ChallengeRules(OneTarget());
            rules.Resolve(Hit(1));
            rules.Resolve(Hit(1));
            AssertSolved(rules, Hit(1).AndDrop(1), stars: 1);
        }

        [Test]
        public void MissKeepsThePlayerAtTheTable()
        {
            var rules = new ChallengeRules(OneTarget());

            TurnResult result = rules.Resolve(Hit(9).AndDrop(9));

            Assert.That(result.TurnContinues, Is.True);
            Assert.That(result.End, Is.EqualTo(RackEnd.None));
            Assert.That(result.WasBreak, Is.False);
            Assert.That(rules.Snapshot.CurrentPlayer, Is.EqualTo(0));
            Assert.That(rules.Snapshot.ShotsLeft, Is.EqualTo(2));
            Assert.That(rules.Snapshot.IsPocketed(9), Is.True);
        }

        [Test]
        public void HittingNothingIsJustAMiss()
        {
            Assert.That(new ChallengeRules(OneTarget()).Resolve(HitNothing()).TurnContinues, Is.True);
        }

        [Test]
        public void CueBallStaysWhereItIsAfterTheFirstShot()
        {
            ChallengeLevel level = OneTarget();
            level.CueBallInHand = BallInHand.Anywhere;
            var rules = new ChallengeRules(level);

            rules.Resolve(Hit(1));

            Assert.That(rules.Snapshot.BallInHand, Is.EqualTo(BallInHand.None));
        }

        [Test]
        public void RunningOutOfShotsFails()
        {
            ChallengeLevel level = OneTarget();
            level.MaxShots = 1;

            AssertFailed(new ChallengeRules(level), Hit(1), Foul.None);
        }

        [Test]
        public void FoulsOfTheStrokeFailAtOnceEvenIfTheTargetDrops()
        {
            AssertFailed(new ChallengeRules(OneTarget()), Hit(1).AndDrop(1, Cue), Foul.Scratch);
            AssertFailed(new ChallengeRules(OneTarget()), Hit(1).AndDrop(1).AndLose(9), Foul.BallOffTable);
            AssertFailed(new ChallengeRules(OneTarget()), Hit(1).AndDrop(1).HittingTheCueBallTwice(), Foul.DoubleHit);
        }

        [Test]
        public void TargetHasToGoIntoTheDemandedPocket()
        {
            ChallengeLevel level = OneTarget();
            level.Pocket = UsualPocket;
            AssertSolved(new ChallengeRules(level), Hit(1).AndDrop(1), stars: 3);

            level.Pocket = OtherPocket;
            AssertFailed(new ChallengeRules(level), Hit(1).AndDrop(1), Foul.None);

            var rules = new ChallengeRules(level);
            Assert.That(rules.Resolve(Hit(9).AndDrop(9)).TurnContinues, Is.True, "other balls may drop anywhere");
        }

        [Test]
        public void AnotherWayThanTheIntendedTrickCostsAStar()
        {
            ChallengeLevel level = OneTarget();
            level.Tricks = Trick.Bank | Trick.DoubleBank;

            AssertSolved(new ChallengeRules(level), WithTrick(Hit(1).AndDrop(1), Trick.DoubleBank | Trick.LongPot), stars: 3);
            AssertSolved(new ChallengeRules(level), WithTrick(Hit(1).AndDrop(1), Trick.LongPot), stars: 2);
        }

        [Test]
        public void TrickOnlyCountsInAShotThatPotsATarget()
        {
            ChallengeLevel level = OneTarget();
            level.Tricks = Trick.Jump;
            var rules = new ChallengeRules(level);

            rules.Resolve(WithTrick(Hit(1), Trick.Jump));

            AssertSolved(rules, Hit(1).AndDrop(1), stars: 1);
        }

        [Test]
        public void CueBallHasToStopInTheCircle()
        {
            ChallengeLevel level = OneTarget();
            level.CueBallGoal = Goal;
            level.CueBallGoalRadius = 0.1f;

            AssertSolved(new ChallengeRules(level), CueBallStopsAt(Goal + new Vector2(0.09f, 0f)), stars: 3);
            AssertSolved(new ChallengeRules(level), CueBallStopsAt(Goal + new Vector2(0.11f, 0f)), stars: 2);
            AssertSolved(new ChallengeRules(level), Hit(1).AndDrop(1), stars: 2); // nobody recorded where it stopped
        }

        [Test]
        public void SeveralTargetsAllHaveToDrop()
        {
            var rules = new ChallengeRules(TwoTargets());

            Assert.That(rules.Resolve(Hit(1).AndDrop(1)).End, Is.EqualTo(RackEnd.None));
            AssertSolved(rules, Hit(2).AndDrop(2), stars: 1); // second shot, and not together
        }

        [Test]
        public void TargetsPottedTogetherAreTheIntendedWay()
        {
            AssertSolved(new ChallengeRules(TwoTargets()), Hit(1).AndDrop(1, 2), stars: 3);
        }

        [Test]
        public void SolvedAttemptIsWorthAtLeastOneStar()
        {
            ChallengeLevel level = TwoTargets();
            level.MaxShots = 5;
            var rules = new ChallengeRules(level);
            for (int i = 0; i < 3; i++) rules.Resolve(Hit(1));
            rules.Resolve(Hit(1).AndDrop(1));

            AssertSolved(rules, Hit(2).AndDrop(2), stars: 1);
        }

        [Test]
        public void NothingCanBePlayedAfterTheAttempt()
        {
            var rules = new ChallengeRules(OneTarget());
            rules.Resolve(Hit(1).AndDrop(1));

            Assert.That(rules.IsLegalFirstContact(9), Is.False);
            Assert.Throws<InvalidOperationException>(() => rules.Resolve(Hit(9)));
            Assert.Throws<InvalidOperationException>(() => rules.Choose(TurnChoice.PlayOn));
        }

        [Test]
        public void CloneCanBePlayedOnWithoutTouchingTheOriginal()
        {
            ChallengeLevel level = TwoTargets();
            level.BallsInOneShot = 1;
            level.Tricks = Trick.Jump;
            var original = new ChallengeRules(level);
            original.Resolve(WithTrick(Hit(1).AndDrop(1), Trick.Jump));

            AssertSolved((ChallengeRules)original.Clone(), Hit(2).AndDrop(2), stars: 2); // remembers the jump
            Assert.That(original.Snapshot.ShotsLeft, Is.EqualTo(2));
            Assert.That(original.Snapshot.IsPocketed(2), Is.False);
        }

        private static ChallengeLevel OneTarget()
        {
            return new ChallengeLevel
            {
                Balls = { [Cue] = Vector2.zero, [1] = new Vector2(0.3f, 0f), [9] = new Vector2(0f, 0.3f) },
                Targets = new[] { 1 }
            };
        }

        private static ChallengeLevel TwoTargets()
        {
            return new ChallengeLevel
            {
                Balls = { [Cue] = Vector2.zero, [1] = new Vector2(0.3f, 0f), [2] = new Vector2(0f, 0.3f) },
                Targets = new[] { 1, 2 },
                BallsInOneShot = 2
            };
        }

        private static ShotReport WithTrick(ShotReport shot, Trick tricks)
        {
            shot.Tricks = tricks;
            return shot;
        }

        private static ShotReport CueBallStopsAt(Vector2 position)
        {
            ShotReport shot = Hit(1).AndDrop(1);
            shot.RestPositions = new Vector2[BallSet.Count];
            shot.RestPositions[Cue] = position;
            return shot;
        }

        private static void AssertSolved(ChallengeRules rules, ShotReport shot, int stars)
        {
            TurnResult result = rules.Resolve(shot);

            Assert.That(result.End, Is.EqualTo(RackEnd.ChallengeSolved));
            Assert.That(result.Winner, Is.EqualTo(0));
            Assert.That(rules.Snapshot.Phase, Is.EqualTo(MatchPhase.RackOver));
            Assert.That(rules.Snapshot.Stars, Is.EqualTo(stars));
        }

        private static void AssertFailed(ChallengeRules rules, ShotReport shot, Foul foul)
        {
            TurnResult result = rules.Resolve(shot);

            Assert.That(result.Foul, Is.EqualTo(foul));
            Assert.That(result.End, Is.EqualTo(RackEnd.ChallengeFailed));
            Assert.That(result.Winner, Is.EqualTo(1), "the table");
            Assert.That(result.TurnContinues, Is.False);
            Assert.That(rules.Snapshot.Stars, Is.EqualTo(0));
        }
    }
}
