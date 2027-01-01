using Billiards.Core;
using Billiards.Game;
using NUnit.Framework;

namespace Billiards.Tests.Game
{
    /// <summary>Only the player calls a pocket, and only when the rules ask for it.</summary>
    public class PocketCallTests
    {
        private const int Suggested = 4;

        private readonly PocketCall call = new PocketCall();

        [SetUp]
        public void AShotThatNeedsACall()
        {
            call.BeginTurn(EightBall(mustCall: true), CallRule.EveryShot);
        }

        [Test]
        public void WithoutACallTheShotMayNotBePlayed()
        {
            Assert.That(call.IsMissing, Is.True);
            call.TogglePocket(2);
            Assert.That(call.IsMissing, Is.False);
        }

        [Test]
        public void ASafetyNeedsNoPocket()
        {
            call.ToggleSafety();
            Assert.That(call.IsMissing, Is.False);
        }

        [Test]
        public void TheFirstStepCallsTheSuggestedPocketAndTheNextGoRound()
        {
            call.StepPocket(1, Suggested);
            Assert.That(call.Current.PocketIndex, Is.EqualTo(4));
            call.StepPocket(1, Suggested);
            call.StepPocket(1, Suggested);
            Assert.That(call.Current.PocketIndex, Is.EqualTo(0));
            call.StepPocket(-1, Suggested);
            Assert.That(call.Current.PocketIndex, Is.EqualTo(5));
        }

        [Test]
        public void ChoosingTheSamePocketAgainTakesTheCallBack()
        {
            call.TogglePocket(2);
            call.TogglePocket(2);
            Assert.That(call.Current.PocketIndex, Is.EqualTo(-1));
        }

        [Test]
        public void ANewTurnStartsWithoutACall()
        {
            call.TogglePocket(2);
            call.BeginTurn(EightBall(mustCall: true), CallRule.EveryShot);
            Assert.That(call.Current.PocketIndex, Is.EqualTo(-1));
        }

        [Test]
        public void NothingCanBeCalledWhenTheRulesDoNotAsk()
        {
            call.BeginTurn(EightBall(mustCall: false), CallRule.Off);
            call.Set(new ShotCall { BallId = 3, PocketIndex = 2, Safety = true, PushOut = true });
            Assert.That(call.Current, Is.EqualTo(ShotCall.None));
        }

        private static MatchSnapshot EightBall(bool mustCall)
        {
            return new MatchSnapshot { Mode = GameMode.EightBall, Phase = MatchPhase.OpenTable, MustCallPocket = mustCall };
        }
    }
}
