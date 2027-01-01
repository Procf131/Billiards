using Billiards.Core;
using Billiards.Rules;
using Billiards.Simulation;

namespace Billiards.Game
{
    /// <summary>Remembers the table and the referee before a shot, so that the shot can be taken back.</summary>
    internal sealed class ShotUndo
    {
        private readonly BallState[] balls = new BallState[BallSet.Count];
        private IPoolRules rules;

        public void Save(TableSimulation table, IPoolRules referee)
        {
            for (int id = 0; id < balls.Length; id++) balls[id] = table.GetBall(id);
            rules = referee.Clone();
        }

        /// <summary>Puts the balls back and returns the referee as he was.</summary>
        public IPoolRules Restore(TableSimulation table)
        {
            foreach (BallState ball in balls)
            {
                if (ball.InPlay) table.PlaceBall(ball.Id, ball.Position);
                else table.RemoveBall(ball.Id);
            }
            return rules;
        }
    }
}
