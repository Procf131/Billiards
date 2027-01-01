using Billiards.Core;
using Billiards.Rules;
using NUnit.Framework;
using UnityEngine;
using static Billiards.Tests.Rules.Shots;

namespace Billiards.Tests.Rules
{
    public class ShotRecorderTests
    {
        private ShotRecorder recorder;

        [SetUp]
        public void StartRecording()
        {
            recorder = new ShotRecorder();
            recorder.Begin(ShotCall.None);
        }

        [Test]
        public void EmptyShotTouchesNothing()
        {
            ShotReport report = recorder.Finish();

            Assert.That(report.FirstContact, Is.EqualTo(-1));
            Assert.That(report.CushionAfterContact, Is.False);
            Assert.That(report.ObjectBallsToCushion, Is.EqualTo(0));
            Assert.That(report.Pocketed, Is.Empty);
        }

        [TestCase(Cue, 3)]
        [TestCase(3, Cue)]
        public void FirstContactIsFoundWithTheCueBallInEitherSlot(int ballId, int otherId)
        {
            BallsCollide(ballId, otherId);

            Assert.That(recorder.Finish().FirstContact, Is.EqualTo(3));
        }

        [Test]
        public void OnlyTheFirstCueBallContactCounts()
        {
            BallsCollide(4, 5);
            BallsCollide(Cue, 3);
            BallsCollide(Cue, 9);

            Assert.That(recorder.Finish().FirstContact, Is.EqualTo(3));
        }

        [Test]
        public void CushionBeforeContactIsIgnored()
        {
            HitsCushion(Cue);
            BallsCollide(Cue, 3);

            Assert.That(recorder.Finish().CushionAfterContact, Is.False);
        }

        [TestCase(Cue)]
        [TestCase(3)]
        [TestCase(9)]
        public void AnyBallReachingACushionAfterContactCounts(int ballId)
        {
            BallsCollide(Cue, 3);
            HitsCushion(ballId);

            Assert.That(recorder.Finish().CushionAfterContact, Is.True);
        }

        [Test]
        public void ObjectBallsToCushionCountsEachBallOnceAndSkipsTheCueBall()
        {
            BallsCollide(Cue, 3);
            HitsCushion(3);
            HitsCushion(3);
            HitsCushion(Cue);
            HitsCushion(9);

            Assert.That(recorder.Finish().ObjectBallsToCushion, Is.EqualTo(2));
        }

        [Test]
        public void ObjectBallsPastTheHeadStringAreCountedOnceWithoutDroppedOnesOrTheCueBall()
        {
            CrossesHeadString(4);
            CrossesHeadString(4);
            CrossesHeadString(5);
            CrossesHeadString(6);
            CrossesHeadString(Cue);
            Drops(6, pocketIndex: 0);

            Assert.That(recorder.Finish().ObjectBallsPastHeadString, Is.EqualTo(2));
        }

        [Test]
        public void ContactBehindTheHeadStringIsNoticed()
        {
            BallsCollideAt(BehindHeadString, Cue, 3);

            Assert.That(recorder.Finish().ContactBehindHeadString, Is.True);
        }

        [Test]
        public void ContactBehindTheHeadStringIsFineOnceTheCueBallHasCrossedIt()
        {
            CrossesHeadString(Cue);
            CrossesHeadString(Cue);
            BallsCollideAt(BehindHeadString, Cue, 3);

            Assert.That(recorder.Finish().ContactBehindHeadString, Is.False);
        }

        [Test]
        public void OnlyTheFirstContactCanBeBehindTheHeadString()
        {
            BallsCollideAt(Vector2.zero, Cue, 3);
            BallsCollideAt(BehindHeadString, Cue, 4);

            Assert.That(recorder.Finish().ContactBehindHeadString, Is.False);
        }

        [Test]
        public void PocketedKeepsTheOrderAndRemembersThePockets()
        {
            Drops(11, pocketIndex: 5);
            Drops(Cue, pocketIndex: 2);
            Drops(3, pocketIndex: 5);

            ShotReport report = recorder.Finish();
            Assert.That(report.Pocketed, Is.EqualTo(new[] { 11, Cue, 3 }));
            Assert.That(report.PocketedIn, Is.EqualTo(new[] { 5, 2, 5 }));
            Assert.That(report.PocketOf(Cue), Is.EqualTo(2));
        }

        [Test]
        public void BallsOffTheTableAndASecondHitAreNoted()
        {
            BallsCollide(Cue, 3);
            Assert.That(recorder.Finish().DoubleHit, Is.False);

            Record(SimEventType.CueHitAgain, Cue, -1);
            Record(SimEventType.BallOffTable, 5, -1);
            Record(SimEventType.BallOffTable, Cue, -1);

            ShotReport report = recorder.Finish();
            Assert.That(report.DoubleHit, Is.True);
            Assert.That(report.OffTable, Is.EqualTo(new[] { 5, Cue }));
            Assert.That(report.Pocketed, Is.Empty);
        }

        [Test]
        public void ReportCarriesTheCall()
        {
            recorder.Begin(new ShotCall { BallId = 4, PocketIndex = 2, Safety = true });

            ShotCall call = recorder.Finish().Call;

            Assert.That(call.BallId, Is.EqualTo(4));
            Assert.That(call.PocketIndex, Is.EqualTo(2));
            Assert.That(call.Safety, Is.True);
        }

        [Test]
        public void BeginStartsCleanAndLeavesTheOldReportAlone()
        {
            BallsCollide(Cue, 3);
            HitsCushion(3);
            CrossesHeadString(4);
            Drops(3, pocketIndex: 0);
            ShotReport first = recorder.Finish();

            recorder.Begin(ShotCall.None);
            ShotReport second = recorder.Finish();

            Assert.That(second.FirstContact, Is.EqualTo(-1));
            Assert.That(second.CushionAfterContact, Is.False);
            Assert.That(second.ObjectBallsToCushion, Is.EqualTo(0));
            Assert.That(second.ObjectBallsPastHeadString, Is.EqualTo(0));
            Assert.That(second.Pocketed, Is.Empty);
            Assert.That(first.FirstContact, Is.EqualTo(3));
            Assert.That(first.Pocketed, Is.EqualTo(new[] { 3 }));
        }

        [Test]
        public void BeginForgetsThatTheCueBallCrossedTheHeadString()
        {
            CrossesHeadString(Cue);

            recorder.Begin(ShotCall.None);
            BallsCollideAt(BehindHeadString, Cue, 3);

            Assert.That(recorder.Finish().ContactBehindHeadString, Is.True);
        }

        private static Vector2 BehindHeadString => new Vector2(Table.Spec.HeadStringX - 0.1f, 0f);

        private void BallsCollide(int ballId, int otherId)
        {
            BallsCollideAt(Vector2.zero, ballId, otherId);
        }

        private void BallsCollideAt(Vector2 position, int ballId, int otherId)
        {
            Record(SimEventType.BallHitBall, ballId, otherId, position);
        }

        private void CrossesHeadString(int ballId)
        {
            Record(SimEventType.BallCrossedHeadString, ballId, -1);
        }

        private void HitsCushion(int ballId)
        {
            Record(SimEventType.BallHitCushion, ballId, -1);
        }

        private void Drops(int ballId, int pocketIndex)
        {
            Record(SimEventType.BallPocketed, ballId, pocketIndex);
        }

        private void Record(SimEventType type, int ballId, int otherId, Vector2 position = default)
        {
            recorder.Record(new SimEvent { Type = type, BallId = ballId, OtherId = otherId, Position = position });
        }
    }
}
