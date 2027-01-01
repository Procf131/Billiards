using System.Collections;
using System.Diagnostics;

namespace Billiards.AI
{
    /// <summary>Spreads long work over many frames, so that thinking never makes the game stutter.</summary>
    public static class FrameBudget
    {
        /// <summary>Continues the work until the time is up. Returns false once the work is finished.</summary>
        public static bool Run(IEnumerator work, float milliseconds)
        {
            Stopwatch watch = Stopwatch.StartNew();
            while (watch.Elapsed.TotalMilliseconds < milliseconds)
            {
                if (!work.MoveNext()) return false;
            }
            return true;
        }
    }
}
