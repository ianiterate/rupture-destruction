// Shared with Rupture for Unity: change it there.
#pragma warning disable
namespace Rupture
{
    /// <summary>
    /// What one run of the <see cref="RuptureBenchmark"/> measured: a number of objects standing, then all broken
    /// in the same frame. Times are in milliseconds; a time or count of 0 was not available where it ran (see
    /// the benchmark's page in the manual).
    /// </summary>
    [System.Serializable]
    public sealed class RuptureBenchmarkResult
    {
        /// <summary>How many objects stood and were broken.</summary>
        public int objects;
        /// <summary>Loose pieces in the scene after the break; for buildings, the pieces they are made of.</summary>
        public int pieces;
        /// <summary>The size of the chunks the buildings crumbled into (1, the usual one, where objects were broken).</summary>
        public float chunkSize = 1f;
        /// <summary>The number of those chunks, as a share of the usual (1 where objects were broken).</summary>
        public float chunkAmount = 1f;
        /// <summary>The most chunks and other visual debris in the scene at once (buildings only).</summary>
        public int debris;
        /// <summary>How long the objects took to be cut and made ready after they were made, seconds.</summary>
        public float readySeconds;
        /// <summary>Mean frame time while they all stood whole, ms.</summary>
        public float standingMs;
        /// <summary>The time the calls that broke them took together, ms: the pause in the frame of the break.</summary>
        public float breakMs;
        /// <summary>Mean frame time over the seconds after the break, ms.</summary>
        public float meanMs;
        /// <summary>The frame time half of those frames stayed under, ms.</summary>
        public float medianMs;
        /// <summary>The frame time 99 in 100 of those frames stayed under, ms: what a stutter feels like.</summary>
        public float onePercentMs;
        /// <summary>The slowest of those frames, ms.</summary>
        public float worstMs;
        /// <summary>Mean time the graphics card took to draw a frame after the break, ms.</summary>
        public float gpuMs;
        /// <summary>The longest the graphics card took over one of those frames, ms.</summary>
        public float gpuWorstMs;
        /// <summary>Mean time of the main thread in a frame after the break, ms.</summary>
        public float mainThreadMs;
        /// <summary>Mean time of the render thread in a frame after the break, ms.</summary>
        public float renderThreadMs;
        /// <summary>Mean time the physics engine took in a frame after the break, ms (development builds and the Editor).</summary>
        public float physicsMs;
        /// <summary>Mean number of draw calls in a frame after the break.</summary>
        public float drawCalls;
        /// <summary>Mean number of batches drawn in a frame after the break (0 under a scriptable render pipeline, which does not count them).</summary>
        public float batches;
        /// <summary>Mean number of shader passes set in a frame after the break.</summary>
        public float setPassCalls;
        /// <summary>Mean number of triangles drawn in a frame after the break.</summary>
        public float triangles;
        /// <summary>Mean number of objects drawn into shadow maps in a frame after the break (the Built-in pipeline only).</summary>
        public float shadowCasters;
        /// <summary>Pieces still moving when the measuring ended.</summary>
        public int movingAtEnd;
        /// <summary>Memory in use over the empty stage while the objects stood whole, cut and ready, MB (development builds and the Editor).</summary>
        public float standingMb;
        /// <summary>Memory in use over the empty stage with every piece loose, MB (development builds and the Editor).</summary>
        public float memoryMb;
        /// <summary>A number made from where every piece was when measuring ended. Two runs that did the same work end with the same one, and only such runs compare fairly.</summary>
        public uint checksum;
        /// <summary>Rupture's own steps and the time each took in a mean frame after the break, as text.</summary>
        public string steps = string.Empty;

        /// <summary>Mean frames a second after the break.</summary>
        public float Fps => meanMs > 0f ? 1000f / meanMs : 0f;
    }
}
