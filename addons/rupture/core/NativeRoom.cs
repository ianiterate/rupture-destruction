// Shared with Rupture for Unity: change it there.
#pragma warning disable
using Unity.Collections;

namespace Rupture
{
    /// <summary>Room for the numbers a job works on.</summary>
    static class NativeRoom
    {
        /// <summary>An empty array that stays until whoever asked for it disposes it.</summary>
        /// <typeparam name="T">What it holds.</typeparam>
        /// <param name="count">How many of them.</param>
        /// <returns>The array, all zeros.</returns>
        internal static NativeArray<T> Room<T>(int count)
            where T : struct => new(count, Allocator.Persistent);
    }
}
