using Billiards.Core;
using Billiards.Game;
using Billiards.Simulation;
using NUnit.Framework;

namespace Billiards.Tests.Game
{
    /// <summary>House rules that change in the middle of a match.</summary>
    public class ChangeRulesTests
    {
        private MatchSession session;

        [SetUp]
        public void AMatchWithEverythingOn()
        {
            MatchSettings settings = MatchSettings.Default;
            settings.TrickPoints = true;
            settings.WildBalls = true;
            settings.RaceTo = 3;
            session = new MatchSession(settings, PhysicsParams.Default, 0);
            session.RackBalls(7);
        }

        [TearDown]
        public void BackToPool()
        {
            Table.Use(TableSpec.Pool);
        }

        [Test]
        public void AMatchInWhichBallsCouldBeMovedNeverCountsAgain()
        {
            Assert.That(session.CountsForRecords, Is.True);
            MatchSettings wanted = session.Settings;
            wanted.MoveBalls = true;
            session.ChangeRules(wanted, PhysicsParams.Default);
            wanted.MoveBalls = false;
            session.ChangeRules(wanted, PhysicsParams.Default);

            Assert.That(session.Settings.MoveBalls, Is.False);
            Assert.That(session.CountsForRecords, Is.False);
        }

        [Test]
        public void InTheSandboxEveryBallStaysWhatThePlayerMadeIt()
        {
            MatchSettings settings = MatchSettings.Default;
            settings.Mode = GameMode.Sandbox;
            var sandbox = new MatchSession(settings, PhysicsParams.Default, 0);
            sandbox.RackBalls(7);
            Assert.That(sandbox.Balls.GetBall(1).Kind, Is.EqualTo(BallKind.Normal), "nothing is random");
            sandbox.Balls.SetKind(1, BallKind.Bomb);
            settings.TrickPoints = true;
            sandbox.ChangeRules(settings, PhysicsParams.Default);
            Assert.That(sandbox.Balls.GetBall(1).Kind, Is.EqualTo(BallKind.Bomb));
            Assert.That(sandbox.Perks.IsFree, Is.True);
        }

        [Test]
        public void GameTableAndRaceStay()
        {
            MatchSettings wanted = session.Settings;
            wanted.Mode = GameMode.NineBall;
            wanted.BigTable = true;
            wanted.RaceTo = 1;
            wanted.AimAid = AimAid.Long;
            session.ChangeRules(wanted, PhysicsParams.Default);

            Assert.That(session.Settings.AimAid, Is.EqualTo(AimAid.Long));
            Assert.That(session.Settings.Mode, Is.EqualTo(GameMode.EightBall));
            Assert.That(session.Settings.BigTable, Is.False);
            Assert.That(session.Settings.RaceTo, Is.EqualTo(3));
        }

        [Test]
        public void TamedBallsAreOrdinaryAtOnce()
        {
            Assert.That(CountWild(), Is.EqualTo(6));
            MatchSettings wanted = session.Settings;
            wanted.WildBalls = false;
            session.ChangeRules(wanted, PhysicsParams.Default);
            Assert.That(CountWild(), Is.Zero);
        }

        [Test]
        public void PointsSurviveAnotherWayOfCueing()
        {
            var bank = session.Perks;
            Assert.That(bank.IsOffered(Billiards.Progress.Perk.SteadyHand), Is.False);
            MatchSettings wanted = session.Settings;
            wanted.RealisticCue = true;
            session.ChangeRules(wanted, PhysicsParams.Default);

            Assert.That(session.Perks, Is.SameAs(bank));
            Assert.That(bank.IsOffered(Billiards.Progress.Perk.SteadyHand), Is.True);
        }

        [Test]
        public void TrickPointsCanBeSwitchedOffAndOn()
        {
            MatchSettings wanted = session.Settings;
            wanted.TrickPoints = false;
            session.ChangeRules(wanted, PhysicsParams.Default);
            Assert.That(session.Perks, Is.Null);
            wanted.TrickPoints = true;
            session.ChangeRules(wanted, PhysicsParams.Default);
            Assert.That(session.Perks, Is.Not.Null);
        }

        private int CountWild()
        {
            int wild = 0;
            for (int id = 0; id < BallSet.Count; id++)
            {
                if (session.Balls.GetBall(id).Kind != BallKind.Normal) wild++;
            }
            return wild;
        }
    }
}
