// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;

namespace Rupture
{
    /// <summary>What a benchmark measured, and what its report has to say of it.</summary>
    interface IBenchmarkRun
    {
        /// <summary>What each run measured, in the order they ran.</summary>
        IReadOnlyList<RuptureBenchmarkResult> Results { get; }

        /// <summary>Whether whole buildings came down, not objects.</summary>
        bool OfBuildings { get; }

        /// <summary>What was broken, in words.</summary>
        string Broken { get; }

        /// <summary>What it ran in, on which computer and how it was set, for the head of the report: a line or more.</summary>
        string Where { get; }

        /// <summary>The same in a word or two, for the screen.</summary>
        string WhereShort { get; }

        /// <summary>The file the report is written to.</summary>
        string ReportPath { get; }

        /// <summary>The .csv of an earlier run to compare with. Empty: the one this run is about to replace, if there is one.</summary>
        string Earlier { get; }

        /// <summary>By what share of it a time may differ from the earlier run's before it counts as slower or faster.</summary>
        float Tolerance { get; }

        /// <summary>The report.</summary>
        string Report { get; }

        /// <summary>The comparison with the earlier run; empty when there was none.</summary>
        string Comparison { get; }

        /// <summary>Whether any time was slower than the earlier run's.</summary>
        bool IsSlower { get; }
    }
}
