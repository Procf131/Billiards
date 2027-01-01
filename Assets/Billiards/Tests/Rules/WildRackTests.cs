using System.Linq;
using Billiards.Core;
using Billiards.Rules;
using NUnit.Framework;
using UnityEngine;

namespace Billiards.Tests.Rules
{
    public class WildRackTests
    {
        private static BallKind[] Choose(GameMode mode, int seed, out Vector2[] rack)
        {
            rack = RackBuilder.Build(mode, seed);
            return WildRack.Choose(mode, rack, seed);
        }

        [TestCase(GameMode.EightBall)]
        [TestCase(GameMode.NineBall)]
        [TestCase(GameMode.Snooker)]
        public void Every_rack_has_three_kinds_twice(GameMode mode)
        {
            for (int seed = 0; seed < 50; seed++)
            {
                BallKind[] wild = Choose(mode, seed, out _).Where(kind => kind != BallKind.Normal).ToArray();
                Assert.That(wild.Length, Is.EqualTo(6), $"seed {seed}");
                Assert.That(wild.GroupBy(kind => kind).All(group => group.Count() == 2), $"seed {seed}");
            }
        }

        [Test]
        public void Both_groups_of_8_ball_get_the_same_kinds()
        {
            for (int seed = 0; seed < 50; seed++)
            {
                BallKind[] kinds = Choose(GameMode.EightBall, seed, out _);
                BallKind[] solids = kinds.Skip(1).Take(7).Where(kind => kind != BallKind.Normal).OrderBy(kind => kind).ToArray();
                BallKind[] stripes = kinds.Skip(9).Take(7).Where(kind => kind != BallKind.Normal).OrderBy(kind => kind).ToArray();
                Assert.That(solids, Is.EqualTo(stripes), $"seed {seed}");
            }
        }

        [Test]
        public void Cue_ball_front_ball_and_money_balls_stay_normal()
        {
            for (int seed = 0; seed < 50; seed++)
            {
                BallKind[] eight = Choose(GameMode.EightBall, seed, out Vector2[] rack);
                int front = Enumerable.Range(1, 15).OrderBy(id => rack[id].x).First();
                Assert.That(new[] { eight[0], eight[BallSet.Eight], eight[front] }, Is.All.EqualTo(BallKind.Normal), $"seed {seed}");

                BallKind[] nine = Choose(GameMode.NineBall, seed, out _);
                Assert.That(new[] { nine[0], nine[1], nine[BallSet.Nine] }, Is.All.EqualTo(BallKind.Normal), $"seed {seed}");
                Assert.That(Choose(GameMode.Snooker, seed, out _).Skip(16), Is.All.EqualTo(BallKind.Normal), $"seed {seed}");
            }
        }

        [Test]
        public void Same_seed_same_kinds()
        {
            Assert.That(Choose(GameMode.EightBall, 7, out _), Is.EqualTo(Choose(GameMode.EightBall, 7, out _)));
        }
    }
}
