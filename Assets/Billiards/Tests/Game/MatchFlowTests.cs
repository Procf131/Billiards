using Billiards.Core;
using Billiards.Game;
using NUnit.Framework;

namespace Billiards.Tests.Game
{
    public class MatchFlowTests
    {
        [Test]
        public void TheMatchEndsWhenSomebodyHasEnoughRacks()
        {
            var score = new MatchScore(2, 0);
            score.AddRack(1);
            score.AddRack(0);
            Assert.That(score.IsDecided, Is.False);
            score.AddRack(1);
            Assert.That(score.IsDecided, Is.True);
        }

        [Test]
        public void PlayersTakeTurnsBreaking()
        {
            var score = new MatchScore(3, 1);
            score.AlternateBreak();
            Assert.That(score.BreakingPlayer, Is.EqualTo(0));
            score.AlternateBreak();
            Assert.That(score.BreakingPlayer, Is.EqualTo(1));
        }

        [Test]
        public void AMatchCanForbidAViewWithoutForgettingThePlayersChoice()
        {
            var view = new ViewControl();
            Assert.That(view.Choose(CameraView.Sights), Is.True);

            view.Rule = ViewRule.TopDownOnly;
            Assert.That(view.Current, Is.EqualTo(CameraView.TopDown));
            Assert.That(view.Choose(CameraView.TopDown), Is.False);

            view.Rule = ViewRule.Both;
            Assert.That(view.Current, Is.EqualTo(CameraView.Sights));
        }
    }
}
