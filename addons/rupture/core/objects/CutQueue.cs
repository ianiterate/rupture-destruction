// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// The cuts that are made beside the game: a few at once, in the order they were asked for, and what is struck before its turn goes first.
    /// (A cut takes a lot of memory for a moment. Many at once hold one another up over it: all are done hardly sooner, and each much later.)
    /// </summary>
    static class CutQueue
    {
        const int Share = 3, Most = 6;

        static readonly int atOnce = Mathf.Clamp(Environment.ProcessorCount / Share, 1, Most);
        static readonly LinkedList<Task> waiting = new();
        static int running;

        /// <summary>Makes a cut when its turn comes, or now where there are no threads.</summary>
        /// <param name="cut">Makes it.</param>
        internal static Task<CutPieces> Add(Func<CutPieces> cut)
        {
            if (!Work.Threaded) return Work.Run(cut);
            var task = new Task<CutPieces>(cut);
            lock (waiting)
            {
                waiting.AddLast(task);
                if (running == atOnce) return task;
                running++;
            }

            Work.Run(Go);
            return task;
        }

        /// <summary>Its turn is next, if it still waits.</summary>
        /// <param name="task">The cut.</param>
        internal static void First(Task task)
        {
            lock (waiting) if (waiting.Remove(task)) waiting.AddFirst(task);
        }

        /// <summary>Nobody needs it any more. One that is being made is finished, and let go.</summary>
        /// <param name="task">The cut.</param>
        internal static void Drop(Task task)
        {
            lock (waiting) waiting.Remove(task);
        }

        /// <summary>Waits for a cut; one whose turn has not come is made here and now.</summary>
        /// <param name="task">The cut.</param>
        internal static void Now(Task task)
        {
            bool waits;
            lock (waiting) waits = waiting.Remove(task);
            if (waits) task.RunSynchronously(TaskScheduler.Default);
            else task.Wait();
        }

        // One after another, until none waits. (One that fails says so in its task.)
        static void Go()
        {
            while (Next(out var task)) task.RunSynchronously(TaskScheduler.Default);
        }

        static bool Next(out Task task)
        {
            lock (waiting)
            {
                task = waiting.First?.Value;
                if (task == null) running--;
                else waiting.RemoveFirst();
                return task != null;
            }
        }
    }
}
