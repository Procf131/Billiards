using Billiards.Core;
using Billiards.Simulation;
using UnityEngine;

namespace Billiards.Game
{
    /// <summary>
    /// Finds what a ball runs into first when it leaves a point in a straight line. It uses the same contact
    /// tests as a real shot: on a copy of the table, the moving ball takes the place of the cue ball.
    /// </summary>
    internal sealed class PathPredictor
    {
        private readonly TableSimulation copy = new TableSimulation(PhysicsParams.Default);

        /// <param name="without">Ball that is not in the way: the moving one, or the one it has just hit.</param>
        public AimPrediction Follow(TableSimulation table, Vector2 start, Vector2 direction, int without)
        {
            for (int id = 1; id < BallSet.Count; id++)
            {
                BallState ball = table.GetBall(id);
                if (ball.InPlay && id != without) copy.PlaceBall(id, ball.Position);
                else copy.RemoveBall(id);
            }

            copy.PlaceBall(BallSet.Cue, start);
            return AimPredictor.Predict(copy, direction);
        }
    }
}
