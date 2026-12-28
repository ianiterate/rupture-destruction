// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System;
using System.Threading.Tasks;

namespace Rupture
{
    /// <summary>
    /// Runs Rupture's background work (fracturing, cell building, collider cooking) on a worker thread where the
    /// platform has them, and at once on the calling thread where it does not (web players), so the same code
    /// works everywhere. Callers get a <see cref="Task"/> either way.
    /// </summary>
    internal static class Work
    {
        /// <summary>True where work runs on worker threads; false on platforms without managed threads.</summary>
        internal static bool Threaded =>
#if UNITY_WEBGL && !UNITY_EDITOR
            false;
#else
            true;
#endif

        /// <summary>Runs <paramref name="action"/> in the background, or now where there are no threads.</summary>
        public static Task Run(Action action)
        {
            if (Threaded) return Task.Run(action);
            try { action(); return Task.CompletedTask; }
            catch (Exception e) { return Task.FromException(e); }
        }

        /// <summary>Runs <paramref name="func"/> in the background, or now where there are no threads.</summary>
        /// <typeparam name="T">What it returns.</typeparam>
        public static Task<T> Run<T>(Func<T> func)
        {
            if (Threaded) return Task.Run(func);
            try { return Task.FromResult(func()); }
            catch (Exception e) { return Task.FromException<T>(e); }
        }
    }
}
