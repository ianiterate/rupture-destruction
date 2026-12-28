using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// How a building crumbles in one run of the <see cref="RuptureBenchmark"/>: the size and the number of its
    /// chunks, as <see cref="Baked.BakedBuilding.chunkSize"/> and <see cref="Baked.BakedBuilding.chunkAmount"/>.
    /// </summary>
    [System.Serializable]
    public struct BenchmarkRubble
    {
        /// <summary>The run's chunk size: 1 is the usual one.</summary>
        [Range(0.25f, 4f), Tooltip("The run's chunk size: 1 is the usual one.")]
        public float size;
        /// <summary>The run's chunk amount: 1 is the usual one, 0 is no chunks at all.</summary>
        [Range(0f, 4f), Tooltip("The run's chunk amount: 1 is the usual one, 0 is no chunks at all.")]
        public float amount;

        /// <summary>Initializes a new instance of the <see cref="BenchmarkRubble"/> struct: a run with chunks of this size and number.</summary>
        /// <param name="size">The chunk size, 1 the usual one.</param>
        /// <param name="amount">The chunk amount, 1 the usual one.</param>
        public BenchmarkRubble(float size, float amount) { this.size = size; this.amount = amount; }
    }
}
