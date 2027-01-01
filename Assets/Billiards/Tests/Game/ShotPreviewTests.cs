using System.Collections.Generic;
using Billiards.Core;
using Billiards.Game;
using Billiards.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace Billiards.Tests.Game
{
    /// <summary>Long lines have to show exactly what the shot will do, also with spin and a raised cue.</summary>
    public class ShotPreviewTests
    {
        private const int Target = 3;

        private readonly ShotPreview preview = new ShotPreview();

        [TestCase(0f, 0f, 0f)]
        [TestCase(0.8f, 0f, 0f)]
        [TestCase(-0.7f, -0.6f, 0f)]
        [TestCase(-0.8f, -0.2f, 35f)]
        public void TheLinesEndWhereTheBallsStop(float side, float follow, float elevation)
        {
            TableSimulation table = Tables.With((BallSet.Cue, -0.5f, 0.03f), (Target, 0.3f, 0f), (7, 0.5f, 0.3f));
            var strike = new CueStrike
            {
                Direction = Vector2.right,
                Speed = 2.5f,
                TipOffset = new Vector2(side, follow),
                Elevation = elevation
            };

            Finish(table, strike);
            Vector2 cueEnd = preview.CueBall[preview.CueBall.Count - 1];
            Vector2 objectEnd = preview.ObjectBallId < 0 ? Vector2.zero : preview.ObjectBall[preview.ObjectBall.Count - 1];

            table.Strike(strike);
            var events = new List<SimEvent>();
            while (table.AnyMoving) table.Advance(0.01f, events);

            Assert.That(Vector2.Distance(cueEnd, table.GetBall(BallSet.Cue).Position), Is.LessThan(0.005f));
            if (preview.ObjectBallId >= 0)
                Assert.That(Vector2.Distance(objectEnd, table.GetBall(preview.ObjectBallId).Position), Is.LessThan(0.005f));
        }

        [Test]
        public void TheRealTableIsNotTouched()
        {
            TableSimulation table = Tables.With((BallSet.Cue, 0f, 0f), (Target, 0.3f, 0f));
            Finish(table, new CueStrike { Direction = Vector2.right, Speed = 2f });
            Assert.That(table.AnyMoving, Is.False);
            Assert.That(table.GetBall(Target).Position, Is.EqualTo(new Vector2(0.3f, 0f)));
        }

        [Test]
        public void TheFirstCushionIsMarkedWhereTheCuePoints()
        {
            var cueBall = new Vector2(-0.6f, -0.1f);
            TableSimulation table = Tables.With((BallSet.Cue, cueBall.x, cueBall.y));
            var strike = new CueStrike { Direction = new Vector2(1f, 1.5f).normalized, Speed = 2.5f };
            Finish(table, strike);

            Vector2 mark = preview.CueCushions[0];
            Assert.That(mark.y, Is.EqualTo(Table.Spec.HalfWidth).Within(0.001f));
            Assert.That(Vector2.Angle(mark - cueBall, strike.Direction), Is.LessThan(0.1f));

            var touched = new List<Vector2>();
            table.Strike(strike);
            var events = new List<SimEvent>();
            while (table.AnyMoving) table.Advance(0.01f, events);
            foreach (SimEvent simEvent in events)
            {
                if (simEvent.Type == SimEventType.BallHitCushion) touched.Add(simEvent.Position);
            }
            Assert.That(Vector2.Distance(mark, touched[0]), Is.LessThan(Table.Spec.BallDiameter), "the ball touches beside it");
            Assert.That(preview.CueCushions[1], Is.EqualTo(touched[1]), "all later marks are the real spots");
        }

        [Test]
        public void TheCushionsOfABankShotBelongToTheObjectBall()
        {
            TableSimulation table = Tables.With((BallSet.Cue, -0.3f, -0.3f), (Target, 0f, 0f));
            Finish(table, new CueStrike { Direction = new Vector2(1f, 1f).normalized, Speed = 2.5f });

            Assert.That(preview.CueCushions.Count, Is.Zero);
            Assert.That(preview.ObjectCushions.Count, Is.GreaterThan(0));
            Assert.That(preview.ObjectCushions[0].y, Is.EqualTo(Table.Spec.HalfWidth).Within(0.001f));
        }

        [Test]
        public void ThereAreNeverMoreMarksThanDots()
        {
            TableSimulation table = Tables.With((BallSet.Cue, -0.3f, 0f));
            Finish(table, new CueStrike { Direction = new Vector2(1f, 0.9f).normalized, Speed = 7f });
            Assert.That(preview.CueCushions.Count, Is.EqualTo(CushionMark.MaxDots));
        }

        [Test]
        public void ABallThatDropsStraightAwayHasNoMarks()
        {
            Vector2 pocket = Table.Geometry.Pockets[0].Center;
            TableSimulation table = Tables.With((BallSet.Cue, 0f, 0f), (Target, pocket.x * 0.5f, pocket.y * 0.5f));
            Finish(table, new CueStrike { Direction = pocket.normalized, Speed = 2f });
            Assert.That(table.GetBall(Target).InPlay, Is.True);
            Assert.That(preview.ObjectCushions.Count, Is.Zero);
        }

        [Test]
        public void NothingIsMarkedAfterAPocketEdge()
        {
            TableSimulation table = Tables.With((BallSet.Cue, -0.55f, -0.2f));
            Finish(table, new CueStrike { Direction = new Vector2(1f, 1.35f).normalized, Speed = 2.5f });
            Assert.That(preview.CueBall.Count, Is.GreaterThan(2), "it came back off the edge of the side pocket");
            Assert.That(preview.CueCushions.Count, Is.Zero);
        }

        // The preview works in small slices of time, one per frame.
        private void Finish(TableSimulation table, CueStrike strike)
        {
            for (int frame = 0; frame < 200; frame++) preview.Update(table, strike);
        }
    }
}
