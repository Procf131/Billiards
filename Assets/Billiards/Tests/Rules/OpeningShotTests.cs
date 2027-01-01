using System.Collections.Generic;
using Billiards.Core;
using Billiards.Rules;
using NUnit.Framework;
using static Billiards.Tests.Rules.Shots;

namespace Billiards.Tests.Rules
{
    /// <summary>Facts about the opening shot that every game reports the same way.</summary>
    public class OpeningShotTests
    {
        private static IEnumerable<IPoolRules> AllGames()
        {
            yield return new EightBallRules(0, CallRule.EveryShot);
            yield return new NineBallRules(0);
            yield return new SnookerRules(0);
        }

        [Test]
        public void OnlyTheFirstShotOfARackIsTheBreak()
        {
            foreach (IPoolRules rules in AllGames())
            {
                Assert.That(rules.Resolve(BreakSending(4)).WasBreak, Is.True);
                Assert.That(rules.Resolve(Hit(1)).WasBreak, Is.False);
            }
        }

        [Test]
        public void ShotAfterARerackIsABreakAgain()
        {
            var rules = new EightBallRules(0, CallRule.Off);
            rules.Resolve(HitNothing());
            rules.Choose(TurnChoice.RerackAndBreak);

            Assert.That(rules.Resolve(BreakSending(4)).WasBreak, Is.True);
        }

        [Test]
        public void NoBallIsTouchingAtTheStart()
        {
            foreach (IPoolRules rules in AllGames()) Assert.That(rules.Snapshot.TouchingBall, Is.EqualTo(-1));
        }
    }
}
