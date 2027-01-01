using Billiards.Core;
using Billiards.Simulation;
using UnityEngine;

namespace Billiards.Game
{
    /// <summary>
    /// How a shot ended at the table of the shooter. Another computer gets the same result by itself, but the last
    /// digit of a calculation may differ between machines, so the shooter's result is the one that counts.
    /// </summary>
    public sealed class ShotOutcome
    {
        public ShotReport Report;
        public bool[] InPlay;
        public Vector2[] Positions;

        public static ShotOutcome Of(ShotReport report, TableSimulation table)
        {
            var outcome = new ShotOutcome { Report = report, InPlay = new bool[BallSet.Count], Positions = new Vector2[BallSet.Count] };
            for (int id = 0; id < BallSet.Count; id++)
            {
                BallState ball = table.GetBall(id);
                outcome.InPlay[id] = ball.InPlay;
                outcome.Positions[id] = ball.Position;
            }
            return outcome;
        }

        /// <summary>
        /// Makes the table look like this. Returns how far the furthest ball was off, in metres; infinity if a
        /// ball was on only one of the two tables.
        /// </summary>
        public float ApplyTo(TableSimulation table)
        {
            float furthest = 0f;
            for (int id = 0; id < BallSet.Count; id++)
            {
                BallState ball = table.GetBall(id);
                if (ball.InPlay != InPlay[id]) furthest = float.PositiveInfinity;
                else if (ball.InPlay) furthest = Mathf.Max(furthest, Vector2.Distance(ball.Position, Positions[id]));

                if (InPlay[id]) table.PlaceBall(id, Positions[id]);
                else if (ball.InPlay) table.RemoveBall(id);
            }
            return furthest;
        }
    }
}
