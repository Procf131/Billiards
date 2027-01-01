using System.Linq;
using Billiards.Core;
using Billiards.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Billiards.Tests.Rules
{
    /// <summary>Mistakes that are easy to make when a position is changed. Whether a level can be solved is tested with the computer.</summary>
    public class ChallengeCatalogTests
    {
        [Test]
        public void EveryLevelSaysWhatItIsAbout()
        {
            foreach (ChallengeLevel level in ChallengeCatalog.Levels)
            {
                Assert.That(level.Name, Is.Not.Empty);
                Assert.That(level.Hint, Does.EndWith("."), level.Name);

                bool hasIntendedWay = level.Tricks != Trick.None || level.BallsInOneShot > 1 || level.CueBallGoal != null;
                Assert.That(level.Way != "", Is.EqualTo(hasIntendedWay), level.Name + ": words and rules disagree");
            }
            Assert.That(ChallengeCatalog.Levels.Select(level => level.Name), Is.Unique);
        }

        [Test]
        public void StarTextNamesTheIntendedWayOnlyIfThereIsOne()
        {
            Assert.That(new ChallengeLevel().StarText, Is.EqualTo("3 stars: in one shot. Every further shot costs a star."));
            Assert.That(new ChallengeLevel { Way = "off a cushion" }.StarText, Does.Contain("in one shot, off a cushion."));
        }

        [Test]
        public void EveryLevelHasItsCueBallAndItsTargets()
        {
            foreach (ChallengeLevel level in ChallengeCatalog.Levels)
            {
                Assert.That(level.Balls.ContainsKey(BallSet.Cue), Is.True, level.Name);
                Assert.That(level.Targets, Is.Not.Empty, level.Name);
                Assert.That(level.Targets.All(id => id != BallSet.Cue && level.Balls.ContainsKey(id)), Is.True, level.Name);
                Assert.That(level.BallsInOneShot, Is.InRange(1, level.Targets.Length), level.Name);
                Assert.That(level.MaxShots, Is.GreaterThan(0), level.Name);
            }
        }

        [Test]
        public void BallsLieOnTheTableWithoutTouchingHolesOrEachOther()
        {
            foreach (ChallengeLevel level in ChallengeCatalog.Levels)
            {
                TableSpec table = level.Spec;
                foreach (int id in level.Balls.Keys)
                {
                    Vector2 ball = level.Balls[id];
                    string where = $"{level.Name}, ball {id} at ({ball.x}, {ball.y})";
                    Assert.That(Mathf.Abs(ball.x), Is.LessThanOrEqualTo(table.HalfLength - table.BallRadius), where);
                    Assert.That(Mathf.Abs(ball.y), Is.LessThanOrEqualTo(table.HalfWidth - table.BallRadius), where);

                    foreach (Pocket pocket in table.Geometry.Pockets)
                    {
                        Assert.That(Vector2.Distance(ball, pocket.Center), Is.GreaterThan(pocket.Radius + table.BallRadius), where);
                    }
                    foreach (int other in level.Balls.Keys.Where(other => other > id))
                    {
                        float distance = Vector2.Distance(ball, level.Balls[other]);
                        Assert.That(distance, Is.GreaterThan(table.BallDiameter), $"{where} overlaps ball {other}");
                    }
                }
            }
        }

        [Test]
        public void GoalForTheCueBallIsOnTheTable()
        {
            foreach (ChallengeLevel level in ChallengeCatalog.Levels.Where(level => level.CueBallGoal != null))
            {
                Vector2 goal = level.CueBallGoal.Value;
                Assert.That(level.CueBallGoalRadius, Is.GreaterThan(level.Spec.BallRadius), level.Name);
                Assert.That(Mathf.Abs(goal.x), Is.LessThan(level.Spec.HalfLength), level.Name);
                Assert.That(Mathf.Abs(goal.y), Is.LessThan(level.Spec.HalfWidth), level.Name);
            }
        }
    }
}
