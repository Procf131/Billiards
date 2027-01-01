using System.IO;
using Billiards.Core;
using Billiards.Game;
using Billiards.Online;
using Billiards.Progress;
using NUnit.Framework;
using UnityEngine;

namespace Billiards.Tests.Online
{
    /// <summary>What arrives has to be exactly what was sent, down to the last digit.</summary>
    public class MessageTests
    {
        [Test]
        public void AShotArrivesExactly()
        {
            var shot = new PlayedShot
            {
                Strike = new CueStrike { Direction = new Vector2(0.123456789f, -0.987654321f), Speed = 3.3333333f, TipOffset = new Vector2(-0.1f, 0.7f), Elevation = 12.34567f },
                Call = new ShotCall { BallId = 5, PocketIndex = 3, Safety = true },
                Power01 = 0.61803398f,
                CueElevation = 4.5f
            };
            Assert.That(Send(new Decision { Kind = DecisionKind.Shoot, Shot = shot }).Shot, Is.EqualTo(shot));
        }

        [Test]
        public void AMovedBallArrivesExactly()
        {
            var spot = new Vector2(0.123456789f, -0.345678912f);
            Decision arrived = Send(new Decision { Kind = DecisionKind.MoveBall, Ball = 15, Position = spot });
            Assert.That(arrived.Ball, Is.EqualTo(15));
            Assert.That(arrived.Position.x, Is.EqualTo(spot.x));
            Assert.That(arrived.Position.y, Is.EqualTo(spot.y));
        }

        [Test]
        public void ABallThatDoesNotExistIsRefused()
        {
            Assert.That(() => Send(new Decision { Kind = DecisionKind.MoveBall, Ball = BallSet.Count }), Throws.InstanceOf<InvalidDataException>());
        }

        [Test]
        public void TheSettingsArriveButNotWhoPlays()
        {
            var settings = new MatchSettings
            {
                Mode = GameMode.Snooker, Calls = CallRule.EightOnly, Views = ViewRule.SightsOnly, AimAid = AimAid.Cushions, RealisticCue = true,
                TrickPoints = true, WildBalls = true, MoveBalls = true, WalkToShots = true, Speed = GameSpeed.Blitz, RaceTo = 3, BigTable = true, IsCustom = true, ComputerPlaysPlayer2 = true
            };
            Decision arrived = Send(new Decision { Kind = DecisionKind.StartMatch, Settings = settings, FirstBreaker = 1, Seed = 1234567 });
            settings.ComputerPlaysPlayer2 = false;
            Assert.That(arrived.Settings, Is.EqualTo(settings));
            Assert.That(arrived.FirstBreaker, Is.EqualTo(1));
            Assert.That(arrived.Seed, Is.EqualTo(1234567));
        }

        [Test]
        public void ChangedHouseRulesArrive()
        {
            MatchSettings settings = MatchSettings.Default;
            settings.AimAid = AimAid.Cushions;
            settings.RealisticCue = true;
            settings.IsCustom = true;
            Decision arrived = Send(new Decision { Kind = DecisionKind.ChangeRules, Settings = settings });
            Assert.That(arrived.Kind, Is.EqualTo(DecisionKind.ChangeRules));
            Assert.That(arrived.Settings, Is.EqualTo(settings));
        }

        [Test]
        public void TheResultOfAShotArrives()
        {
            var report = new ShotReport { Call = ShotCall.None, FirstContact = 4, CushionAfterContact = true, ObjectBallsToCushion = 2, DoubleHit = true, Tricks = Trick.LongPot | Trick.ThinCut };
            report.Pocketed.AddRange(new[] { 4, 0 });
            report.PocketedIn.AddRange(new[] { 2, 5 });
            report.OffTable.Add(7);
            var outcome = new ShotOutcome { Report = report, InPlay = new bool[BallSet.Count], Positions = new Vector2[BallSet.Count] };
            outcome.InPlay[3] = true;
            outcome.Positions[3] = new Vector2(0.1f, -0.2f);

            ShotOutcome arrived = Send(new Decision { Kind = DecisionKind.FinishShot, Outcome = outcome }).Outcome;
            Assert.That(arrived.Report.Pocketed, Is.EqualTo(report.Pocketed));
            Assert.That(arrived.Report.PocketedIn, Is.EqualTo(report.PocketedIn));
            Assert.That(arrived.Report.OffTable, Is.EqualTo(report.OffTable));
            Assert.That(arrived.Report.Tricks, Is.EqualTo(report.Tricks));
            Assert.That(arrived.Report.FirstContact, Is.EqualTo(4));
            Assert.That(arrived.Report.DoubleHit, Is.True);
            Assert.That(arrived.Report.RestPositions, Is.EqualTo(outcome.Positions));
            Assert.That(arrived.InPlay, Is.EqualTo(outcome.InPlay));
        }

        [TestCase(DecisionKind.LiftCueBall)]
        [TestCase(DecisionKind.AskToContinue)]
        [TestCase(DecisionKind.BuyPerk)]
        [TestCase(DecisionKind.Choose)]
        [TestCase(DecisionKind.NextRack)]
        [TestCase(DecisionKind.PlaceCueBall)]
        public void SmallDecisionsArrive(DecisionKind kind)
        {
            Decision arrived = Send(new Decision { Kind = kind, Perk = Perk.SecondChance, Choice = TurnChoice.PlayOn, Seed = 7, Position = new Vector2(0.3f, 0.1f) });
            Assert.That(arrived.Kind, Is.EqualTo(kind));
            if (kind == DecisionKind.BuyPerk) Assert.That(arrived.Perk, Is.EqualTo(Perk.SecondChance));
            if (kind == DecisionKind.PlaceCueBall) Assert.That(arrived.Position, Is.EqualTo(new Vector2(0.3f, 0.1f)));
        }

        [Test]
        public void AnAimArrives()
        {
            var aim = new AimState { Direction = Vector2.up, Tip = new Vector2(0.2f, -0.4f), Power = 0.5f, RaisedBy = 20f, Bridge = Bridge.Rail, Call = ShotCall.None };
            using BinaryReader reader = Open(Message.Aim(aim), MessageKind.Aim);
            Assert.That(Message.ReadAim(reader), Is.EqualTo(aim));
        }

        [Test]
        public void GarbageIsRefused()
        {
            byte[] message = Message.Decision(new Decision { Kind = DecisionKind.NextRack }, 1);
            message[5] = 200; // no such kind
            using BinaryReader reader = Open(message, MessageKind.Decision);
            Assert.Throws<InvalidDataException>(() => Message.ReadDecision(reader));
        }

        private static Decision Send(Decision decision)
        {
            using BinaryReader reader = Open(Message.Decision(decision, 42), MessageKind.Decision);
            (Decision arrived, int match) = Message.ReadDecision(reader);
            Assert.That(match, Is.EqualTo(42));
            Assert.That(reader.BaseStream.Position, Is.EqualTo(reader.BaseStream.Length), "everything was read");
            return arrived;
        }

        private static BinaryReader Open(byte[] message, MessageKind expected)
        {
            var reader = new BinaryReader(new MemoryStream(message));
            Assert.That((MessageKind)reader.ReadByte(), Is.EqualTo(expected));
            return reader;
        }
    }
}
