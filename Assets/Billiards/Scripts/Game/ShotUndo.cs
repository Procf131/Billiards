using Billiards.Core;
using Billiards.Rules;
using Billiards.Simulation;

namespace Billiards.Game
{
    /// <summary>Remembers the table and the referee before a shot, so that the shot can be taken back.</summary>
    internal sealed class ShotUndo
    {
        private readonly TableSimulation savedTable = new TableSimulation(PhysicsParams.Default);
        private IPoolRules savedRules;

        public void Save(TableSimulation table, IPoolRules rules)
        {
            savedTable.CopyFrom(table);
            savedRules = rules.Clone();
        }

        /// <summary>Puts the balls back and returns the referee as he was.</summary>
        public IPoolRules Restore(TableSimulation table)
        {
            table.CopyFrom(savedTable);
            return savedRules;
        }
    }
}
