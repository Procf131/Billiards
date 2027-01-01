using Billiards.Simulation;
using UnityEngine;

namespace Billiards.Game
{
    /// <summary>
    /// A ball in the hand of a player who walks around the table: it lies where they look until they put it down.
    /// Until then only this game knows about it, so it goes back to where it was when the player is interrupted.
    /// </summary>
    internal sealed class BallCarrier
    {
        private const int Nothing = -1;

        private readonly CueBallPlacement placement;
        private Vector2 origin;

        public BallCarrier(CueBallPlacement placement)
        {
            this.placement = placement;
        }

        public int Ball { get; private set; } = Nothing;
        public bool IsHolding => Ball != Nothing;

        public void Take(TableSimulation table, int ball)
        {
            Ball = ball;
            origin = table.GetBall(ball).Position;
        }

        /// <summary>Returns true when the player puts the ball down. Then it lies on a free spot.</summary>
        public bool Tick(TableSimulation table, Walker walker, bool pointerBlocked)
        {
            Vector2 lookedAt = walker.TryGetTarget(out Vector2 target) ? target : table.GetBall(Ball).Position;
            return placement.TickByHand(table, Ball, Core.BallInHand.Anywhere, lookedAt, pointerBlocked);
        }

        public void PutBack(TableSimulation table)
        {
            if (!IsHolding) return;
            table.PlaceBall(Ball, origin);
            LetGo();
        }

        public void LetGo()
        {
            Ball = Nothing;
            placement.Hide();
        }
    }
}
