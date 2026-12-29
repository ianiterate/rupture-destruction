using System.Collections.Generic;
using Godot;

namespace Rupture.Bench;

/// <summary>What is measured: a number of copies of one thing, stood in a square, broken together, and counted.</summary>
abstract class BenchCopies
{
    /// <summary>What it is, in words.</summary>
    internal abstract string Broken { get; }

    /// <summary>What there is to be done, in order.</summary>
    /// <returns>One result for each run, with what it is to be a run of.</returns>
    internal abstract IEnumerable<RuptureBenchmarkResult> Runs();

    /// <summary>What a run is of, for the screen.</summary>
    internal abstract string Says(RuptureBenchmarkResult run);

    /// <summary>Stands the copies on the stage, and sets the camera where it sees all.</summary>
    internal abstract void Stand(RuptureBenchmarkResult run, BenchStage stage);

    /// <summary>Whether all are ready to be broken, or never will be.</summary>
    internal abstract bool AreReady { get; }

    /// <summary>How long they are to stand before they are measured, by the clock, s.</summary>
    internal virtual float StandFor => 0f;

    /// <summary>What is done to them once they stand, before they are measured.</summary>
    /// <param name="run">The run.</param>
    internal virtual void Ready(RuptureBenchmarkResult run) { }

    /// <summary>How long they are left alone once they are broken, before the frames are measured, s. 0: the frames are measured from the break on.</summary>
    internal virtual float LiesFor => 0f;

    /// <summary>Once each step while the frames are measured.</summary>
    internal virtual void Step() { }

    /// <summary>Breaks them all, now.</summary>
    internal abstract void Break(RuptureBenchmarkResult run);

    /// <summary>Counts what they became.</summary>
    internal abstract void Count(RuptureBenchmarkResult run);

    // Where a number of things stand in a square, and how far it reaches from the middle.
    private protected static (List<Vector3> Places, float Half) Square(int count, float apart)
    {
        int side = Mathf.CeilToInt(Mathf.Sqrt(count));
        float half = (side - 1) * apart * 0.5f;
        var places = new List<Vector3>();
        for (int i = 0; i < count; i++) places.Add(new Vector3(i % side * apart - half, 0f, half - i / side * apart));
        return (places, half);
    }
}
