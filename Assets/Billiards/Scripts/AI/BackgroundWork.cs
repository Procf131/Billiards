using System;
using System.Collections;
using System.Threading.Tasks;

namespace Billiards.AI
{
    /// <summary>
    /// Runs long work on another processor core: the game never stutters and nobody waits for frames to pass.
    /// That is safe because the work only touches its own copies of balls and rules. Look at its results only
    /// once it is done. The table in play is the one thing shared, and it changes only between matches, when
    /// the result is thrown away anyway.
    /// </summary>
    public sealed class BackgroundWork
    {
        private readonly Task task;
        private volatile bool shouldStop;

        /// <param name="work">Gets stopped between two steps, so every step has to be short.</param>
        /// <param name="afterEachStep">Also runs on the other core.</param>
        public BackgroundWork(IEnumerator work, Action afterEachStep = null)
        {
            task = Task.Run(() =>
            {
                while (!shouldStop && work.MoveNext()) afterEachStep?.Invoke();
                afterEachStep?.Invoke();
            });
        }

        public bool IsDone => task.IsCompleted;

        /// <summary>What went wrong, or null. Exceptions on other threads don't show up by themselves.</summary>
        public Exception Error => task.Exception?.InnerException;

        /// <summary>Takes effect within about a millisecond; wait for <see cref="IsDone"/>.</summary>
        public void Stop()
        {
            shouldStop = true;
        }
    }
}
