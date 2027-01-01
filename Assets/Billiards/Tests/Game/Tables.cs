using Billiards.Core;
using Billiards.Simulation;
using UnityEngine;

namespace Billiards.Tests.Game
{
    /// <summary>Small pool tables for tests.</summary>
    internal static class Tables
    {
        public static TableSimulation With(params (int id, float x, float y)[] balls)
        {
            Table.Use(TableSpec.Pool);
            var table = new TableSimulation(PhysicsParams.Default);
            foreach ((int id, float x, float y) in balls) table.PlaceBall(id, new Vector2(x, y));
            return table;
        }

        /// <summary>Unit direction, counter-clockwise from +x.</summary>
        public static Vector2 At(float degrees)
        {
            return new Vector2(Mathf.Cos(degrees * Mathf.Deg2Rad), Mathf.Sin(degrees * Mathf.Deg2Rad));
        }
    }
}
