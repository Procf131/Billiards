using Billiards.Core;
using NUnit.Framework;

namespace Billiards.Tests.Simulation
{
    /// <summary>
    /// Base of all simulation tests: puts the right table in play. Suites that must hold on every table are
    /// abstract and have one small subclass per table at the end of their file.
    /// </summary>
    public abstract class TableTests
    {
        protected virtual TableSpec Spec => TableSpec.Pool;

        [SetUp]
        public void UseTable()
        {
            Table.Use(Spec);
        }

        [TearDown]
        public void BackToPool()
        {
            Table.Use(TableSpec.Pool);
        }
    }
}
