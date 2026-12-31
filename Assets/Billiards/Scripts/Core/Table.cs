using System;

namespace Billiards.Core
{
    /// <summary>
    /// The table that is being played on. There is only ever one at a time, so physics, rules, computer and
    /// visuals read it from here instead of passing it through every call.
    /// </summary>
    public static class Table
    {
        public static TableSpec Spec { get; private set; } = TableSpec.Pool;

        public static TableGeometry Geometry => Spec.Geometry;

        /// <summary>Raised after a switch, so that visuals can rebuild. Unsubscribe in OnDestroy: this class outlives scenes.</summary>
        public static event Action Changed;

        public static void Use(TableSpec spec)
        {
            if (spec == Spec) return;
            Spec = spec;
            Changed?.Invoke();
        }
    }
}
