namespace Rupture.Editor;

/// <summary>What the forecast calls things, and what it was made from.</summary>
static class ImpactWords
{
    /// <summary>Where the most bodies are set.</summary>
    internal const string Limits = "RuptureLimits";

    /// <summary>What the chunks are set on.</summary>
    internal const string Building = "RuptureBuilding";

    /// <summary>Which game has one thread.</summary>
    internal const string OneThread = "as on a device with few cores";

    /// <summary>What the machine it was measured on is called.</summary>
    internal const string Machine = "an Apple M5 Pro";

    /// <summary>What was measured.</summary>
    internal const string Measured = "a game run from the editor (an exported one is faster)";

    /// <summary>How near it comes.</summary>
    internal const string Trust = "it may be half or two to three times what a run gives.";
}
